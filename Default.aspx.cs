using System;

namespace MandaiSystem
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Redirect(Security.CurrentUserId() == 0 ? "~/Login.aspx" : "~/Dashboard.aspx");
        }
    }
}
