using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace MandaiSystem
{
    public partial class Receipts : System.Web.UI.Page
    {
        public bool CanResendSms { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            CanResendSms = ReceiptSmsService.CanResend(Security.CurrentUserId());
            if (!IsPostBack) LoadReceipts();
        }

        void LoadReceipts()
        {
            var sql = @"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,c.FullName AS CustomerName,
                         m.MarketName,u.FullName AS EmployeeName,r.TotalAmount,r.PaymentMode,r.Status
                        FROM Receipts r
                        INNER JOIN Customers c ON c.CustomerId=r.CustomerId
                        INNER JOIN Markets m ON m.MarketId=r.MarketId
                        INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                        WHERE r.IsDeleted=0 AND r.Status<> 'Pending' AND " +
                        Security.ReceiptTypeVisibilityPredicate();
            var parameters = new List<SqlParameter>();
            var role = Security.CurrentRole();
            var userId = Security.CurrentUserId();
            if (role == "Market Officer")
            {
                sql += @" AND r.MarketId IN (SELECT MarketId FROM EmployeeMarketAssignment
                          WHERE UserId=@UserId AND IsActive=1 AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
                parameters.Add(new SqlParameter("@UserId", userId));
            }
            else if (role == "Employee")
            {
                sql += " AND r.EmployeeUserId=@UserId";
                parameters.Add(new SqlParameter("@UserId", userId));
            }
            if (!string.IsNullOrEmpty(txtFrom.Text))
            {
                sql += " AND r.IssueDate>=@FromDate";
                parameters.Add(new SqlParameter("@FromDate", DateTime.Parse(txtFrom.Text)));
            }
            if (!string.IsNullOrEmpty(txtTo.Text))
            {
                sql += " AND r.IssueDate<@ToDate";
                parameters.Add(new SqlParameter("@ToDate", DateTime.Parse(txtTo.Text).AddDays(1)));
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
            sql += " ORDER BY r.IssueDate DESC";
            try
            {
                gvReceipts.DataSource = Database.Table(sql, parameters.ToArray());
                gvReceipts.DataBind();
            }
            catch (Exception ex) { lblMessage.Text = ex.Message; }
        }

        protected void btnSearch_Click(object sender, EventArgs e) { gvReceipts.PageIndex = 0; LoadReceipts(); }
        protected void gvReceipts_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gvReceipts.PageIndex = e.NewPageIndex;
            LoadReceipts();
        }
        protected void gvReceipts_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ResendReceiptSms")
            {
                if (!ReceiptSmsService.CanResend(Security.CurrentUserId()))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Your role is not permitted to resend receipt SMS.";
                    return;
                }

                long receiptId = Convert.ToInt64(e.CommandArgument);
                if (!Security.CanAccessReceipt(receiptId))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "You are not authorized to access this receipt type.";
                    return;
                }
                var result = ReceiptSmsService.SendPaidReceipt(receiptId, Request.Url, true);
                lblMessage.CssClass = result.Sent ? "success" : "error";
                lblMessage.Text = result.Message;
                LoadReceipts();
                return;
            }

            if (e.CommandName == "DeleteReceipt")
            {
                if (Security.CurrentRole() != "SuperAdmin") return;
                long id = Convert.ToInt64(e.CommandArgument);
                if (!Security.CanAccessReceipt(id))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "You are not authorized to access this receipt type.";
                    return;
                }
                Database.Execute(
                    @"UPDATE Receipts SET IsDeleted=1,DeletedAt=SYSUTCDATETIME(),UpdatedAt=SYSUTCDATETIME() WHERE ReceiptId=@Id",
                    new SqlParameter("@Id", id));
                Database.Execute(
                    @"INSERT INTO AuditLogs(UserId,Action,EntityType,EntityId,BeforeJson,AfterJson,IPAddress)
                      VALUES(@UserId,'SOFT_DELETE','Receipt',@EntityId,'','{""isDeleted"":true}',@Ip)",
                    new SqlParameter("@UserId", Security.CurrentUserId()),
                    new SqlParameter("@EntityId", id.ToString()),
                    new SqlParameter("@Ip", Request.UserHostAddress ?? ""));
                LoadReceipts();
            }
        }
    }
}
