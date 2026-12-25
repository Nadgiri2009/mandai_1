using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class AuditLogs : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!IsAdministrator())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "AuditLogs", null,
                    "Unauthorized attempt to open audit logs.", null, null, false,
                    "Administrator role required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                LoadFilterOptions();
                LoadLogs();
            }
        }

        static bool IsAdministrator()
        {
            return Security.CanViewAudit();
        }

        void LoadFilterOptions()
        {
            ddlEmployee.Items.Clear();
            ddlEmployee.Items.Add(new ListItem("All employees", ""));
            foreach (DataRow row in Database.Table(
                @"SELECT u.UserId,COALESCE(MAX(a.UserNameSnapshot),u.FullName) AS DisplayName
                  FROM Users u
                  LEFT JOIN AuditLogs a ON a.UserId=u.UserId
                  WHERE COALESCE(a.UserNameSnapshot,u.FullName) IS NOT NULL
                  GROUP BY u.UserId,u.FullName
                  ORDER BY DisplayName").Rows)
            {
                string userId = Convert.ToString(row["UserId"]);
                if (!string.IsNullOrEmpty(userId))
                    ddlEmployee.Items.Add(new ListItem(Convert.ToString(row["DisplayName"]), userId));
            }

            LoadDistinctFilter(ddlModule, "ModuleName", "All modules");
            LoadDistinctFilter(ddlAction, "Action", "All actions");
        }

        static void LoadDistinctFilter(DropDownList list, string columnName, string allText)
        {
            list.Items.Clear();
            list.Items.Add(new ListItem(allText, ""));
            string sql = "SELECT DISTINCT " + columnName + " FROM dbo.AuditLogs " +
                "WHERE NULLIF(LTRIM(RTRIM(" + columnName + ")),N'') IS NOT NULL ORDER BY " + columnName;
            foreach (DataRow row in Database.Table(sql).Rows)
                list.Items.Add(new ListItem(Convert.ToString(row[0]), Convert.ToString(row[0])));
        }

        void LoadLogs()
        {
            if (!Security.CanViewAudit())
                return;
            string where = " WHERE 1=1";
            var parameters = new System.Collections.Generic.List<SqlParameter>();

            if (!string.IsNullOrEmpty(ddlEmployee.SelectedValue))
            {
                int userId;
                if (!int.TryParse(ddlEmployee.SelectedValue, out userId))
                    throw new InvalidOperationException("Invalid employee filter.");
                where += " AND a.UserId=@UserId";
                parameters.Add(new SqlParameter("@UserId", userId));
            }
            if (!string.IsNullOrEmpty(ddlModule.SelectedValue))
            {
                where += " AND a.ModuleName=@Module";
                parameters.Add(new SqlParameter("@Module", ddlModule.SelectedValue));
            }
            if (!string.IsNullOrEmpty(ddlAction.SelectedValue))
            {
                where += " AND a.Action=@Action";
                parameters.Add(new SqlParameter("@Action", ddlAction.SelectedValue));
            }
            if (!string.IsNullOrEmpty(txtFrom.Text))
            {
                DateTime from;
                if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out from))
                    throw new InvalidOperationException("Select a valid start date.");
                where += " AND a.Timestamp>=@From";
                parameters.Add(new SqlParameter("@From", from));
            }
            if (!string.IsNullOrEmpty(txtTo.Text))
            {
                DateTime to;
                if (!DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out to))
                    throw new InvalidOperationException("Select a valid end date.");
                where += " AND a.Timestamp<@To";
                parameters.Add(new SqlParameter("@To", to.AddDays(1)));
            }
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
            {
                where += " AND a.Success=@Success";
                parameters.Add(new SqlParameter("@Success", ddlStatus.SelectedValue == "1"));
            }

            gvLogs.DataSource = Database.Table(
                @"SELECT a.AuditLogId,
                         ROW_NUMBER() OVER(ORDER BY a.Timestamp DESC,a.AuditLogId DESC) AS SerialNumber,
                         COALESCE(a.UserNameSnapshot,u.FullName,N'Unknown') AS UserName,
                         a.ModuleName,a.Action,
                         CONCAT(a.EntityType,N' #',a.EntityId) AS AffectedRecord,
                         COALESCE(a.Description,N'') AS Description,
                         a.Timestamp,CASE WHEN a.Success=1 THEN N'Success' ELSE N'Failure' END AS ActionStatus,
                         a.EmployeeId,a.UserRoleSnapshot,a.PageName,a.BeforeJson,a.AfterJson,
                         a.FailureReason,a.IPAddress,a.DeviceInfo
                  FROM dbo.AuditLogs a
                  LEFT JOIN dbo.Users u ON u.UserId=a.UserId" + where +
                " ORDER BY a.Timestamp DESC,a.AuditLogId DESC",
                parameters.ToArray());
            gvLogs.DataBind();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            if (!Security.CanViewAudit())
                return;
            gvLogs.PageIndex = 0;
            pnlDetails.Visible = false;
            try { LoadLogs(); }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not apply audit filters: " + ex.Message;
            }
        }

        protected void gvLogs_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            if (!Security.CanViewAudit())
                return;
            gvLogs.PageIndex = e.NewPageIndex;
            LoadLogs();
        }

        protected void gvLogs_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ViewAuditDetails") return;
            if (!Security.CanViewAudit())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "AuditLog", Convert.ToString(e.CommandArgument),
                    "Unauthorized attempt to view audit details.", null, null, false,
                    "Administrator role required.");
                Response.StatusCode = 403;
                return;
            }

            long auditLogId;
            if (!long.TryParse(Convert.ToString(e.CommandArgument), out auditLogId)) return;
            DataTable rows = Database.Table(
                @"SELECT a.AuditLogId,COALESCE(a.UserNameSnapshot,u.FullName,N'Unknown') AS UserName,
                         a.UserRoleSnapshot,a.ModuleName,a.PageName,a.Action,a.EntityType,a.EntityId,
                         a.Description,a.Timestamp,a.IPAddress,a.DeviceInfo,a.Success,a.FailureReason,
                         a.BeforeJson,a.AfterJson
                  FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.UserId=a.UserId
                  WHERE a.AuditLogId=@Id",
                new SqlParameter("@Id", auditLogId));
            if (rows.Rows.Count == 0) return;

            DataRow row = rows.Rows[0];
            ltDetailUser.Text = Encode(row["UserName"]);
            ltDetailEmployeeId.Text = Encode(row["EmployeeId"]);
            ltDetailRole.Text = Encode(row["UserRoleSnapshot"]);
            ltDetailPage.Text = Encode(Convert.ToString(row["ModuleName"]) + " / " + Convert.ToString(row["PageName"]));
            ltDetailAction.Text = Encode(row["Action"]);
            ltDetailRecord.Text = Encode(Convert.ToString(row["EntityType"]) + " #" + Convert.ToString(row["EntityId"]));
            ltDetailDescription.Text = Encode(row["Description"]);
            ltDetailTimestamp.Text = Convert.ToDateTime(row["Timestamp"]).ToString("dd-MM-yyyy HH:mm:ss");
            ltDetailIp.Text = Encode(row["IPAddress"]);
            ltDetailDevice.Text = Encode(row["DeviceInfo"]);
            string status = Convert.ToBoolean(row["Success"]) ? "Success" : "Failure";
            string failure = row["FailureReason"] == DBNull.Value ? "" : " — " + Convert.ToString(row["FailureReason"]);
            ltDetailStatus.Text = Encode(status + failure);
            ltBeforeValues.Text = Encode(row["BeforeJson"]);
            ltAfterValues.Text = Encode(row["AfterJson"]);
            pnlDetails.Visible = true;

            AuditLogger.Write(Context, "VIEW", "AuditLog", auditLogId.ToString(CultureInfo.InvariantCulture),
                "Viewed audit log details.", null, null, true, null);
        }

        static string Encode(object value)
        {
            return value == null || value == DBNull.Value
                ? ""
                : HttpUtility.HtmlEncode(Convert.ToString(value));
        }
    }
}
