using System;
using System.Data;
using System.Data.SqlClient;

namespace MandaiSystem
{
    public partial class Reports : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanViewReports())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Reports", null,
                    "Unauthorized attempt to view reports.", null, null, false,
                    "Report.View is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!IsPostBack)
            {
                txtTo.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtFrom.Text = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
            }
        }
        protected void btnRun_Click(object sender, EventArgs e)
        {
            if (!Security.CanViewReports())
                return;
            DateTime from, to;
            if (!DateTime.TryParse(txtFrom.Text, out from) || !DateTime.TryParse(txtTo.Text, out to))
            { lblMessage.Text = "Select valid dates."; return; }
            to = to.AddDays(1);
            var parameters = new System.Collections.Generic.List<SqlParameter>();
            parameters.Add(new SqlParameter("@From", from));
            parameters.Add(new SqlParameter("@To", to));
            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            string scope = Security.ReceiptMarketScopePredicate();
            if (Security.IsMarketScopedRole())
                parameters.Add(new SqlParameter("@UserId", Security.CurrentUserId()));
            string sql;
            if (ddlGroup.SelectedValue == "employee")
                sql = @"SELECT u.FullName AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM New_Receipts r INNER JOIN Users u ON u.UserId=r.EmployeeUserId
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " + receiptTypeFilter + scope +
                        " GROUP BY u.FullName ORDER BY TotalAmount DESC";
            else if (ddlGroup.SelectedValue == "market")
                sql = @"SELECT m.MarketName AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM New_Receipts r INNER JOIN Markets m ON m.MarketId=r.MarketId
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " + receiptTypeFilter + scope +
                        " GROUP BY m.MarketName ORDER BY TotalAmount DESC";
            else
                sql = @"SELECT CONVERT(varchar(10),r.IssueDate,23) AS SummaryKey,SUM(r.TotalAmount) AS TotalAmount,COUNT(*) AS ReceiptCount
                        FROM New_Receipts r
                        WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " + receiptTypeFilter + scope +
                        " GROUP BY CONVERT(varchar(10),r.IssueDate,23) ORDER BY SummaryKey";
            gvCollection.DataSource = Database.Table(sql, parameters.ToArray());
            gvCollection.DataBind();
            gvGst.DataSource = Database.Table(
                @"SELECT COALESCE(SUM(r.BaseAmount),0) AS BaseAmount,COALESCE(SUM(r.CGSTAmount),0) AS CGSTAmount,
                         COALESCE(SUM(r.SGSTAmount),0) AS SGSTAmount,COALESCE(SUM(r.ParvanaFeeAmount),0) AS ParvanaAmount
                  FROM New_Receipts r
                  WHERE r.Status='Paid' AND r.IssueDate>=@From AND r.IssueDate<@To AND " + receiptTypeFilter + scope,
                parameters.ToArray());
            gvGst.DataBind();
        }
    }
}
