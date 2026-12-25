using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Security;

public static class Security
{
    public static string HashOtp(string otp)
    {
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(otp));
            return Convert.ToBase64String(bytes);
        }
    }

    public static void SignIn(int userId, string role, string fullName)
    {
        var context = HttpContext.Current;
        context.Session["UserId"] = userId;
        context.Session["Role"] = role;
        context.Session["FullName"] = fullName;
        var ticket = new FormsAuthenticationTicket(
            1,
            userId.ToString(),
            DateTime.Now,
            DateTime.Now.AddHours(8),
            false,
            role);
        bool localDevelopment = context.Request.IsLocal &&
            string.Equals(
                ConfigurationManager.AppSettings["Login:DevelopmentMode"],
                "true",
                StringComparison.OrdinalIgnoreCase);
        var cookie = new HttpCookie(FormsAuthentication.FormsCookieName,
            FormsAuthentication.Encrypt(ticket))
        {
            HttpOnly = true,
            Secure = context.Request.IsSecureConnection || !localDevelopment,
            Path = FormsAuthentication.FormsCookiePath
        };
        context.Response.Cookies.Set(cookie);
    }

    public static int CurrentUserId()
    {
        object value = HttpContext.Current.Session["UserId"];
        int id;
        return value != null && int.TryParse(value.ToString(), out id) ? id : 0;
    }

    public static string CurrentRole()
    {
        return Convert.ToString(HttpContext.Current.Session["Role"]) ?? "";
    }

    public static string CurrentName()
    {
        return Convert.ToString(HttpContext.Current.Session["FullName"]) ?? "";
    }

    public static bool IsPheriParvanaAuthorized()
    {
        int userId = CurrentUserId();
        if (userId == 0)
            return false;

        return Convert.ToInt32(Database.Scalar(
            @"SELECT COUNT(*)
              FROM Users
              WHERE UserId=@UserId AND IsActive=1
                AND MobileNumber=@Mobile AND LTRIM(RTRIM(FullName))=@FullName",
            new SqlParameter("@UserId", userId),
            new SqlParameter("@Mobile", "8668925670"),
            new SqlParameter("@FullName", "Khajappa Kattimani"))) == 1;
    }

    public static bool IsPheriParvanaType(string typeName)
    {
        string normalized = (typeName ?? "").Trim().ToLowerInvariant();
        return normalized == "receipt" || normalized == "pheri parvana" || normalized == "feri parvana";
    }

    public static bool CanAccessReceiptType(string typeName)
    {
        string normalized = (typeName ?? "").Trim().ToLowerInvariant();
        if (normalized == "ota" || normalized == "gale" || normalized == "hawker")
            return true;
        return IsPheriParvanaType(normalized) && IsPheriParvanaAuthorized();
    }

    public static bool CanCreateReceipt()
    {
        return (HasPermission("Receipt.Create") || HasPermission("PheriParvana.Create")) &&
            HasPermission("Payment.Create") && HasPermission("Payment.View") &&
            (HasPermission("Market.View") || HasPermission("Market.Manage"));
    }

    public static bool CanViewReceipts()
    {
        return (HasPermission("Receipt.View") || HasPermission("PheriParvana.View")) &&
            (HasPermission("Market.View") || HasPermission("Market.Manage"));
    }

    public static bool CanViewReports()
    {
        return HasPermission("Report.View") &&
            (HasPermission("Market.View") || HasPermission("Market.Manage"));
    }

    public static bool CanPrintReceipts()
    {
        return HasPermission("Receipt.Print") || HasPermission("PheriParvana.Print");
    }

    public static bool CanPrintReceiptType(string typeName)
    {
        return HasPermission(IsPheriParvanaType(typeName)
            ? "PheriParvana.Print" : "Receipt.Print");
    }

    public static bool CanCancelReceipts()
    {
        return HasPermission("Receipt.Cancel");
    }

    public static bool CanManageRates()
    {
        return HasPermission("Rate.Manage");
    }

    public static bool CanManageMasterData()
    {
        return HasPermission("MasterData.Manage");
    }

    public static bool CanManageUsers()
    {
        return HasPermission("User.Manage");
    }

    public static bool CanManagePermissions()
    {
        return HasPermission("Permission.Manage");
    }

    public static bool CanManageReceiptFields()
    {
        return HasPermission("FieldConfiguration.Manage");
    }

    public static bool CanViewAudit()
    {
        return HasPermission("Audit.View");
    }

    public static bool CanViewSensitivePropertyDetails()
    {
        return HasPermission("Property.Sensitive.View");
    }

    public static bool CanManageSensitivePropertyDetails()
    {
        return HasPermission("Property.Sensitive.Manage");
    }

    public static bool HasPermission(string permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode) || CurrentUserId() == 0)
            return false;

        var context = HttpContext.Current;
        var cache = context.Items["Security.PermissionCache"] as HashSet<string>;
        if (cache == null)
        {
            cache = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DataTable permissions = Database.Table(
                @"SELECT DISTINCT p.PermissionCode
                  FROM dbo.Users u
                  INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                  LEFT JOIN dbo.RolePermissions rp ON rp.RoleId=r.RoleId
                  INNER JOIN dbo.Permissions p
                    ON p.IsActive=1 AND (r.RoleName='SuperAdmin' OR p.PermissionId=rp.PermissionId)
                  WHERE u.UserId=@UserId AND u.IsActive=1 AND r.IsActive=1
                    AND r.RoleName=@SessionRole",
                new SqlParameter("@UserId", CurrentUserId()),
                new SqlParameter("@SessionRole", CurrentRole()));
            foreach (DataRow row in permissions.Rows)
                cache.Add(Convert.ToString(row["PermissionCode"]));
            context.Items["Security.PermissionCache"] = cache;
        }

        return cache.Contains(permissionCode.Trim());
    }

    public static bool IsMarketScopedRole()
    {
        return CurrentRole() != "SuperAdmin" && !HasPermission("Market.Manage");
    }

    public static string ReceiptMarketScopePredicate()
    {
        if (!IsMarketScopedRole())
            return "";

        string predicate =
            @" AND r.MarketId IN (
                   SELECT MarketId FROM EmployeeMarketAssignment
                   WHERE UserId=@UserId AND IsActive=1
                     AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                     AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
        if (CurrentRole() == "Employee")
            predicate += " AND r.EmployeeUserId=@UserId";
        return predicate;
    }

    public static bool CanAccessMarket(int marketId)
    {
        if (CurrentUserId() == 0 || marketId <= 0)
            return false;
        if (!HasPermission("Market.View") && !HasPermission("Market.Manage"))
            return false;
        if (HasPermission("Market.Manage"))
            return Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@MarketId AND IsActive=1",
                new SqlParameter("@MarketId", marketId))) == 1;

        return Convert.ToInt32(Database.Scalar(
            @"SELECT COUNT(*)
              FROM EmployeeMarketAssignment
              WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1
                AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))",
            new SqlParameter("@UserId", CurrentUserId()),
            new SqlParameter("@MarketId", marketId))) > 0;
    }

    public static bool CanAccessReceipt(long receiptId)
    {
        DataTable receipt = Database.Table(
            @"SELECT rt.TypeName,r.MarketId,r.EmployeeUserId
              FROM New_Receipts r
              INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
              WHERE r.ReceiptId=@ReceiptId AND r.IsDeleted=0",
            new SqlParameter("@ReceiptId", receiptId));
        if (receipt.Rows.Count != 1)
            return false;

        DataRow row = receipt.Rows[0];
        string typeName = Convert.ToString(row["TypeName"]);
        string viewPermission = IsPheriParvanaType(typeName)
            ? "PheriParvana.View" : "Receipt.View";
        if (!HasPermission(viewPermission) || !CanAccessReceiptType(typeName))
            return false;

        string role = CurrentRole();
        if (!CanAccessMarket(Convert.ToInt32(row["MarketId"])))
            return false;
        return role != "Employee" ||
            Convert.ToInt32(row["EmployeeUserId"]) == CurrentUserId();
    }

    public static string ReceiptTypeVisibilityPredicate()
    {
        var typeNames = new List<string>();
        if (HasPermission("Receipt.View"))
            typeNames.Add("'ota','gale','hawker'");
        if (HasPermission("PheriParvana.View"))
            typeNames.Add("'receipt','pheri parvana','feri parvana'");
        if (typeNames.Count == 0)
            return "1=0";
        return "r.ReceiptTypeId IN (SELECT ReceiptTypeId FROM ReceiptTypes " +
            "WHERE LOWER(LTRIM(RTRIM(TypeName))) IN (" +
            string.Join(",", typeNames) + "))";
    }

    public static void RequireLogin()
    {
        if (CurrentUserId() == 0)
            HttpContext.Current.Response.Redirect("~/Login.aspx");
    }
}

public static class GalePropertyValidation
{
    public static bool IsValidMobile(string value)
    {
        return string.IsNullOrWhiteSpace(value) ||
            Regex.IsMatch(value.Trim(), @"^[6-9][0-9]{9}$");
    }

    public static bool IsValidGstin(string value)
    {
        return string.IsNullOrWhiteSpace(value) ||
            Regex.IsMatch(value.Trim().ToUpperInvariant(),
                @"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$");
    }

    public static bool IsValidIfsc(string value)
    {
        return string.IsNullOrWhiteSpace(value) ||
            Regex.IsMatch(value.Trim().ToUpperInvariant(), @"^[A-Z]{4}0[A-Z0-9]{6}$");
    }

    public static bool IsValidBankAccountNumber(string value)
    {
        return string.IsNullOrWhiteSpace(value) ||
            Regex.IsMatch(value.Trim(), @"^[0-9]{6,18}$");
    }
}
