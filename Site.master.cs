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
            MasterNav.Visible = Security.CanManageUsers() || Security.CanManageRates() ||
                Security.CanManageMasterData() || Security.CanManageReceiptFields() ||
                Security.CanManagePermissions() || Security.HasPermission("Market.Manage");
            AuditNav.Visible = Security.CanViewAudit();
            var rolePermissionsNav = FindControl("RolePermissionsNav") as HyperLink;
            if (rolePermissionsNav != null)
                rolePermissionsNav.Visible = Security.CanManagePermissions();
            var receiptFieldConfigurationNav = FindControl("ReceiptFieldConfigurationNav") as HyperLink;
            if (receiptFieldConfigurationNav != null)
                receiptFieldConfigurationNav.Visible = Security.CanManageReceiptFields();
            var receiptNav = FindControl("ReceiptNav") as HyperLink;
            if (receiptNav != null)
                receiptNav.Visible = Security.CanCreateReceipt();
            var receiptsNav = FindControl("ReceiptsNav") as HyperLink;
            if (receiptsNav != null)
                receiptsNav.Visible = Security.CanViewReceipts();
            var customersNav = FindControl("CustomersNav") as HyperLink;
            if (customersNav != null)
                customersNav.Visible = Security.CanManageMasterData();
            var reportsNav = FindControl("ReportsNav") as HyperLink;
            if (reportsNav != null)
                reportsNav.Visible = Security.CanViewReports();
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
