using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;

public static class AuditLogger
{
    private static readonly Regex SensitiveJsonValue = new Regex(
        "(\"(?:password|password_?hash|otp|otp_?hash|secret|client_?secret|token|access_?token|refresh_?token|key_?secret|private_?key|api_?key|credential|authorization|auth_?token|signature|razorpay_?(?:signature|key_?secret)|cookie|session_?id)\"\\s*:\\s*)(\"(?:\\\\.|[^\"])*\"|[^,}]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool Write(
        HttpContext context,
        string action,
        string entityType,
        string entityId,
        string description,
        object beforeValues,
        object afterValues,
        bool success,
        string failureReason)
    {
        using (var connection = Database.OpenConnection())
            return Write(connection, null, context, action, entityType, entityId, description,
                beforeValues, afterValues, success, failureReason);
    }

    public static bool Write(
        SqlConnection connection,
        SqlTransaction transaction,
        HttpContext context,
        string action,
        string entityType,
        string entityId,
        string description,
        object beforeValues,
        object afterValues,
        bool success,
        string failureReason)
    {
        if (string.Equals(action, "UPDATE", StringComparison.OrdinalIgnoreCase) &&
            !HasChanges(beforeValues, afterValues))
            return false;

        int userId;
        int.TryParse(Convert.ToString(context == null || context.Session == null
            ? null
            : context.Session["UserId"]), out userId);

        int? employeeId = null;
        string userName = null;
        string roleName = null;
        if (userId > 0)
        {
            using (var identity = new SqlCommand(
                @"SELECT u.EmployeeSerialNo,u.FullName,r.RoleName
                  FROM dbo.Users u LEFT JOIN dbo.Roles r ON r.RoleId=u.RoleId
                  WHERE u.UserId=@UserId",
                connection, transaction))
            {
                identity.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                using (var reader = identity.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (reader.Read())
                    {
                        if (reader["EmployeeSerialNo"] != DBNull.Value)
                            employeeId = Convert.ToInt32(reader["EmployeeSerialNo"]);
                        userName = Convert.ToString(reader["FullName"]);
                        roleName = Convert.ToString(reader["RoleName"]);
                    }
                }
            }
        }

        var request = context == null ? null : context.Request;
        string pageName = request == null
            ? ""
            : Path.GetFileName(request.AppRelativeCurrentExecutionFilePath ?? "");
        string moduleName = GetModuleName(pageName);
        object requestUserId = userId > 0 ? (object)userId : DBNull.Value;
        object requestEmployeeId = employeeId.HasValue ? (object)employeeId.Value : DBNull.Value;
        object valuesBefore = beforeValues;
        object valuesAfter = afterValues;
        if (string.Equals(action, "UPDATE", StringComparison.OrdinalIgnoreCase))
        {
            GetChangedValues(beforeValues, afterValues, out valuesBefore, out valuesAfter);
        }
        string beforeJson = SerializeValues(valuesBefore);
        string afterJson = SerializeValues(valuesAfter);

        using (var command = new SqlCommand(
            @"INSERT INTO dbo.AuditLogs
              (UserId,EmployeeId,UserNameSnapshot,UserRoleSnapshot,ModuleName,PageName,
               Action,EntityType,EntityId,BeforeJson,AfterJson,Description,Success,
               FailureReason,IPAddress,DeviceInfo)
              VALUES
              (@UserId,@EmployeeId,@UserName,@RoleName,@Module,@Page,@Action,@EntityType,
               @EntityId,@BeforeJson,@AfterJson,@Description,@Success,@FailureReason,@Ip,@Device)",
            connection, transaction))
        {
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = requestUserId;
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = requestEmployeeId;
            command.Parameters.Add("@UserName", SqlDbType.NVarChar, 150).Value = DbValue(userName, 150);
            command.Parameters.Add("@RoleName", SqlDbType.NVarChar, 100).Value = DbValue(roleName, 100);
            command.Parameters.Add("@Module", SqlDbType.NVarChar, 100).Value = moduleName;
            command.Parameters.Add("@Page", SqlDbType.NVarChar, 150).Value = DbValue(pageName, 150);
            command.Parameters.Add("@Action", SqlDbType.VarChar, 50).Value = DbValue(action, 50);
            command.Parameters.Add("@EntityType", SqlDbType.VarChar, 50).Value = DbValue(entityType, 50);
            command.Parameters.Add("@EntityId", SqlDbType.VarChar, 50).Value = DbValue(entityId, 50);
            command.Parameters.Add("@BeforeJson", SqlDbType.NVarChar, -1).Value = DbValue(beforeJson);
            command.Parameters.Add("@AfterJson", SqlDbType.NVarChar, -1).Value = DbValue(afterJson);
            command.Parameters.Add("@Description", SqlDbType.NVarChar, 1000).Value = DbValue(description, 1000);
            command.Parameters.Add("@Success", SqlDbType.Bit).Value = success;
            command.Parameters.Add("@FailureReason", SqlDbType.NVarChar, 1000).Value = DbValue(failureReason, 1000);
            command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                request == null ? (object)DBNull.Value : DbValue(request.UserHostAddress, 45);
            command.Parameters.Add("@Device", SqlDbType.NVarChar, 500).Value =
                request == null ? (object)DBNull.Value : DbValue(request.UserAgent, 500);
            command.ExecuteNonQuery();
        }
        return true;
    }

    private static object DbValue(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return DBNull.Value;
        return value.Length > maxLength ? value.Substring(0, maxLength) : value;
    }

    private static object DbValue(string value)
    {
        return string.IsNullOrEmpty(value) ? (object)DBNull.Value : value;
    }

    private static string GetModuleName(string pageName)
    {
        string name = (pageName ?? "").ToLowerInvariant();
        if (name.Contains("receipt")) return "Receipts";
        if (name.Contains("master")) return "Masters";
        if (name.Contains("audit")) return "Audit Logs";
        if (name.Contains("login") || name.Contains("logout")) return "Authentication";
        return string.IsNullOrEmpty(pageName) ? "Application" : Path.GetFileNameWithoutExtension(pageName);
    }

    private static string SerializeValues(object values)
    {
        if (values == null) return null;
        var json = new JavaScriptSerializer().Serialize(values);
        return SensitiveJsonValue.Replace(json, "$1\"[REDACTED]\"");
    }

    private static bool HasChanges(object beforeValues, object afterValues)
    {
        object changedBefore;
        object changedAfter;
        GetChangedValues(beforeValues, afterValues, out changedBefore, out changedAfter);
        return changedBefore != null || changedAfter != null;
    }

    private static void GetChangedValues(
        object beforeValues, object afterValues, out object changedBefore, out object changedAfter)
    {
        var before = beforeValues as IDictionary<string, object>;
        var after = afterValues as IDictionary<string, object>;
        if (before == null || after == null)
        {
            changedBefore = beforeValues;
            changedAfter = afterValues;
            return;
        }

        var serializer = new JavaScriptSerializer();
        var oldFields = new Dictionary<string, object>();
        var newFields = new Dictionary<string, object>();
        var keys = new HashSet<string>(before.Keys, StringComparer.Ordinal);
        keys.UnionWith(after.Keys);
        foreach (string key in keys)
        {
            object oldValue;
            object newValue;
            before.TryGetValue(key, out oldValue);
            after.TryGetValue(key, out newValue);
            if (!string.Equals(serializer.Serialize(oldValue), serializer.Serialize(newValue), StringComparison.Ordinal))
            {
                oldFields[key] = oldValue;
                newFields[key] = newValue;
            }
        }
        changedBefore = oldFields.Count == 0 ? null : oldFields;
        changedAfter = newFields.Count == 0 ? null : newFields;
    }
}
