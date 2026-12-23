using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

public static class ReceiptSmsService
{
    public sealed class SendResult
    {
        public bool Sent;
        public string Message;
    }

    public static bool CanResend(int userId)
    {
        return Convert.ToInt32(Database.Scalar(
            @"SELECT COUNT(*)
              FROM Users u
              INNER JOIN RolePermissions rp ON rp.RoleId = u.RoleId
              INNER JOIN Permissions p ON p.PermissionId = rp.PermissionId
              WHERE u.UserId=@UserId AND u.IsActive=1 AND p.IsActive=1
                AND p.PermissionCode='Receipt.SmsResend'",
            new SqlParameter("@UserId", userId))) > 0;
    }

    static bool CanResendForReceipt(int userId, long receiptId)
    {
        return Convert.ToInt32(Database.Scalar(
            @"SELECT COUNT(*)
              FROM New_Receipts r
              INNER JOIN Users u ON u.UserId=@UserId AND u.IsActive=1
              INNER JOIN Roles role ON role.RoleId=u.RoleId
              WHERE r.ReceiptId=@ReceiptId AND r.Status='Paid' AND r.IsDeleted=0
                AND (
                    role.RoleName IN ('SuperAdmin','Admin')
                    OR (role.RoleName='Market Officer' AND EXISTS (
                        SELECT 1 FROM EmployeeMarketAssignment a
                        WHERE a.UserId=u.UserId AND a.MarketId=r.MarketId AND a.IsActive=1
                          AND (a.AssignedTo IS NULL OR a.AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))
                    ))
                )",
            new SqlParameter("@UserId", userId),
            new SqlParameter("@ReceiptId", receiptId))) > 0;
    }

    public static SendResult SendPaidReceipt(long receiptId, Uri requestUrl, bool resend)
    {
        string smsMode = ConfigurationManager.AppSettings["Sms:Mode"] ?? "LogOnly";
        if (!smsMode.Equals("Live", StringComparison.OrdinalIgnoreCase))
            return Result(false, "SMS is not sent while Sms:Mode is LogOnly.");

        if (resend)
        {
            int userId = Security.CurrentUserId();
            if (!CanResend(userId))
                return Result(false, "Your role is not permitted to resend receipt SMS.");
            if (!CanResendForReceipt(userId, receiptId))
                return Result(false, "You are not assigned to this receipt's market.");
        }

        DataTable receipt = Database.Table(
            @"SELECT r.ReceiptNumber,r.TotalAmount,r.Status,r.IsDeleted,c.MobileNumber
              FROM New_Receipts r
              INNER JOIN Customers c ON c.CustomerId=r.CustomerId
              WHERE r.ReceiptId=@ReceiptId",
            new SqlParameter("@ReceiptId", receiptId));
        if (receipt.Rows.Count == 0)
            return Result(false, "Receipt was not found.");
        DataRow row = receipt.Rows[0];
        if (Convert.ToString(row["Status"]) != "Paid" || Convert.ToBoolean(row["IsDeleted"]))
            return Result(false, "A PDF link can only be sent for an active, paid receipt.");

        Uri baseUri;
        string baseUrl = ConfigurationManager.AppSettings["Receipts:PublicBaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            if (!Uri.TryCreate(baseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out baseUri))
                return Result(false, "Receipts:PublicBaseUrl is not a valid absolute URL.");
        }
        else if (requestUrl != null)
        {
            baseUri = new Uri(requestUrl.GetLeftPart(UriPartial.Authority) + "/");
        }
        else
        {
            return Result(false, "Configure the public receipt URL before sending SMS.");
        }

        if (baseUri.Scheme != Uri.UriSchemeHttps)
            return Result(false, "The receipt download URL must use HTTPS.");

        int expiryDays;
        string expirySetting = ConfigurationManager.AppSettings["Receipts:DownloadLinkExpiryDays"];
        if (!int.TryParse(expirySetting, out expiryDays) || expiryDays < 1 || expiryDays > 3650)
            throw new ConfigurationErrorsException("Receipts:DownloadLinkExpiryDays must be between 1 and 3650.");

        string token = CreateToken();
        long notificationId;
        using (var connection = Database.OpenConnection())
        using (var transaction = connection.BeginTransaction())
        {
            if (!resend)
            {
                using (var existing = new SqlCommand(
                    @"SELECT NotificationId,SmsStatus,SmsCreatedAt
                      FROM dbo.New_Receipts WITH (UPDLOCK,HOLDLOCK)
                      WHERE ReceiptId=@ReceiptId",
                    connection, transaction))
                {
                    existing.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
                    using (var reader = existing.ExecuteReader())
                    {
                        if (reader.Read() && reader["SmsCreatedAt"] != DBNull.Value)
                        {
                            string status = Convert.ToString(reader["SmsStatus"]);
                            reader.Close();
                            transaction.Rollback();
                            return Result(false, status == "Sent"
                                ? "The paid-receipt SMS was already sent."
                                : "An SMS attempt for this payment was already recorded. An authorized user can resend it.");
                        }
                    }
                }
            }

            using (var updateReceipt = new SqlCommand(
                @"UPDATE dbo.New_Receipts
                  SET TokenHash=@TokenHash,
                      TokenExpiresAt=DATEADD(DAY,@ExpiryDays,SYSUTCDATETIME()),
                      TokenCreatedAt=SYSUTCDATETIME(),
                      NotificationId=COALESCE(NotificationId,0)+1,
                      NotificationType=@NotificationType,MobileNumber=@Mobile,
                      SmsStatus='Sending',ProviderResponse=NULL,
                      SmsCreatedAt=SYSUTCDATETIME(),SmsSentAt=NULL
                  OUTPUT INSERTED.NotificationId
                  WHERE ReceiptId=@ReceiptId AND Status='Paid' AND IsDeleted=0
                    AND (@Resend=1 OR SmsCreatedAt IS NULL)",
                connection, transaction))
            {
                updateReceipt.Parameters.Add("@TokenHash", SqlDbType.VarBinary, 32).Value = HashToken(token);
                updateReceipt.Parameters.Add("@ExpiryDays", SqlDbType.Int).Value = expiryDays;
                updateReceipt.Parameters.Add("@NotificationType", SqlDbType.VarChar, 20).Value = resend ? "Resend" : "Paid";
                updateReceipt.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = Convert.ToString(row["MobileNumber"]);
                updateReceipt.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
                updateReceipt.Parameters.Add("@Resend", SqlDbType.Bit).Value = resend;
                object id = updateReceipt.ExecuteScalar();
                if (id == null || id == DBNull.Value)
                    throw new InvalidOperationException("The receipt could not record the SMS attempt.");
                notificationId = Convert.ToInt64(id);
            }
            transaction.Commit();
        }

        string downloadUrl = new Uri(baseUri, "ReceiptPdf.aspx?token=" + Uri.EscapeDataString(token)).AbsoluteUri;
        string message = "Mandai receipt " + Convert.ToString(row["ReceiptNumber"]) +
            " paid. Amount Rs." + Convert.ToDecimal(row["TotalAmount"]).ToString("0.00") +
            ". Download PDF: " + downloadUrl;
        var delivery = SmsGateway.SendAcl(Convert.ToString(row["MobileNumber"]), message);
        int updated = Database.Execute(
            @"UPDATE dbo.New_Receipts
              SET SmsStatus=@Status,ProviderResponse=@Response,
                  SmsSentAt=CASE WHEN @Success=1 THEN SYSUTCDATETIME() ELSE NULL END
              WHERE ReceiptId=@ReceiptId AND NotificationId=@NotificationId AND SmsStatus='Sending'",
            new SqlParameter("@Status", delivery.Success ? "Sent" : "Failed"),
            new SqlParameter("@Response", Limit(delivery.Response, 1000)),
            new SqlParameter("@Success", delivery.Success),
            new SqlParameter("@ReceiptId", receiptId),
            new SqlParameter("@NotificationId", notificationId));
        if (updated != 1)
            throw new InvalidOperationException("The SMS delivery result could not be saved to the receipt.");

        return Result(delivery.Success, delivery.Success
            ? "Receipt PDF link sent by SMS."
            : "Receipt is paid, but SMS delivery failed: " + delivery.Response);
    }

    static string CreateToken()
    {
        byte[] bytes = new byte[32];
        using (var random = RandomNumberGenerator.Create())
            random.GetBytes(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    static byte[] HashToken(string token)
    {
        using (var sha = SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? ""));
    }

    static string Limit(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
        return value.Substring(0, maxLength);
    }

    static SendResult Result(bool sent, string message)
    {
        return new SendResult { Sent = sent, Message = message };
    }
}
