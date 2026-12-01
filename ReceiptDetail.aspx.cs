using System;
using System.Data;
using System.Data.SqlClient;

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
            if (IsPostBack) return;
            LoadReceipt();
        }

        void LoadReceipt()
        {
            var table = Database.Table(
                @"SELECT r.*,c.FullName AS CustomerName,c.MobileNumber,m.MarketName,u.FullName AS EmployeeName,
                         rt.TypeName,p.OtaGaleNo
                  FROM Receipts r
                  INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                  INNER JOIN Markets m ON m.MarketId=r.MarketId
                  INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  INNER JOIN PropertyDetails p ON p.PropertyId=r.PropertyId
                  WHERE r.ReceiptId=@Id AND r.IsDeleted=0",
                new SqlParameter("@Id", ReceiptId));
            if (table.Rows.Count == 0) { lblMessage.Text = "Receipt not found."; return; }
            var r = table.Rows[0];
            ltNumber.Text = Convert.ToString(r["ReceiptNumber"]);
            hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + ReceiptId);
            ltDetails.Text =
                "<p><strong>Customer:</strong> " + Convert.ToString(r["CustomerName"]) + " (" + Convert.ToString(r["MobileNumber"]) + ")<br/>" +
                "<strong>Market:</strong> " + Convert.ToString(r["MarketName"]) + "<br/>" +
                "<strong>Receipt Type:</strong> " + Convert.ToString(r["TypeName"]) + "<br/>" +
                "<strong>Employee:</strong> " + Convert.ToString(r["EmployeeName"]) + "<br/>" +
                "<strong>OTA/Gale:</strong> " + Convert.ToString(r["OtaGaleNo"]) + "</p>" +
                "<p>Base: &#8377;" + Convert.ToDecimal(r["BaseAmount"]).ToString("N2") + "<br/>" +
                "CGST: &#8377;" + Convert.ToDecimal(r["CGSTAmount"]).ToString("N2") + "<br/>" +
                "SGST: &#8377;" + Convert.ToDecimal(r["SGSTAmount"]).ToString("N2") + "<br/>" +
                "Fee: &#8377;" + Convert.ToDecimal(r["ParvanaFeeAmount"]).ToString("N2") + "<br/>" +
                "<strong>Total: &#8377;" + Convert.ToDecimal(r["TotalAmount"]).ToString("N2") + "</strong></p>" +
                "<p>" + Convert.ToString(r["AmountInWords"]) + "</p>" +
                "<p>Payment: " + Convert.ToString(r["PaymentMode"]) + " &nbsp; Status: " + Convert.ToString(r["Status"]) + "</p>";
            btnVoid.Visible = Security.CurrentRole() == "SuperAdmin" && Convert.ToString(r["Status"]) != "Void";
        }

        protected void btnVoid_Click(object sender, EventArgs e)
        {
            if (Security.CurrentRole() != "SuperAdmin") return;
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
    }
}
