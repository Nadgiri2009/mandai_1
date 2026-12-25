using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class ReceiptFieldConfigurationPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanManageReceiptFields())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "ReceiptFieldConfiguration", null,
                    "Unauthorized attempt to manage receipt fields.", null, null, false,
                    "FieldConfiguration.Manage is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
                LoadFields();
        }

        void LoadFields()
        {
            gvFields.DataSource = Database.Table(
                @"SELECT FieldKey,FieldLabel,FieldType,IsVisible,IsRequired,DisplayOrder,
                         ConditionFieldKey,ConditionValue,IsSystemRequired
                  FROM dbo.ReceiptFieldConfiguration
                  ORDER BY DisplayOrder,FieldKey");
            gvFields.DataBind();
        }

        protected void gvFields_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            DataRowView row = e.Row.DataItem as DataRowView;
            if (row == null)
                return;

            string fieldKey = Convert.ToString(row["FieldKey"]);
            bool systemRequired = Convert.ToBoolean(row["IsSystemRequired"]);
            var typeList = e.Row.FindControl("ddlFieldType") as DropDownList;
            var conditionList = e.Row.FindControl("ddlCondition") as DropDownList;
            var visible = e.Row.FindControl("chkVisible") as CheckBox;
            var required = e.Row.FindControl("chkRequired") as CheckBox;
            if (typeList != null)
            {
                foreach (string fieldType in AllowedFieldTypes(fieldKey))
                    typeList.Items.Add(new ListItem(fieldType, fieldType));
                string currentType = Convert.ToString(row["FieldType"]);
                if (typeList.Items.FindByValue(currentType) != null)
                    typeList.SelectedValue = currentType;
            }
            if (conditionList != null)
            {
                conditionList.Items.Add(new ListItem("Always", ""));
                conditionList.Items.Add(new ListItem("GALE or OTA receipt", "ReceiptType:GALE|OTA"));
                conditionList.Items.Add(new ListItem("Hawker receipt", "ReceiptType:HAWKER"));
                conditionList.Items.Add(new ListItem("GALE, OTA, or Hawker receipt", "ReceiptType:GALE|OTA|HAWKER"));
                conditionList.Items.Add(new ListItem("Feri Parvana receipt", "ReceiptType:FERI"));
                string currentCondition = Convert.ToString(row["ConditionFieldKey"]);
                string currentValue = Convert.ToString(row["ConditionValue"]);
                string selected = string.IsNullOrEmpty(currentCondition)
                    ? ""
                    : currentCondition + ":" + currentValue;
                if (conditionList.Items.FindByValue(selected) != null)
                    conditionList.SelectedValue = selected;
                conditionList.Enabled = !systemRequired;
            }
            if (visible != null)
                visible.Enabled = !systemRequired;
            if (required != null)
                required.Enabled = !systemRequired;
        }

        static IEnumerable<string> AllowedFieldTypes(string fieldKey)
        {
            switch (fieldKey)
            {
                case "PTNNumber":
                case "SourceNumber":
                    return new[] { "Text" };
                case "Market":
                case "ReceiptType":
                case "Peth":
                case "Zone":
                case "PaymentMode":
                    return new[] { "Select" };
                case "CustomerName":
                    return new[] { "Text", "Multiline" };
                case "CustomerMobile":
                    return new[] { "Phone", "Text" };
                case "BusinessType":
                    return new[] { "Text", "Multiline", "ReadOnly" };
                case "PropertyAddress":
                    return new[] { "Multiline", "Text" };
                case "BaseAmount":
                    return new[] { "Money" };
                default:
                    return new string[0];
            }
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Security.CanManageReceiptFields())
            {
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    DataTable before = ReadAllFields(connection, transaction);
                    var changes = new List<FieldUpdate>();
                    foreach (GridViewRow row in gvFields.Rows)
                    {
                        string fieldKey = Convert.ToString(gvFields.DataKeys[row.RowIndex].Value);
                        var label = row.FindControl("txtLabel") as TextBox;
                        var type = row.FindControl("ddlFieldType") as DropDownList;
                        var visible = row.FindControl("chkVisible") as CheckBox;
                        var required = row.FindControl("chkRequired") as CheckBox;
                        var order = row.FindControl("txtOrder") as TextBox;
                        var condition = row.FindControl("ddlCondition") as DropDownList;
                        if (label == null || type == null || visible == null ||
                            required == null || order == null || condition == null)
                            throw new InvalidOperationException("The field configuration form is incomplete.");

                        int displayOrder;
                        if (string.IsNullOrWhiteSpace(label.Text) || label.Text.Trim().Length > 120 ||
                            !int.TryParse(order.Text, NumberStyles.None, CultureInfo.InvariantCulture, out displayOrder) ||
                            displayOrder < 1 || displayOrder > 999 ||
                            !Contains(AllowedFieldTypes(fieldKey), type.SelectedValue))
                            throw new InvalidOperationException("A label, field type, or display order is invalid.");

                        string conditionField = null;
                        string conditionValue = null;
                        if (!string.IsNullOrEmpty(condition.SelectedValue))
                        {
                            string[] parts = condition.SelectedValue.Split(new[] { ':' }, 2);
                            if (parts.Length != 2 || parts[0] != "ReceiptType" ||
                                (parts[1] != "GALE|OTA" && parts[1] != "HAWKER" &&
                                 parts[1] != "GALE|OTA|HAWKER" &&
                                 parts[1] != "FERI"))
                                throw new InvalidOperationException("A field visibility condition is invalid.");
                            conditionField = parts[0];
                            conditionValue = parts[1];
                        }

                        DataRow[] configured = before.Select("FieldKey='" +
                            fieldKey.Replace("'", "''") + "'");
                        if (configured.Length != 1)
                            throw new InvalidOperationException("The selected receipt field is no longer configured.");
                        bool isSystemRequired = Convert.ToBoolean(configured[0]["IsSystemRequired"]);
                        if (isSystemRequired)
                        {
                            visible.Checked = true;
                            required.Checked = true;
                            conditionField = Convert.ToString(configured[0]["ConditionFieldKey"]);
                            conditionValue = Convert.ToString(configured[0]["ConditionValue"]);
                            if (string.IsNullOrEmpty(conditionField))
                                conditionField = null;
                            if (string.IsNullOrEmpty(conditionValue))
                                conditionValue = null;
                        }
                        if (!visible.Checked && required.Checked)
                            throw new InvalidOperationException("A required field cannot be hidden.");

                        changes.Add(new FieldUpdate
                        {
                            Key = fieldKey,
                            Label = label.Text.Trim(),
                            Type = type.SelectedValue,
                            Visible = visible.Checked,
                            Required = required.Checked,
                            Order = displayOrder,
                            ConditionField = conditionField,
                            ConditionValue = conditionValue
                        });
                    }

                    foreach (FieldUpdate change in changes)
                    {
                        using (var update = new SqlCommand(
                            @"UPDATE dbo.ReceiptFieldConfiguration
                              SET FieldLabel=@Label,FieldType=@Type,IsVisible=@Visible,
                                  IsRequired=@Required,DisplayOrder=@DisplayOrder,
                                  ConditionFieldKey=@ConditionField,ConditionValue=@ConditionValue,
                                  ConfigVersion=ConfigVersion+1,UpdatedAt=SYSUTCDATETIME(),UpdatedBy=@UserId
                              WHERE FieldKey=@Key",
                            connection, transaction))
                        {
                            update.Parameters.Add("@Label", SqlDbType.NVarChar, 120).Value = change.Label;
                            update.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = change.Type;
                            update.Parameters.Add("@Visible", SqlDbType.Bit).Value = change.Visible;
                            update.Parameters.Add("@Required", SqlDbType.Bit).Value = change.Required;
                            update.Parameters.Add("@DisplayOrder", SqlDbType.Int).Value = change.Order;
                            update.Parameters.Add("@ConditionField", SqlDbType.VarChar, 50).Value =
                                (object)change.ConditionField ?? DBNull.Value;
                            update.Parameters.Add("@ConditionValue", SqlDbType.NVarChar, 120).Value =
                                (object)change.ConditionValue ?? DBNull.Value;
                            update.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                            update.Parameters.Add("@Key", SqlDbType.VarChar, 50).Value = change.Key;
                            if (update.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("A receipt field configuration row was not updated.");
                        }
                    }

                    DataTable after = ReadAllFields(connection, transaction);
                    AuditLogger.Write(connection, transaction, Context, "UPDATE",
                        "ReceiptFieldConfiguration", null, "Receipt field configuration changed.",
                        new Dictionary<string, object> { { "fields", DescribeFields(before) } },
                        new Dictionary<string, object> { { "fields", DescribeFields(after) } },
                        true, null);
                    transaction.Commit();
                }

                lblMessage.CssClass = "success";
                lblMessage.Text = "Receipt field settings saved. The shared receipt form uses them on each user's next request.";
                LoadFields();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "UPDATE_FAILED", "ReceiptFieldConfiguration", null,
                    "Receipt field configuration update failed.", null, null, false,
                    "Field configuration changes were rolled back.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not save field settings: " + ex.Message;
            }
        }

        static bool Contains(IEnumerable<string> values, string value)
        {
            foreach (string candidate in values)
                if (string.Equals(candidate, value, StringComparison.Ordinal))
                    return true;
            return false;
        }

        static DataTable ReadAllFields(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(
                @"SELECT FieldKey,FieldLabel,FieldType,IsVisible,IsRequired,DisplayOrder,
                         ConditionFieldKey,ConditionValue,IsSystemRequired
                  FROM dbo.ReceiptFieldConfiguration ORDER BY FieldKey",
                connection, transaction))
            {
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                return table;
            }
        }

        static string DescribeFields(DataTable fields)
        {
            var values = new List<string>();
            foreach (DataRow field in fields.Rows)
            {
                values.Add(Convert.ToString(field["FieldKey"]) + "=" +
                    Convert.ToString(field["FieldLabel"]) + "|" +
                    Convert.ToString(field["FieldType"]) + "|" +
                    Convert.ToString(field["IsVisible"]) + "|" +
                    Convert.ToString(field["IsRequired"]) + "|" +
                    Convert.ToString(field["DisplayOrder"]) + "|" +
                    Convert.ToString(field["ConditionFieldKey"]) + ":" +
                    Convert.ToString(field["ConditionValue"]));
            }
            return string.Join(";", values);
        }

        sealed class FieldUpdate
        {
            public string Key { get; set; }
            public string Label { get; set; }
            public string Type { get; set; }
            public bool Visible { get; set; }
            public bool Required { get; set; }
            public int Order { get; set; }
            public string ConditionField { get; set; }
            public string ConditionValue { get; set; }
        }
    }
}
