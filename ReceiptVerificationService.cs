using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using QRCoder;

public static class ReceiptVerificationService
{
    public sealed class IssuedToken
    {
        public string Token { get; private set; }
        public string Url { get; private set; }
        public byte[] QrImage { get; private set; }

        internal IssuedToken(string token, string url, byte[] qrImage)
        {
            Token = token;
            Url = url;
            QrImage = qrImage;
        }

        public string QrMarkup()
        {
            return "<img class=\"receipt-verification-image\" alt=\"Scan to verify this receipt\" " +
                "src=\"data:image/png;base64," + Convert.ToBase64String(QrImage) + "\" />";
        }
    }

    public static IssuedToken Create(SqlConnection connection, SqlTransaction transaction,
        long receiptId, Uri requestUrl)
    {
        string token = CreateToken();
        string url = CreateVerificationUrl(token, requestUrl);
        byte[] qrImage = CreateQrImage(url);

        using (var command = new SqlCommand(
            @"UPDATE dbo.New_Receipts
              SET VerificationTokenHash=@TokenHash,
                  VerificationTokenCreatedAt=SYSUTCDATETIME(),
                  VerificationRevokedAt=NULL,VerificationRevokedBy=NULL
              WHERE ReceiptId=@ReceiptId",
            connection, transaction))
        {
            command.Parameters.Add("@TokenHash", SqlDbType.VarBinary, 32).Value = HashToken(token);
            command.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("The receipt was not found while issuing its verification token.");
        }

        return new IssuedToken(token, url, qrImage);
    }

    public static IssuedToken Create(long receiptId, Uri requestUrl)
    {
        using (var connection = Database.OpenConnection())
        using (var transaction = connection.BeginTransaction())
        {
            try
            {
                IssuedToken issued = Create(connection, transaction, receiptId, requestUrl);
                transaction.Commit();
                return issued;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    public static DataTable FindReceipt(string token)
    {
        if (!IsValidToken(token))
            return new DataTable();

        return Database.Table(
            @"            SELECT TOP 1 r.ReceiptNumber,r.IssueDate,rt.TypeName,
                     pd.OtaGaleNo AS CustomerIdentification,
                     ptn.PTNNumber,
                   COALESCE(r.TotalPayableAmount,r.TotalAmount) AS TotalPayableAmount,
                     paid.AmountPaid,
                     CASE WHEN payable.TotalPayableAmount>paid.AmountPaid
                          THEN payable.TotalPayableAmount-paid.AmountPaid ELSE 0 END AS OutstandingAmount,
                     CASE WHEN r.Status='Void' THEN 'Void'
                          WHEN r.Status='Paid' AND paid.AmountPaid>=payable.TotalPayableAmount THEN 'Paid'
                          WHEN paid.AmountPaid>0 THEN 'Partially paid'
                          ELSE 'Pending' END AS VerificationStatus
              FROM dbo.New_Receipts r
              INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
              LEFT JOIN dbo.PropertyDetails pd ON pd.PropertyId=r.PropertyId
              OUTER APPLY (
                  SELECT SUM(CASE WHEN pt.Status='Reversal' THEN -pt.Amount ELSE pt.Amount END) AS Amount
                  FROM dbo.Payment pt
                  WHERE pt.ReceiptId=r.ReceiptId AND pt.RecordType='PaymentTransaction'
                    AND pt.Status IN ('Success','Reversal')
              ) transactionPayments
              OUTER APPLY (
                  SELECT SUM(p.Amount) AS Amount
                  FROM dbo.Payment p
                  WHERE p.ReceiptId=r.ReceiptId AND p.RecordType='Payment' AND p.Status='Success'
              ) gatewayPayments
              OUTER APPLY (
                  SELECT COALESCE(
                      r.AmountReceived,
                      transactionPayments.Amount,
                      gatewayPayments.Amount,
                      CASE WHEN r.Status='Paid' THEN r.TotalAmount END,
                      0) AS AmountPaid
              ) paid
              OUTER APPLY (
                  SELECT TOP 1 i.PtnNumber AS PTNNumber
                  FROM dbo.Mandai i
                  WHERE i.CustomerId=r.CustomerId AND i.RecordType='CustomerIdentity' AND i.IsActive=1
                  ORDER BY i.RecordId DESC
              ) ptn
              WHERE r.VerificationTokenHash=@TokenHash AND r.VerificationRevokedAt IS NULL
                AND r.IsDeleted=0",
            new SqlParameter("@TokenHash", SqlDbType.VarBinary, 32) { Value = HashToken(token) });
    }

    static string CreateVerificationUrl(string token, Uri requestUrl)
    {
        string configuredBaseUrl = ConfigurationManager.AppSettings["Receipts:PublicBaseUrl"];
        Uri baseUri;
        if (!string.IsNullOrWhiteSpace(configuredBaseUrl))
        {
            if (!Uri.TryCreate(configuredBaseUrl.Trim().TrimEnd('/') + "/",
                    UriKind.Absolute, out baseUri) ||
                baseUri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(baseUri.UserInfo) ||
                !string.IsNullOrEmpty(baseUri.Query) ||
                !string.IsNullOrEmpty(baseUri.Fragment))
                throw new ConfigurationErrorsException(
                    "Receipts:PublicBaseUrl must be an HTTPS base URL without credentials, query, or fragment.");
        }
        else
        {
            if (requestUrl == null || requestUrl.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(requestUrl.UserInfo))
                throw new InvalidOperationException(
                    "Receipt verification requires an HTTPS request or a valid Receipts:PublicBaseUrl.");

            string appPath = HttpRuntime.AppDomainAppVirtualPath;
            if (string.IsNullOrEmpty(appPath) || appPath == "/")
                appPath = "/";
            else
                appPath = appPath.TrimEnd('/') + "/";

            baseUri = new Uri(requestUrl.GetLeftPart(UriPartial.Authority) + appPath);
        }

        return new Uri(baseUri,
            "ReceiptVerification.aspx?token=" + HttpUtility.UrlEncode(token)).AbsoluteUri;
    }

    static byte[] CreateQrImage(string url)
    {
        using (QRCodeData qrData = QRCodeGenerator.GenerateQrCode(
            url, QRCodeGenerator.ECCLevel.Q))
        using (var qrCode = new PngByteQRCode(qrData))
        {
            return qrCode.GetGraphic(5);
        }
    }

    static string CreateToken()
    {
        byte[] bytes = new byte[32];
        using (var random = RandomNumberGenerator.Create())
            random.GetBytes(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=')
            .Replace('+', '-').Replace('/', '_');
    }

    static bool IsValidToken(string token)
    {
        if (string.IsNullOrEmpty(token) || token.Length != 43)
            return false;

        foreach (char character in token)
        {
            if (!(character >= 'A' && character <= 'Z') &&
                !(character >= 'a' && character <= 'z') &&
                !(character >= '0' && character <= '9') &&
                character != '-' && character != '_')
                return false;
        }

        return true;
    }

    static byte[] HashToken(string token)
    {
        using (var sha = SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? ""));
    }
}
