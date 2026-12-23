using System;
using System.Data;
using System.Data.SqlClient;

namespace MandaiSystem
{
    public partial class Customers : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { Security.RequireLogin(); }
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (string.IsNullOrWhiteSpace(txtSearch.Text)) { lblMessage.Text = "Enter a search term."; return; }
            lblMessage.Text = "";
            var term = "%" + txtSearch.Text.Trim() + "%";
            string receiptTypeFilter = Security.ReceiptTypeVisibilityPredicate();
            var table = Database.Table(
                @"SELECT DISTINCT c.CustomerId,c.FullName,c.MobileNumber,c.Email
                  FROM Customers c
                  LEFT JOIN PropertyDetails p ON p.CustomerId=c.CustomerId
                    AND EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.PropertyId=p.PropertyId AND " + receiptTypeFilter + @")
                  LEFT JOIN Markets m ON m.MarketId=p.MarketId
                  WHERE (c.FullName LIKE @Term OR c.MobileNumber LIKE @Term OR c.Email LIKE @Term
                     OR p.OtaGaleNo LIKE @Term OR m.MarketName LIKE @Term
                     OR EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.CustomerId=c.CustomerId AND r.ReceiptNumber LIKE @Term
                                  AND " + receiptTypeFilter + @"))
                    AND EXISTS (SELECT 1 FROM New_Receipts r
                                WHERE r.CustomerId=c.CustomerId AND " + receiptTypeFilter + @")
                  ORDER BY c.FullName",
                new SqlParameter("@Term", term));
            table.Columns.Add("Properties", typeof(string));
            table.Columns.Add("ReceiptHistory", typeof(string));
            foreach (DataRow row in table.Rows)
            {
                int id = Convert.ToInt32(row["CustomerId"]);
                var props = Database.Table(
                    @"SELECT DISTINCT p.OtaGaleNo,m.MarketName,p.ClosedAt FROM PropertyDetails p
                      INNER JOIN Markets m ON m.MarketId=p.MarketId
                      INNER JOIN New_Receipts r ON r.PropertyId=p.PropertyId
                      WHERE p.CustomerId=@Id AND " + receiptTypeFilter,
                    new SqlParameter("@Id", id));
                string propertyText = "";
                foreach (DataRow p in props.Rows)
                    propertyText += Convert.ToString(p["OtaGaleNo"]) + " - " + Convert.ToString(p["MarketName"]) + "<br/>";
                row["Properties"] = string.IsNullOrEmpty(propertyText) ? "None" : propertyText;
                var receipts = Database.Table(
                    "SELECT r.ReceiptNumber,r.IssueDate,r.TotalAmount,r.Status FROM New_Receipts r WHERE r.CustomerId=@Id AND r.IsDeleted=0 AND " + receiptTypeFilter + " ORDER BY r.IssueDate DESC",
                    new SqlParameter("@Id", id));
                string receiptText = "";
                foreach (DataRow r in receipts.Rows)
                    receiptText += Convert.ToString(r["ReceiptNumber"]) + " - &#8377;" + Convert.ToDecimal(r["TotalAmount"]).ToString("N2") + " (" + Convert.ToString(r["Status"]) + ")<br/>";
                row["ReceiptHistory"] = string.IsNullOrEmpty(receiptText) ? "None" : receiptText;
            }
            gvCustomers.DataSource = table;
            gvCustomers.DataBind();
        }
    }
}
