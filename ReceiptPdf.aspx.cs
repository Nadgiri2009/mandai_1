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
                    !Security.CanAccessReceipt(receiptId))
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
            if (!tokenDownload && !Security.CanPrintReceiptType(Convert.ToString(row["TypeName"])))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "ReceiptPdf",
                    Convert.ToString(row["ReceiptId"]),
                    "Unauthorized attempt to download a receipt PDF.", null, null, false,
                    "Receipt print permission is required.");
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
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
                @"WHERE r.TokenHash=@TokenHash AND r.TokenExpiresAt>SYSUTCDATETIME()
                    AND r.Status='Paid' AND r.IsDeleted=0",
                new SqlParameter("@TokenHash", SqlDbType.VarBinary, 32) { Value = hash });
            if (table.Rows.Count > 0)
                Database.Execute(
                    @"UPDATE New_Receipts SET LastDownloadedAt=SYSUTCDATETIME()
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
                         r.PTNNumber,
                         COALESCE(r.PreviousPendingAmount,0) AS PreviousPendingAmount,
                         COALESCE(r.PreviousAmountPaid,0) AS PreviousAmountPaid,
                         COALESCE(r.CurrentAmount,r.TotalAmount) AS CurrentAmount,
                         COALESCE(r.TotalPayableAmount,r.TotalAmount) AS TotalPayableAmount,
                         COALESCE(r.AmountReceived,
                             CASE WHEN r.Status='Paid' THEN COALESCE(r.TotalPayableAmount,r.TotalAmount) ELSE 0 END) AS AmountReceived,
                         COALESCE(r.RemainingPendingAmount,
                             CASE WHEN COALESCE(r.TotalPayableAmount,r.TotalAmount)-
                                       COALESCE(r.AmountReceived,CASE WHEN r.Status='Paid'
                                           THEN COALESCE(r.TotalPayableAmount,r.TotalAmount) ELSE 0 END)>0
                                  THEN COALESCE(r.TotalPayableAmount,r.TotalAmount)-
                                       COALESCE(r.AmountReceived,CASE WHEN r.Status='Paid'
                                           THEN COALESCE(r.TotalPayableAmount,r.TotalAmount) ELSE 0 END)
                                  ELSE 0 END) AS RemainingPendingAmount,
                         c.FullName AS CustomerName,c.MobileNumber,m.MarketName,rt.TypeName,
                         u.FullName AS EmployeeName,p.OtaGaleNo,
                         pm.PethNameMr,pm.PethNameEn,zm.ZoneName,zm.ZoneNameMr,
                         fp.LicenseValidFrom,fp.LicenseValidTo,fp.BusinessType,r.ApplicantAddress,
                         r.Particulars AS Particulars,r.GaleNoSnapshot,r.GaleLocationSnapshot,r.GaleOwnerSnapshot,
                         r.OwnerAddressSnapshot,r.OwnerMobileNumberSnapshot,r.GSTRegisteredSnapshot,
                         r.GSTINSnapshot,r.RentTypeSnapshot,r.RentAmountSnapshot,
                         transactionDetail.TransactionId,transactionDetail.GatewayPaymentId,
                         transactionDetail.GatewayOrderId
                  FROM New_Receipts r
                  INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                  INNER JOIN Markets m ON m.MarketId=r.MarketId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                  INNER JOIN PropertyDetails p ON p.PropertyId=r.PropertyId
                  LEFT JOIN PethMaster pm ON pm.PethId=r.PethId
                  LEFT JOIN ZoneMaster zm ON zm.ZoneId=r.ZoneId
                  LEFT JOIN FeriParvanaPermits fp ON fp.PermitId=r.FeriParvanaPermitId
                  OUTER APPLY (
                      SELECT TOP 1 TransactionId,GatewayPaymentId,GatewayOrderId
                      FROM dbo.Payment pt
                      WHERE pt.ReceiptId=r.ReceiptId AND pt.RecordType='PaymentTransaction'
                        AND pt.Status='Success'
                      ORDER BY pt.RecordId DESC
                  ) transactionDetail
                  " + filter,
                parameters);
        }
    }
}
