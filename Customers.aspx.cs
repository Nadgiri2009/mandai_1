using System;
using System.Data;
using System.Data.SqlClient;

namespace MandaiSystem
{
    public partial class Customers : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { }
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text)) { lblMessage.Text = "Enter a search term."; return; }
            lblMessage.Text = "";
            var term = "%" + txtSearch.Text.Trim() + "%";
            var table = Database.Table(
                @"SELECT DISTINCT c.CustomerId,c.FullName,c.MobileNumber,c.Email
                  FROM Customers c
                  LEFT JOIN PropertyDetails p ON p.CustomerId=c.CustomerId
                  LEFT JOIN Markets m ON m.MarketId=p.MarketId
                  LEFT JOIN Receipts r ON r.CustomerId=c.CustomerId
                  WHERE c.FullName LIKE @Term OR c.MobileNumber LIKE @Term OR c.Email LIKE @Term
                     OR p.OtaGaleNo LIKE @Term OR m.MarketName LIKE @Term OR r.ReceiptNumber LIKE @Term
                  ORDER BY c.FullName",
                new SqlParameter("@Term", term));
            table.Columns.Add("Properties", typeof(string));
            table.Columns.Add("ReceiptHistory", typeof(string));
            foreach (DataRow row in table.Rows)
            {
                int id = Convert.ToInt32(row["CustomerId"]);
                var props = Database.Table(
                    @"SELECT p.OtaGaleNo,m.MarketName,p.ClosedAt FROM PropertyDetails p
                      INNER JOIN Markets m ON m.MarketId=p.MarketId WHERE p.CustomerId=@Id",
                    new SqlParameter("@Id", id));
                string propertyText = "";
                foreach (DataRow p in props.Rows)
                    propertyText += Convert.ToString(p["OtaGaleNo"]) + " - " + Convert.ToString(p["MarketName"]) + "<br/>";
                row["Properties"] = string.IsNullOrEmpty(propertyText) ? "None" : propertyText;
                var receipts = Database.Table(
                    "SELECT ReceiptNumber,IssueDate,TotalAmount,Status FROM Receipts WHERE CustomerId=@Id AND IsDeleted=0 ORDER BY IssueDate DESC",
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
