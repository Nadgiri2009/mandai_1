using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.UI;

namespace MandaiSystem
{
    public partial class ReceiptPdf : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            DataTable receipt;
            string token = Request.QueryString["token"];
            if (!string.IsNullOrWhiteSpace(token))
            {
                receipt = LoadByToken(token);
            }
            else
            {
                Security.RequireLogin();
                long receiptId;
                if (!long.TryParse(Request.QueryString["id"], out receiptId) ||
                    !CanAccessReceipt(receiptId))
                {
                    AuditLogger.Write(Context, "ACCESS_DENIED", "ReceiptPdf", Request.QueryString["id"],
                        "Unauthorized attempt to download a receipt PDF.", null, null, false,
                        "Receipt access check failed.");
                    Response.StatusCode = 404;
                    Response.SuppressContent = true;
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                receipt = LoadPaidReceipt(receiptId);
            }

            if (receipt.Rows.Count == 0)
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "ReceiptPdf",
                    string.IsNullOrWhiteSpace(token) ? Request.QueryString["id"] : null,
                    "Receipt PDF could not be downloaded.", null, null, false,
                    "Receipt is unavailable or the download token is invalid.");
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            DataRow row = receipt.Rows[0];
            bool tokenDownload = !string.IsNullOrWhiteSpace(token);
            if (!Security.CanAccessReceiptType(Convert.ToString(row["TypeName"])) &&
                (!tokenDownload || Security.CurrentUserId() != 0))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "ReceiptPdf", null,
                    "Unauthorized attempt to download a receipt PDF.", null, null, false,
                    "Receipt type access denied.");
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            ReceiptVerificationService.IssuedToken verification =
                ReceiptVerificationService.Create(Convert.ToInt64(row["ReceiptId"]), Request.Url);
            if (!receipt.Columns.Contains("VerificationQrImage"))
                receipt.Columns.Add("VerificationQrImage", typeof(byte[]));
            row["VerificationQrImage"] = verification.QrImage;
            byte[] pdf = ReceiptPdfGenerator.Generate(row);
            string number = Convert.ToString(row["ReceiptNumber"]);
            AuditLogger.Write(Context, "DOWNLOAD", "ReceiptPdf", number,
                "Receipt PDF generated for download.", null,
                new System.Collections.Generic.Dictionary<string, object>
                {
                    { "receiptNumber", number },
                    { "tokenDownload", tokenDownload }
                }, true, null);
            string safeName = "MandaiReceipt-" + number.Replace("/", "-").Replace("\\", "-") + ".pdf";
            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + safeName + "\"");
            Response.AddHeader("Content-Length", pdf.Length.ToString());
            Response.AddHeader("X-Content-Type-Options", "nosniff");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.BinaryWrite(pdf);
            Context.ApplicationInstance.CompleteRequest();
        }

        DataTable LoadByToken(string token)
        {
            if (token.Length < 40 || token.Length > 64)
                return new DataTable();

            byte[] hash;
            using (var sha = SHA256.Create())
                hash = sha.ComputeHash(Encoding.UTF8.GetBytes(token));

            var table = LoadReceipt(
                @"INNER JOIN ReceiptDownloadTokens t ON t.ReceiptId=r.ReceiptId
                    AND t.TokenHash=@TokenHash AND t.ExpiresAt>SYSUTCDATETIME()
                  WHERE r.Status='Paid' AND r.IsDeleted=0",
                new SqlParameter("@TokenHash", SqlDbType.VarBinary, 32) { Value = hash });
            if (table.Rows.Count > 0)
                Database.Execute(
                    @"UPDATE ReceiptDownloadTokens SET LastDownloadedAt=SYSUTCDATETIME()
                      WHERE TokenHash=@TokenHash",
                    new SqlParameter("@TokenHash", SqlDbType.VarBinary, 32) { Value = hash });
            return table;
        }

        DataTable LoadPaidReceipt(long receiptId)
        {
            return LoadReceipt(
                @"WHERE r.ReceiptId=@ReceiptId AND r.Status='Paid' AND r.IsDeleted=0",
                new SqlParameter("@ReceiptId", receiptId));
        }

        DataTable LoadReceipt(string filter, params SqlParameter[] parameters)
        {
            return Database.Table(
                @"SELECT TOP 1 r.ReceiptId,r.ReceiptNumber,r.IssueDate,r.BaseAmount,r.CGSTAmount,r.SGSTAmount,
                         r.ParvanaFeeAmount,r.TotalAmount,r.AmountInWords,r.PaymentMode,r.Status,
                         COALESCE(rs.PreviousPendingAmount,0) AS PreviousPendingAmount,
                         COALESCE(rs.CurrentAmount,r.TotalAmount) AS CurrentAmount,
                         c.FullName AS CustomerName,c.MobileNumber,m.MarketName,rt.TypeName,
                         u.FullName AS EmployeeName,p.OtaGaleNo,
                         pm.PethNameMr,pm.PethNameEn,zm.ZoneName,zm.ZoneNameMr,
                         fp.LicenseValidFrom,fp.LicenseValidTo,fp.BusinessType,r.ApplicantAddress,
                         (SELECT TOP 1 Particulars FROM ReceiptDetails d
                          WHERE d.ReceiptId=r.ReceiptId ORDER BY d.ReceiptDetailId) AS Particulars
                  FROM Receipts r
                  INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                  INNER JOIN Markets m ON m.MarketId=r.MarketId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                  INNER JOIN PropertyDetails p ON p.PropertyId=r.PropertyId
                  LEFT JOIN PethMaster pm ON pm.PethId=r.PethId
                  LEFT JOIN ZoneMaster zm ON zm.ZoneId=r.ZoneId
                  LEFT JOIN FeriParvanaPermits fp ON fp.PermitId=r.FeriParvanaPermitId
                  LEFT JOIN ReceiptSettlement rs ON rs.ReceiptId=r.ReceiptId
                  " + filter,
                parameters);
        }

        bool CanAccessReceipt(long receiptId)
        {
            return Convert.ToInt32(Database.Scalar(
                @"SELECT COUNT(*)
                  FROM Receipts r
                  WHERE r.ReceiptId=@ReceiptId
                    AND (
                        @Role IN ('SuperAdmin','Admin','Auditor','Market Supervisor')
                        OR (@Role='Employee' AND r.EmployeeUserId=@UserId)
                        OR (@Role='Market Officer' AND EXISTS (
                            SELECT 1 FROM EmployeeMarketAssignment a
                            WHERE a.UserId=@UserId AND a.MarketId=r.MarketId AND a.IsActive=1
                              AND (a.AssignedTo IS NULL OR a.AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))
                        ))
                    )",
                new SqlParameter("@ReceiptId", receiptId),
                new SqlParameter("@Role", Security.CurrentRole()),
                new SqlParameter("@UserId", Security.CurrentUserId()))) > 0;
        }
    }
}
