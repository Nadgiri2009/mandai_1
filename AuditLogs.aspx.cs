using System;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class AuditLogs : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { if (!IsPostBack) LoadLogs(); }
        void LoadLogs()
        {
            gvLogs.DataSource = Database.Table(
                @"SELECT a.Timestamp,u.FullName,a.Action,a.EntityType,a.EntityId,a.IPAddress
                  FROM AuditLogs a INNER JOIN Users u ON u.UserId=a.UserId
                  ORDER BY a.Timestamp DESC");
            gvLogs.DataBind();
        }
        protected void gvLogs_PageIndexChanging(object sender, GridViewPageEventArgs e)
        { gvLogs.PageIndex=e.NewPageIndex; LoadLogs(); }
    }
}
