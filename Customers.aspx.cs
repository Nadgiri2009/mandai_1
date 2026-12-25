using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace MandaiSystem
{
    public partial class Customers : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanManageMasterData())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Customers", null,
                    "Unauthorized attempt to search customer master data.", null, null, false,
                    "MasterData.Manage is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanManageMasterData())
                return;
            if (string.IsNullOrWhiteSpace(txtSearch.Text)) { lblMessage.Text = "Enter a search term."; return; }
            lblMessage.Text = "";
            var term = "%" + txtSearch.Text.Trim() + "%";
            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            string marketScope = Security.ReceiptMarketScopePredicate();
            var table = Database.Table(
                @"SELECT DISTINCT c.CustomerId,c.FullName,c.MobileNumber,c.Email
                  FROM Customers c
                  LEFT JOIN PropertyDetails p ON p.CustomerId=c.CustomerId
                    AND EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.PropertyId=p.PropertyId AND " + receiptTypeFilter + marketScope + @")
                  LEFT JOIN Markets m ON m.MarketId=p.MarketId
                  WHERE (c.FullName LIKE @Term OR c.MobileNumber LIKE @Term OR c.Email LIKE @Term
                     OR p.OtaGaleNo LIKE @Term OR m.MarketName LIKE @Term
                     OR EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.CustomerId=c.CustomerId AND r.ReceiptNumber LIKE @Term
                                  AND " + receiptTypeFilter + marketScope + @"))
                    AND EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.CustomerId=c.CustomerId AND " + receiptTypeFilter + marketScope + @")
                  ORDER BY c.FullName",
                CustomerSearchParameters(new SqlParameter("@Term", term)));
            table.Columns.Add("Properties", typeof(string));
            table.Columns.Add("ReceiptHistory", typeof(string));
            foreach (DataRow row in table.Rows)
            {
                int id = Convert.ToInt32(row["CustomerId"]);
                var props = Database.Table(
                    @"SELECT DISTINCT p.OtaGaleNo,m.MarketName,p.ClosedAt FROM PropertyDetails p
                      INNER JOIN Markets m ON m.MarketId=p.MarketId
                      INNER JOIN New_Receipts r ON r.PropertyId=p.PropertyId
                      WHERE p.CustomerId=@Id AND " + receiptTypeFilter + marketScope,
                    CustomerSearchParameters(new SqlParameter("@Id", id)));
                string propertyText = "";
                foreach (DataRow p in props.Rows)
                    propertyText += Convert.ToString(p["OtaGaleNo"]) + " - " + Convert.ToString(p["MarketName"]) + "<br/>";
                row["Properties"] = string.IsNullOrEmpty(propertyText) ? "None" : propertyText;
                var receipts = Database.Table(
                    "SELECT r.ReceiptNumber,r.IssueDate,r.TotalAmount,r.Status FROM New_Receipts r WHERE r.CustomerId=@Id AND r.IsDeleted=0 AND " + receiptTypeFilter + marketScope + " ORDER BY r.IssueDate DESC",
                    CustomerSearchParameters(new SqlParameter("@Id", id)));
                string receiptText = "";
                foreach (DataRow r in receipts.Rows)
                    receiptText += Convert.ToString(r["ReceiptNumber"]) + " - &#8377;" + Convert.ToDecimal(r["TotalAmount"]).ToString("N2") + " (" + Convert.ToString(r["Status"]) + ")<br/>";
                row["ReceiptHistory"] = string.IsNullOrEmpty(receiptText) ? "None" : receiptText;
            }
            gvCustomers.DataSource = table;
            gvCustomers.DataBind();
        }

        static SqlParameter[] CustomerSearchParameters(params SqlParameter[] parameters)
        {
            var values = new List<SqlParameter>(parameters);
            if (Security.IsMarketScopedRole())
                values.Add(new SqlParameter("@UserId", Security.CurrentUserId()));
            return values.ToArray();
        }
    }
}
