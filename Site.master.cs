using System;
using System.Web;
using System.Web.Security;
using System.Web.UI;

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
            AdminNav.Visible = role != "Auditor";
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            Session.Clear();
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx");
        }
    }
}
