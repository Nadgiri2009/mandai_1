using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;

namespace MandaiSystem
{
    public partial class ReceiptDetail : System.Web.UI.Page
    {
        long ReceiptId
        {
            get { long id; return long.TryParse(Request.QueryString["id"], out id) ? id : 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (IsPostBack) return;
            LoadReceipt();
        }

        void LoadReceipt()
        {
            if (!Security.CanAccessReceipt(ReceiptId))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", ReceiptId.ToString(),
                    "Unauthorized attempt to view receipt details.", null, null, false,
                    "Receipt type or market access denied.");
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            var table = Database.Table(
                @"SELECT r.ReceiptNumber,r.IssueDate,r.BaseAmount,r.CGSTAmount,r.SGSTAmount,
                         r.ParvanaFeeAmount,r.TotalAmount,r.AmountInWords,r.PaymentMode,r.Status,
                         r.ApplicantAddress,r.Particulars,r.PTNNumber,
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
                         c.FullName AS CustomerName,c.MobileNumber,m.MarketName,u.FullName AS EmployeeName,
                         rt.TypeName,p.OtaGaleNo,fp.BusinessType,fp.LicenseValidFrom,fp.LicenseValidTo,
                         pm.PethNameMr,pm.PethNameEn,zm.ZoneName,zm.ZoneNameMr,
                         r.GaleNoSnapshot,r.GaleLocationSnapshot,r.GaleOwnerSnapshot,
                         r.OwnerAddressSnapshot,r.OwnerMobileNumberSnapshot,r.GSTRegisteredSnapshot,
                         r.GSTINSnapshot,r.RentTypeSnapshot,r.RentAmountSnapshot,
                         transactionDetail.TransactionId,transactionDetail.GatewayPaymentId,
                         transactionDetail.GatewayOrderId
                  FROM New_Receipts r
                  INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                  INNER JOIN Markets m ON m.MarketId=r.MarketId
                  INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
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
                  WHERE r.ReceiptId=@Id AND r.IsDeleted=0",
                new SqlParameter("@Id", ReceiptId));
            if (table.Rows.Count == 0)
            {
                AuditLogger.Write(Context, "VIEW_FAILED", "Receipt", ReceiptId.ToString(),
                    "Receipt details could not be opened.", null, null, false,
                    "Receipt was not found or is no longer active.");
                lblMessage.Text = "Receipt not found.";
                return;
            }
            var r = table.Rows[0];
            string typeName = Convert.ToString(r["TypeName"]);
            if (!Security.CanAccessReceiptType(typeName))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", ReceiptId.ToString(),
                    "Unauthorized attempt to view receipt details.", null, null, false,
                    "Receipt type access denied.");
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            bool isPheriParvana = Security.IsPheriParvanaType(typeName);
            ReceiptVerificationService.IssuedToken verification =
                ReceiptVerificationService.Create(ReceiptId, Request.Url);
            ltVerificationQr.Text = verification.QrMarkup();
            AuditLogger.Write(Context, "VIEW", "Receipt", ReceiptId.ToString(),
                "Receipt details viewed.",
                null,
                new System.Collections.Generic.Dictionary<string, object>
                {
                    { "receiptNumber", Convert.ToString(r["ReceiptNumber"]) },
                    { "status", Convert.ToString(r["Status"]) }
                }, true, null);
            ltNumber.Text = System.Web.HttpUtility.HtmlEncode(Convert.ToString(r["ReceiptNumber"]));
            hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + ReceiptId);
            var details = new StringBuilder("<dl class=\"receipt-summary\">");
            details.Append("<div class=\"receipt-detail-row\"><dt>Customer</dt><dd>")
                .Append(Encode(r["CustomerName"]))
                .Append("<small class=\"receipt-subvalue\">").Append(Encode(r["MobileNumber"]))
                .Append("</small></dd></div>");
            AppendReceiptRow(details, "Market", Convert.ToString(r["MarketName"]));
            AppendReceiptRow(details, "Receipt type", typeName);
            string pethName = JoinLocalizedNames(r["PethNameMr"], r["PethNameEn"]);
            if (!string.IsNullOrWhiteSpace(pethName))
                AppendReceiptRow(details, "Peth", pethName);
            string zoneName = JoinLocalizedNames(r["ZoneNameMr"], r["ZoneName"]);
            if (!string.IsNullOrWhiteSpace(zoneName))
                AppendReceiptRow(details, "Zone", zoneName);
            AppendReceiptRow(details, "Collected by", Convert.ToString(r["EmployeeName"]));
            if (!string.IsNullOrWhiteSpace(Convert.ToString(r["PTNNumber"])))
                AppendReceiptRow(details, "PTN number", Convert.ToString(r["PTNNumber"]));
            if (!isPheriParvana)
                AppendReceiptRow(details,
                    string.Equals(typeName, "Hawker", StringComparison.OrdinalIgnoreCase)
                        ? "Hawker/Property"
                        : "OTA/Gale",
                    string.Equals(typeName, "Gale", StringComparison.OrdinalIgnoreCase) &&
                        r["GaleNoSnapshot"] != DBNull.Value
                        ? Convert.ToString(r["GaleNoSnapshot"])
                        : Convert.ToString(r["OtaGaleNo"]));
            if (string.Equals(typeName, "Gale", StringComparison.OrdinalIgnoreCase))
            {
                AppendOptionalReceiptRow(details, "Gale Location", r["GaleLocationSnapshot"]);
                AppendOptionalReceiptRow(details, "Gale Owner", r["GaleOwnerSnapshot"]);
                AppendOptionalReceiptRow(details, "Owner address", r["OwnerAddressSnapshot"]);
                AppendOptionalReceiptRow(details, "Owner mobile", r["OwnerMobileNumberSnapshot"]);
                if (r["GSTRegisteredSnapshot"] != DBNull.Value)
                {
                    bool gstRegistered = Convert.ToBoolean(r["GSTRegisteredSnapshot"]);
                    AppendReceiptRow(details, "GST registered", gstRegistered ? "Yes" : "No");
                    if (gstRegistered)
                        AppendOptionalReceiptRow(details, "GSTIN", r["GSTINSnapshot"]);
                }
                AppendOptionalReceiptRow(details, "Rent type", r["RentTypeSnapshot"]);
                if (r["RentAmountSnapshot"] != DBNull.Value)
                    AppendAmountRow(details, "Applicable rent", r["RentAmountSnapshot"]);
            }
            AppendReceiptRow(details, "Payment date", Convert.ToDateTime(r["IssueDate"]).ToString("dd-MM-yyyy"));
            AppendOptionalReceiptRow(details, "Transaction ID",
                r["GatewayPaymentId"] == DBNull.Value ? r["TransactionId"] : r["GatewayPaymentId"]);
            AppendOptionalReceiptRow(details, "Gateway order ID", r["GatewayOrderId"]);

            if (isPheriParvana)
            {
                AppendReceiptRow(details, "Applicant address", Convert.ToString(r["ApplicantAddress"]));
                AppendReceiptRow(details, "Business type", Convert.ToString(r["BusinessType"]));
                AppendReceiptRow(details, "Validity",
                    FormatDate(r["LicenseValidFrom"]) + " to " + FormatDate(r["LicenseValidTo"]));
                AppendReceiptRow(details, "Particulars", Convert.ToString(r["Particulars"]));
            }

            details.Append("</dl><section class=\"receipt-amounts\" aria-label=\"Receipt amount breakdown\">");
            if (Convert.ToDecimal(r["PreviousPendingAmount"]) > 0m)
                AppendAmountRow(details, "Previous outstanding", r["PreviousPendingAmount"]);
            if (Convert.ToDecimal(r["PreviousAmountPaid"]) > 0m)
                AppendAmountRow(details, "Previously paid", r["PreviousAmountPaid"]);
            AppendAmountRow(details, "Base amount", r["BaseAmount"]);
            if (string.Equals(typeName, "Hawker", StringComparison.OrdinalIgnoreCase))
                details.Append("<div class=\"receipt-amount-line\"><span>GST</span><strong>Not applicable</strong></div>");
            else
            {
                AppendAmountRow(details, "CGST", r["CGSTAmount"]);
                AppendAmountRow(details, "SGST", r["SGSTAmount"]);
            }
            AppendAmountRow(details, "Parvana fee", r["ParvanaFeeAmount"]);
            AppendAmountRow(details, "Current amount", r["CurrentAmount"]);
            AppendAmountRow(details, "Amount received this transaction", r["AmountReceived"]);
            details.Append("<div class=\"receipt-total\"><span>Total amount payable</span><strong>&#8377;")
                .Append(Convert.ToDecimal(r["TotalPayableAmount"]).ToString("N2"))
                .Append("</strong></div>");
            AppendAmountRow(details, "Remaining outstanding", r["RemainingPendingAmount"]);
            details.Append("</section>")
                .Append("<p class=\"receipt-amount-words\"><span>Amount in words</span><strong>")
                .Append(Encode(r["AmountInWords"])).Append("</strong></p>")
                .Append("<div class=\"receipt-payment\"><div><span>Payment mode</span><strong>")
                .Append(Encode(r["PaymentMode"])).Append("</strong></div><div><span>Status</span><strong class=\"receipt-status\">")
                .Append(Encode(Convert.ToDecimal(r["RemainingPendingAmount"]) > 0m
                    ? "Partially paid" : Convert.ToString(r["Status"])))
                .Append("</strong></div></div>");
            if (isPheriParvana)
                details.Append("<p class=\"receipt-notice\"><strong>Notice:</strong> Morning 6:00 AM to 11:00 AM, " +
                    "Evening 4:00 PM to 10:00 PM. Apart from these hours, all handcarts must be kept at their " +
                    "respective residences in accordance with Section 386(2).</p>");
            ltDetails.Text = details.ToString();
            btnVoid.Visible = Security.CurrentRole() == "SuperAdmin" && Convert.ToString(r["Status"]) != "Void";
        }

        protected void btnVoid_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (Security.CurrentRole() != "SuperAdmin" || !Security.CanAccessReceipt(ReceiptId))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", ReceiptId.ToString(),
                    "Unauthorized attempt to void a receipt.", null, null, false,
                    "SuperAdmin role and receipt type access required.");
                return;
            }
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    string previousStatus;
                    string receiptNumber;
                    decimal totalAmount;
                    using (var get = new SqlCommand("SELECT ReceiptNumber,Status,MarketId,FinancialYear,TotalAmount FROM New_Receipts WHERE ReceiptId=@Id", connection, transaction))
                    {
                        get.Parameters.AddWithValue("@Id", ReceiptId);
                        using (var reader = get.ExecuteReader())
                        {
                            if (!reader.Read()) { lblMessage.Text = "Receipt not found."; transaction.Rollback(); return; }
                            if (Convert.ToString(reader["Status"]) == "Void") { lblMessage.Text = "Receipt is already void."; transaction.Rollback(); return; }
                            receiptNumber = Convert.ToString(reader["ReceiptNumber"]);
                            previousStatus = Convert.ToString(reader["Status"]);
                            totalAmount = Convert.ToDecimal(reader["TotalAmount"]);
                            reader.Close();
                        }
                    }

                    using (var update = new SqlCommand(
                        @"UPDATE New_Receipts SET Status='Void',VoidReason='Voided from department panel',
                          VoidedBy=@UserId,UpdatedAt=SYSUTCDATETIME() WHERE ReceiptId=@Id",
                        connection, transaction))
                    { update.Parameters.AddWithValue("@UserId", Security.CurrentUserId()); update.Parameters.AddWithValue("@Id", ReceiptId); update.ExecuteNonQuery(); }

                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Receipt",
                        ReceiptId.ToString(), "Receipt voided by an administrator.",
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "receiptNumber", receiptNumber },
                            { "status", previousStatus }
                        },
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "status", "Void" },
                            { "totalAmount", totalAmount }
                        }, true, null);
                    transaction.Commit();
                    LoadReceipt();
                    lblMessage.CssClass = "success";
                    lblMessage.Text = "Receipt voided.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    AuditLogger.Write(Context, "STATUS_CHANGE_FAILED", "Receipt", ReceiptId.ToString(),
                        "Receipt void operation failed.", null, null, false,
                        "Void transaction did not complete.");
                    lblMessage.Text = ex.Message;
                }
            }
        }

        static string Encode(object value)
        {
            return value == null || value == DBNull.Value
                ? ""
                : System.Web.HttpUtility.HtmlEncode(Convert.ToString(value));
        }

        static string FormatDate(object value)
        {
            return value == null || value == DBNull.Value
                ? ""
                : Convert.ToDateTime(value).ToString("dd-MM-yyyy");
        }

        static string JoinLocalizedNames(object marathiValue, object englishValue)
        {
            string marathi = marathiValue == null || marathiValue == DBNull.Value
                ? ""
                : Convert.ToString(marathiValue).Trim();
            string english = englishValue == null || englishValue == DBNull.Value
                ? ""
                : Convert.ToString(englishValue).Trim();
            if (string.IsNullOrWhiteSpace(marathi)) return english;
            if (string.IsNullOrWhiteSpace(english)) return marathi;
            return marathi + " / " + english;
        }

        static void AppendReceiptRow(StringBuilder html, string label, string value)
        {
            html.Append("<div class=\"receipt-detail-row\"><dt>")
                .Append(System.Web.HttpUtility.HtmlEncode(label))
                .Append("</dt><dd>").Append(System.Web.HttpUtility.HtmlEncode(value ?? ""))
                .Append("</dd></div>");
        }

        static void AppendOptionalReceiptRow(StringBuilder html, string label, object value)
        {
            if (value == null || value == DBNull.Value ||
                string.IsNullOrWhiteSpace(Convert.ToString(value)))
                return;
            AppendReceiptRow(html, label, Convert.ToString(value));
        }

        static void AppendAmountRow(StringBuilder html, string label, object value)
        {
            html.Append("<div class=\"receipt-amount-line\"><span>")
                .Append(System.Web.HttpUtility.HtmlEncode(label))
                .Append("</span><strong>&#8377;")
                .Append(Convert.ToDecimal(value).ToString("N2"))
                .Append("</strong></div>");
        }
    }
}
