using System;
using System.Data;
using System.Web;

namespace MandaiSystem
{
    public partial class ReceiptVerification : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            DataTable receipt = ReceiptVerificationService.FindReceipt(
                Request.QueryString["token"]);
            if (receipt.Rows.Count == 0)
            {
                pnlReceipt.Visible = false;
                ltError.Text = "This receipt could not be verified. The link may be invalid, revoked, or the receipt may be unavailable.";
                Response.StatusCode = 404;
                return;
            }

            DataRow row = receipt.Rows[0];
            pnlError.Visible = false;
            pnlReceipt.Visible = true;
            ltReceiptNumber.Text = Encode(row["ReceiptNumber"]);
            ltDate.Text = Convert.ToDateTime(row["IssueDate"]).ToString("dd-MM-yyyy");
            ltType.Text = Encode(row["TypeName"]);
            ltCustomerIdentification.Text = OptionalValue(row["CustomerIdentification"]);
            ltPtnNumber.Text = OptionalValue(row["PTNNumber"]);
            ltTotalPayable.Text = Money(row["TotalPayableAmount"]);
            ltAmountPaid.Text = Money(row["AmountPaid"]);
            ltOutstanding.Text = Money(row["OutstandingAmount"]);
            ltStatus.Text = Encode(row["VerificationStatus"]);
        }

        static string OptionalValue(object value)
        {
            return value == null || value == DBNull.Value ||
                string.IsNullOrWhiteSpace(Convert.ToString(value))
                ? "Not available"
                : Encode(value);
        }

        static string Money(object value)
        {
            return "₹" + Convert.ToDecimal(value).ToString("N2");
        }

        static string Encode(object value)
        {
            return HttpUtility.HtmlEncode(
                value == null || value == DBNull.Value ? "" : Convert.ToString(value));
        }
    }
}
