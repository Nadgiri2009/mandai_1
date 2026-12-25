using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class Receipts : System.Web.UI.Page
    {
        public bool CanResendSms { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanViewReceipts())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Receipts", null,
                    "Unauthorized attempt to view receipts.", null, null, false,
                    "Receipt.View or PheriParvana.View is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            CanResendSms = ReceiptSmsService.CanResend(Security.CurrentUserId());
            if (!IsPostBack)
            {
                LoadEmployees();
                ViewState["ReceiptSort"] = "IssueDate";
                ViewState["ReceiptSortDirection"] = "DESC";
                LoadReceipts();
            }
        }

        void LoadEmployees()
        {
            ddlEmployee.Items.Clear();
            ddlEmployee.Items.Add(new ListItem("All employees", ""));
            string sql = "SELECT UserId,FullName FROM dbo.Users";
            if (Security.CurrentRole() == "Employee")
                sql += " WHERE UserId=@UserId";
            sql += " ORDER BY FullName";
            var parameters = Security.CurrentRole() == "Employee"
                ? new[] { new SqlParameter("@UserId", Security.CurrentUserId()) }
                : new SqlParameter[0];
            foreach (DataRow row in Database.Table(sql, parameters).Rows)
                ddlEmployee.Items.Add(new ListItem(Convert.ToString(row["FullName"]), Convert.ToString(row["UserId"])));
        }

        void LoadReceipts()
        {
            if (!Security.CanViewReceipts())
                return;
            var sql = @"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,c.FullName AS CustomerName,
                         m.MarketName,u.FullName AS EmployeeName,r.TotalAmount,r.PaymentMode,r.Status,
                         COALESCE(NULLIF(pm.PethNameMr,N''),pm.PethNameEn) AS PethName
                        FROM New_Receipts r
                        INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                        INNER JOIN Markets m ON m.MarketId=r.MarketId
                        INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                        LEFT JOIN dbo.PethMaster pm ON pm.PethId=r.PethId
                        WHERE r.IsDeleted=0 AND " + Security.ReceiptTypeVisibilityPredicate();
            var parameters = new List<SqlParameter>();
            sql += Security.ReceiptMarketScopePredicate();
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));
            if (!string.IsNullOrEmpty(ddlEmployee.SelectedValue))
            {
                sql += " AND r.EmployeeUserId=@EmployeeId";
                parameters.Add(new SqlParameter("@EmployeeId", Convert.ToInt32(ddlEmployee.SelectedValue)));
            }
            if (!string.IsNullOrEmpty(txtFrom.Text))
            {
                DateTime from;
                if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out from))
                    throw new InvalidOperationException("Select a valid start date.");
                sql += " AND r.IssueDate>=@FromDate";
                parameters.Add(new SqlParameter("@FromDate", from));
            }
            if (!string.IsNullOrEmpty(txtTo.Text))
            {
                DateTime to;
                if (!DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out to))
                    throw new InvalidOperationException("Select a valid end date.");
                sql += " AND r.IssueDate<@ToDate";
                parameters.Add(new SqlParameter("@ToDate", to.AddDays(1)));
            }
            if (!string.IsNullOrEmpty(txtSearch.Text))
            {
                sql += @" AND (r.ReceiptNumber LIKE @Search OR c.FullName LIKE @Search
                              OR m.MarketName LIKE @Search OR u.FullName LIKE @Search
                              OR pm.PethNameMr LIKE @Search OR pm.PethNameEn LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + txtSearch.Text.Trim() + "%"));
            }
            if (!string.IsNullOrEmpty(ddlMode.SelectedValue))
            {
                sql += " AND r.PaymentMode=@PaymentMode";
                parameters.Add(new SqlParameter("@PaymentMode", ddlMode.SelectedValue));
            }
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
            {
                sql += " AND r.Status=@Status";
                parameters.Add(new SqlParameter("@Status", ddlStatus.SelectedValue));
            }

            string sortColumn = GetSortColumn(Convert.ToString(ViewState["ReceiptSort"]));
            string sortDirection = Convert.ToString(ViewState["ReceiptSortDirection"]) == "ASC" ? "ASC" : "DESC";
            sql = "SELECT ROW_NUMBER() OVER(ORDER BY " + sortColumn + " " + sortDirection +
                ",receipts.ReceiptId DESC) AS SerialNumber,receipts.* FROM (" + sql +
                ") receipts ORDER BY " + sortColumn + " " + sortDirection + ",receipts.ReceiptId DESC";
            try
            {
                gvReceipts.DataSource = Database.Table(sql, parameters.ToArray());
                gvReceipts.DataBind();
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not load receipts: " + ex.Message;
            }
        }

        static string GetSortColumn(string sortExpression)
        {
            switch (sortExpression)
            {
                case "ReceiptNumber": return "receipts.ReceiptNumber";
                case "CustomerName": return "receipts.CustomerName";
                case "MarketName": return "receipts.MarketName";
                case "EmployeeName": return "receipts.EmployeeName";
                case "TotalAmount": return "receipts.TotalAmount";
                case "PaymentMode": return "receipts.PaymentMode";
                case "Status": return "receipts.Status";
                default: return "receipts.IssueDate";
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gvReceipts.PageIndex = 0;
            LoadReceipts();
        }

        protected void gvReceipts_Sorting(object sender, GridViewSortEventArgs e)
        {
            string currentSort = Convert.ToString(ViewState["ReceiptSort"]);
            string currentDirection = Convert.ToString(ViewState["ReceiptSortDirection"]);
            ViewState["ReceiptSort"] = e.SortExpression;
            ViewState["ReceiptSortDirection"] =
                currentSort == e.SortExpression && currentDirection == "ASC" ? "DESC" : "ASC";
            gvReceipts.PageIndex = 0;
            LoadReceipts();
        }

        protected void gvReceipts_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvReceipts.PageIndex = e.NewPageIndex;
            LoadReceipts();
        }

        protected void gvReceipts_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ResendReceiptSms")
            {
                if (!ReceiptSmsService.CanResend(Security.CurrentUserId()))
                {
                    AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", Convert.ToString(e.CommandArgument),
                        "Unauthorized attempt to resend receipt SMS.", null, null, false,
                        "Role is not permitted to resend receipt SMS.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Your role is not permitted to resend receipt SMS.";
                    return;
                }

                long receiptId = Convert.ToInt64(e.CommandArgument);
                if (!Security.CanAccessReceipt(receiptId))
                {
                    AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", receiptId.ToString(),
                        "Unauthorized attempt to access a receipt.", null, null, false,
                        "Receipt type access denied.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "You are not authorized to access this receipt type.";
                    return;
                }
                var result = ReceiptSmsService.SendPaidReceipt(receiptId, Request.Url, true);
                AuditLogger.Write(Context, "RESEND_SMS", "Receipt", receiptId.ToString(),
                    result.Sent ? "Receipt link resend requested." : "Receipt link resend failed.",
                    null, new Dictionary<string, object> { { "success", result.Sent } }, result.Sent,
                    result.Sent ? null : "SMS delivery failed.");
                lblMessage.CssClass = result.Sent ? "success" : "error";
                lblMessage.Text = result.Message;
                LoadReceipts();
                return;
            }

            if (e.CommandName == "DeleteReceipt")
            {
                long id = Convert.ToInt64(e.CommandArgument);
                if (Security.CurrentRole() != "SuperAdmin" || !Security.CanAccessReceipt(id))
                {
                    AuditLogger.Write(Context, "ACCESS_DENIED", "Receipt", id.ToString(),
                        "Unauthorized attempt to delete a receipt.", null, null, false,
                        "SuperAdmin role and receipt type access required.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "You are not authorized to delete this receipt.";
                    return;
                }

                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        DataTable before = new DataTable();
                        using (var read = new SqlCommand(
                            @"SELECT ReceiptNumber,Status,TotalAmount,PaymentMode
                              FROM New_Receipts WHERE ReceiptId=@Id AND IsDeleted=0",
                            connection, transaction))
                        using (var adapter = new SqlDataAdapter(read))
                        {
                            read.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                            adapter.Fill(before);
                        }
                        if (before.Rows.Count != 1)
                        {
                            transaction.Rollback();
                            lblMessage.Text = "Receipt not found.";
                            return;
                        }

                        using (var update = new SqlCommand(
                            @"UPDATE New_Receipts SET IsDeleted=1,DeletedAt=SYSUTCDATETIME(),
                              UpdatedAt=SYSUTCDATETIME() WHERE ReceiptId=@Id AND IsDeleted=0",
                            connection, transaction))
                        {
                            update.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                            if (update.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The receipt could not be deleted.");
                        }

                        var oldValues = RowValues(before.Rows[0]);
                        AuditLogger.Write(connection, transaction, Context, "DELETE", "Receipt", id.ToString(),
                            "Receipt was removed from active records.", oldValues, null, true, null);
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        AuditLogger.Write(Context, "DELETE_FAILED", "Receipt", id.ToString(),
                            "Receipt removal failed.", null, null, false,
                            "Receipt deletion transaction did not complete.");
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "Could not delete receipt: " + ex.Message;
                        return;
                    }
                }
                LoadReceipts();
            }
        }

        static Dictionary<string, object> RowValues(DataRow row)
        {
            return new Dictionary<string, object>
            {
                { "receiptNumber", Convert.ToString(row["ReceiptNumber"]) },
                { "status", Convert.ToString(row["Status"]) },
                { "totalAmount", Convert.ToDecimal(row["TotalAmount"]) },
                { "paymentMode", Convert.ToString(row["PaymentMode"]) }
            };
        }
    }
}
