using System;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class Site : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            ltUserName.Text = Security.CurrentName();
            ltRole.Text = Security.CurrentRole();
            var role = Security.CurrentRole();
            MasterNav.Visible = role == "SuperAdmin" || role == "Admin";
            AuditNav.Visible = role == "SuperAdmin" || role == "Admin";
            var receiptNav = FindControl("ReceiptNav") as HyperLink;
            if (receiptNav != null)
                receiptNav.Visible = Security.CanCreateReceipt();
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "LOGOUT", "User", Security.CurrentUserId().ToString(),
                "User signed out.", null, null, true, null);
            Session.Clear();
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx");
        }
    }
}
