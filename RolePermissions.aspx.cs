using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class RolePermissionsPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanManagePermissions())
            {
                DenyAccess();
                return;
            }

            if (!IsPostBack)
            {
                LoadRoles();
                if (ddlRole.Items.Count > 0)
                    LoadPermissions();
            }
        }

        void DenyAccess()
        {
            AuditLogger.Write(Context, "ACCESS_DENIED", "RolePermissions", null,
                "Unauthorized attempt to manage role permissions.", null, null, false,
                "Permission.Manage is required.");
            Response.StatusCode = 403;
            Response.Redirect("~/Dashboard.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        void LoadRoles()
        {
            ddlRole.DataSource = Database.Table(
                @"SELECT RoleId,RoleName FROM dbo.Roles
                  WHERE IsActive=1 AND RoleName<>'SuperAdmin'
                  ORDER BY CASE WHEN RoleName='Admin' THEN 0 ELSE 1 END,RoleName");
            ddlRole.DataTextField = "RoleName";
            ddlRole.DataValueField = "RoleId";
            ddlRole.DataBind();
        }

        void LoadPermissions()
        {
            if (!Security.CanManagePermissions())
                return;

            int roleId;
            if (!int.TryParse(ddlRole.SelectedValue, out roleId))
                return;

            DataTable permissions = Database.Table(
                @"SELECT p.PermissionId,p.PermissionCode,p.PermissionName,
                         CASE WHEN rp.PermissionId IS NULL THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END AS IsAssigned
                  FROM dbo.Permissions p
                  LEFT JOIN dbo.RolePermissions rp
                    ON rp.PermissionId=p.PermissionId AND rp.RoleId=@RoleId
                  WHERE p.IsActive=1 AND p.PermissionCode<>'Permission.Manage'
                  ORDER BY p.PermissionName",
                new SqlParameter("@RoleId", roleId));

            cblPermissions.Items.Clear();
            foreach (DataRow row in permissions.Rows)
            {
                var item = new ListItem(
                    Convert.ToString(row["PermissionName"]) + " (" + Convert.ToString(row["PermissionCode"]) + ")",
                    Convert.ToString(row["PermissionId"]))
                {
                    Selected = Convert.ToBoolean(row["IsAssigned"])
                };
                cblPermissions.Items.Add(item);
            }
        }

        protected void ddlRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadPermissions();
            lblMessage.Text = "";
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Security.CanManagePermissions())
            {
                DenyAccess();
                return;
            }

            int roleId;
            if (!int.TryParse(ddlRole.SelectedValue, out roleId) ||
                Convert.ToInt32(Database.Scalar(
                    "SELECT COUNT(*) FROM dbo.Roles WHERE RoleId=@RoleId AND IsActive=1 AND RoleName<>'SuperAdmin'",
                    new SqlParameter("@RoleId", roleId))) != 1)
            {
                ShowError("Select an active, non-SuperAdmin role.");
                return;
            }

            var selected = new HashSet<int>();
            foreach (ListItem item in cblPermissions.Items)
            {
                int permissionId;
                if (item.Selected && int.TryParse(item.Value, out permissionId))
                    selected.Add(permissionId);
            }

            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    DataTable existing = ReadRolePermissions(connection, transaction, roleId);
                    var existingCodes = new List<string>();
                    foreach (DataRow row in existing.Rows)
                        existingCodes.Add(Convert.ToString(row["PermissionCode"]));
                    existingCodes.Sort(StringComparer.OrdinalIgnoreCase);

                    using (var delete = new SqlCommand(
                        @"DELETE rp
                          FROM dbo.RolePermissions rp
                          INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
                          WHERE rp.RoleId=@RoleId AND p.PermissionCode<>'Permission.Manage'",
                        connection, transaction))
                    {
                        delete.Parameters.Add("@RoleId", SqlDbType.Int).Value = roleId;
                        delete.ExecuteNonQuery();
                    }

                    DataTable allowed = ReadAssignablePermissions(connection, transaction);
                    var allowedIds = new HashSet<int>();
                    foreach (DataRow row in allowed.Rows)
                        allowedIds.Add(Convert.ToInt32(row["PermissionId"]));
                    foreach (int permissionId in selected)
                    {
                        if (!allowedIds.Contains(permissionId))
                            throw new InvalidOperationException("The selected permission list is not valid.");
                        using (var insert = new SqlCommand(
                            "INSERT INTO dbo.RolePermissions(RoleId,PermissionId) VALUES(@RoleId,@PermissionId)",
                            connection, transaction))
                        {
                            insert.Parameters.Add("@RoleId", SqlDbType.Int).Value = roleId;
                            insert.Parameters.Add("@PermissionId", SqlDbType.Int).Value = permissionId;
                            insert.ExecuteNonQuery();
                        }
                    }

                    var newCodeList = new List<string>();
                    foreach (DataRow row in allowed.Rows)
                        if (selected.Contains(Convert.ToInt32(row["PermissionId"])))
                            newCodeList.Add(Convert.ToString(row["PermissionCode"]));
                    newCodeList.Sort(StringComparer.OrdinalIgnoreCase);
                    string newCodes = string.Join(",", newCodeList);
                    var after = Database.Table(
                        "SELECT RoleName FROM dbo.Roles WHERE RoleId=@RoleId",
                        new SqlParameter("@RoleId", roleId));
                    string roleName = Convert.ToString(after.Rows[0]["RoleName"]);
                    AuditLogger.Write(connection, transaction, Context, "UPDATE", "RolePermissions",
                        roleId.ToString(), "Role permissions replaced.",
                        new Dictionary<string, object>
                        {
                            { "role", roleName },
                            { "permissions", string.Join(",", existingCodes) }
                        },
                        new Dictionary<string, object>
                        {
                            { "role", roleName },
                            { "permissions", newCodes }
                        }, true, null);
                    transaction.Commit();
                }

                lblMessage.CssClass = "success";
                lblMessage.Text = "Permissions saved. Users receive the updated access on their next request.";
                LoadPermissions();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "UPDATE_FAILED", "RolePermissions", roleId.ToString(),
                    "Role permission update failed.", null, null, false,
                    "Permission changes were rolled back.");
                ShowError("Could not save permissions: " + ex.Message);
            }
        }

        static DataTable ReadRolePermissions(SqlConnection connection, SqlTransaction transaction, int roleId)
        {
            using (var command = new SqlCommand(
                @"SELECT p.PermissionCode
                  FROM dbo.RolePermissions rp
                  INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
                  WHERE rp.RoleId=@RoleId
                  ORDER BY p.PermissionCode",
                connection, transaction))
            {
                command.Parameters.Add("@RoleId", SqlDbType.Int).Value = roleId;
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                return table;
            }
        }

        static DataTable ReadAssignablePermissions(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(
                @"SELECT PermissionId,PermissionCode
                  FROM dbo.Permissions
                  WHERE IsActive=1 AND PermissionCode<>'Permission.Manage'",
                connection, transaction))
            {
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                return table;
            }
        }

        void ShowError(string message)
        {
            lblMessage.CssClass = "error";
            lblMessage.Text = message;
        }
    }
}
