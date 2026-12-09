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
            var table = Database.Table(
                @"SELECT r.*,c.FullName AS CustomerName,c.MobileNumber,m.MarketName,u.FullName AS EmployeeName,
                         rt.TypeName,p.OtaGaleNo,fp.BusinessType,fp.LicenseValidFrom,fp.LicenseValidTo,
                         (SELECT TOP 1 Particulars FROM ReceiptDetails d
                          WHERE d.ReceiptId=r.ReceiptId ORDER BY d.ReceiptDetailId) AS Particulars
                  FROM Receipts r
                  INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                  INNER JOIN Markets m ON m.MarketId=r.MarketId
                  INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  INNER JOIN PropertyDetails p ON p.PropertyId=r.PropertyId
                  LEFT JOIN FeriParvanaPermits fp ON fp.PermitId=r.FeriParvanaPermitId
                  WHERE r.ReceiptId=@Id AND r.IsDeleted=0",
                new SqlParameter("@Id", ReceiptId));
            if (table.Rows.Count == 0) { lblMessage.Text = "Receipt not found."; return; }
            var r = table.Rows[0];
            string typeName = Convert.ToString(r["TypeName"]);
            if (!Security.CanAccessReceiptType(typeName))
            {
                Response.StatusCode = 404;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            bool isPheriParvana = Security.IsPheriParvanaType(typeName);
            ltNumber.Text = System.Web.HttpUtility.HtmlEncode(Convert.ToString(r["ReceiptNumber"]));
            hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + ReceiptId);
            var details = new StringBuilder();
            details.Append("<p><strong>Customer:</strong> ").Append(Encode(r["CustomerName"]))
                .Append(" (").Append(Encode(r["MobileNumber"])).Append(")<br/>")
                .Append("<strong>Market:</strong> ").Append(Encode(r["MarketName"])).Append("<br/>")
                .Append("<strong>Receipt Type:</strong> ").Append(Encode(typeName)).Append("<br/>")
                .Append("<strong>Employee:</strong> ").Append(Encode(r["EmployeeName"])).Append("<br/>");
            if (!isPheriParvana)
                details.Append("<strong>OTA/Gale:</strong> ").Append(Encode(r["OtaGaleNo"])).Append("<br/>");
            details.Append("<strong>Date:</strong> ").Append(Convert.ToDateTime(r["IssueDate"]).ToString("dd-MM-yyyy"))
                .Append("</p>");

            if (isPheriParvana)
            {
                details.Append("<p><strong>Applicant Address:</strong> ").Append(Encode(r["ApplicantAddress"])).Append("<br/>")
                    .Append("<strong>Business Type:</strong> ").Append(Encode(r["BusinessType"])).Append("<br/>")
                    .Append("<strong>Validity:</strong> ").Append(FormatDate(r["LicenseValidFrom"]))
                    .Append(" to ").Append(FormatDate(r["LicenseValidTo"])).Append("<br/>")
                    .Append("<strong>Particulars:</strong> ").Append(Encode(r["Particulars"])).Append("</p>");
            }

            details.Append("<p>Base: &#8377;").Append(Convert.ToDecimal(r["BaseAmount"]).ToString("N2")).Append("<br/>")
                .Append("CGST: &#8377;").Append(Convert.ToDecimal(r["CGSTAmount"]).ToString("N2")).Append("<br/>")
                .Append("SGST: &#8377;").Append(Convert.ToDecimal(r["SGSTAmount"]).ToString("N2")).Append("<br/>")
                .Append("Fee: &#8377;").Append(Convert.ToDecimal(r["ParvanaFeeAmount"]).ToString("N2")).Append("<br/>")
                .Append("<strong>Total: &#8377;").Append(Convert.ToDecimal(r["TotalAmount"]).ToString("N2"))
                .Append("</strong></p><p>").Append(Encode(r["AmountInWords"])).Append("</p>")
                .Append("<p>Payment: ").Append(Encode(r["PaymentMode"])).Append(" &nbsp; Status: ")
                .Append(Encode(r["Status"])).Append("</p>");
            if (isPheriParvana)
                details.Append("<p><strong>Notice:</strong> Morning 6:00 AM to 11:00 AM, Evening 4:00 PM to 10:00 PM. " +
                    "Apart from these hours, all handcarts must be kept at their respective residences " +
                    "in accordance with Section 386(2).</p>");
            ltDetails.Text = details.ToString();
            btnVoid.Visible = Security.CurrentRole() == "SuperAdmin" && Convert.ToString(r["Status"]) != "Void";
        }

        protected void btnVoid_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (Security.CurrentRole() != "SuperAdmin" || !Security.CanAccessReceipt(ReceiptId)) return;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    using (var get = new SqlCommand("SELECT ReceiptNumber,Status,MarketId,FinancialYear,TotalAmount FROM Receipts WHERE ReceiptId=@Id", connection, transaction))
                    {
                        get.Parameters.AddWithValue("@Id", ReceiptId);
                        using (var reader = get.ExecuteReader())
                        {
                            if (!reader.Read()) { lblMessage.Text = "Receipt not found."; transaction.Rollback(); return; }
                            if (Convert.ToString(reader["Status"]) == "Void") { lblMessage.Text = "Receipt is already void."; transaction.Rollback(); return; }
                            reader.Close();
                        }
                    }

                    using (var update = new SqlCommand(
                        @"UPDATE Receipts SET Status='Void',VoidReason='Voided from department panel',
                          VoidedBy=@UserId,UpdatedAt=SYSUTCDATETIME() WHERE ReceiptId=@Id",
                        connection, transaction))
                    { update.Parameters.AddWithValue("@UserId", Security.CurrentUserId()); update.Parameters.AddWithValue("@Id", ReceiptId); update.ExecuteNonQuery(); }

                    using (var audit = new SqlCommand(
                        @"INSERT INTO AuditLogs(UserId,Action,EntityType,EntityId,BeforeJson,AfterJson,IPAddress)
                          VALUES(@UserId,'VOID','Receipt',@EntityId,'{""status"":""Paid""}','{""status"":""Void""}',@Ip)",
                        connection, transaction))
                    { audit.Parameters.AddWithValue("@UserId", Security.CurrentUserId()); audit.Parameters.AddWithValue("@EntityId", ReceiptId.ToString()); audit.Parameters.AddWithValue("@Ip", Request.UserHostAddress ?? ""); audit.ExecuteNonQuery(); }
                    transaction.Commit();
                    LoadReceipt();
                    lblMessage.CssClass = "success";
                    lblMessage.Text = "Receipt voided.";
                }
                catch (Exception ex) { transaction.Rollback(); lblMessage.Text = ex.Message; }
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
    }
}
