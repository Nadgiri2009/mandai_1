using System;
using System.Security.Cryptography;
using System.Text;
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
        HttpContext.Current.Session["UserId"] = userId;
        HttpContext.Current.Session["Role"] = role;
        HttpContext.Current.Session["FullName"] = fullName;
        var ticket = new FormsAuthenticationTicket(
            1,
            userId.ToString(),
            DateTime.Now,
            DateTime.Now.AddHours(8),
            false,
            role);
        var cookie = new HttpCookie(FormsAuthentication.FormsCookieName,
            FormsAuthentication.Encrypt(ticket));
        HttpContext.Current.Response.Cookies.Add(cookie);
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

    public static void RequireLogin()
    {
        if (CurrentUserId() == 0)
            HttpContext.Current.Response.Redirect("~/Login.aspx");
    }
}
