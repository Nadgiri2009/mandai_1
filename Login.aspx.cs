using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Web.Hosting;

namespace MandaiSystem
{
    public partial class Login : System.Web.UI.Page
    {
        private const int OtpCooldownSeconds = 60;
        private const int OtpMobileLimit = 3;
        private const int OtpMobileWindowMinutes = 15;
        private const int OtpIpLimit = 10;
        private const int OtpIpWindowHours = 1;
        private const string DevelopmentOtpSessionKey = "Login.DevelopmentOtp";
        private const string DevelopmentOtpExpirySessionKey = "Login.DevelopmentOtpExpiryUtc";
        private const string DevelopmentOtpMobileSessionKey = "Login.DevelopmentOtpMobile";
        private const string DevelopmentOtpIdSessionKey = "Login.DevelopmentOtpId";
        private const string LoginViewStateCookieName = "MandaiLoginViewState";

        protected override void OnInit(EventArgs e)
        {
            AllowLocalDevelopmentCookiesOverHttp();
            ViewStateUserKey = GetLoginViewStateKey();
            bool developmentOtpEnabled = IsDevelopmentOtpEnabled();
            ltLoginInstructions.Text = developmentOtpEnabled
                ? "Enter your registered Mobile Number. A development OTP will be shown here and must be verified."
                : "Enter your registered Mobile Number to receive a one-time code.";
            if (developmentOtpEnabled)
            {
                string displayedOtp = Session[DevelopmentOtpSessionKey] as string;
                DateTime expiresAtUtc = Session[DevelopmentOtpExpirySessionKey] is DateTime
                    ? (DateTime)Session[DevelopmentOtpExpirySessionKey]
                    : DateTime.MinValue;
                if (!string.IsNullOrEmpty(displayedOtp) &&
                    expiresAtUtc > DateTime.UtcNow)
                {
                    txtMobile.Text = Convert.ToString(Session[DevelopmentOtpMobileSessionKey]);
                    pnlOtp.Visible = true;
                    pnlDevelopmentOtp.Visible = true;
                    ltDevelopmentOtp.Text = System.Web.HttpUtility.HtmlEncode(displayedOtp);
                    txtMobile.ReadOnly = true;
                    btnSubmit.Text = "Verify and sign in";
                }
                else
                {
                    Session.Remove(DevelopmentOtpSessionKey);
                    Session.Remove(DevelopmentOtpExpirySessionKey);
                    Session.Remove(DevelopmentOtpMobileSessionKey);
                    Session.Remove(DevelopmentOtpIdSessionKey);
                    pnlDevelopmentOtp.Visible = false;
                    btnSubmit.Text = "Send verification code";
                }
            }
            base.OnInit(e);
        }

        private string GetLoginViewStateKey()
        {
            var cookie = Request.Cookies[LoginViewStateCookieName];
            string key = cookie == null ? null : cookie.Value;
            if (key != null && key.Length == 43)
                return key;

            var randomBytes = new byte[32];
            using (var random = new RNGCryptoServiceProvider())
                random.GetBytes(randomBytes);

            key = Convert.ToBase64String(randomBytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
            Response.Cookies.Add(new System.Web.HttpCookie(LoginViewStateCookieName, key)
            {
                HttpOnly = true,
                Secure = Request.IsSecureConnection,
                Path = Request.ApplicationPath
            });
            return key;
        }

        private void AllowLocalDevelopmentCookiesOverHttp()
        {
            if (!IsDevelopmentOtpEnabled() || Request.IsSecureConnection)
                return;

            Response.AddOnSendingHeaders(context =>
            {
                var sessionCookie = FindResponseCookie(
                    context.Response.Cookies, "ASP.NET_SessionId");
                if (sessionCookie != null)
                    sessionCookie.Secure = false;

                var authCookie = FindResponseCookie(
                    context.Response.Cookies,
                    System.Web.Security.FormsAuthentication.FormsCookieName);
                if (authCookie != null)
                    authCookie.Secure = false;
            });
        }

        private static System.Web.HttpCookie FindResponseCookie(
            System.Web.HttpCookieCollection cookies, string name)
        {
            foreach (string cookieName in cookies.AllKeys)
            {
                if (string.Equals(cookieName, name, StringComparison.OrdinalIgnoreCase))
                    return cookies.Get(cookieName);
            }
            return null;
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            lblMessage.Text = "";
            var mobile = NormalizeMobile(txtMobile.Text);
            bool developmentOtpEnabled = IsDevelopmentOtpEnabled();
            DateTime developmentOtpExpiry = Session[DevelopmentOtpExpirySessionKey] is DateTime
                ? (DateTime)Session[DevelopmentOtpExpirySessionKey]
                : DateTime.MinValue;
            string developmentOtpMobile = NormalizeMobile(
                Convert.ToString(Session[DevelopmentOtpMobileSessionKey]));
            bool hasActiveDevelopmentOtp = developmentOtpEnabled &&
                !string.IsNullOrEmpty(Session[DevelopmentOtpSessionKey] as string) &&
                developmentOtpExpiry > DateTime.UtcNow &&
                developmentOtpMobile.Length == 10 &&
                Session[DevelopmentOtpIdSessionKey] != null;

            if (developmentOtpEnabled && !hasActiveDevelopmentOtp)
            {
                if (mobile.Length != 10)
                {
                    LogLoginFailure("Invalid mobile number format.");
                    lblMessage.Text = "Enter a valid 10-digit Mobile Number.";
                    return;
                }
                RequestDevelopmentOtp(mobile);
                return;
            }

            if (developmentOtpEnabled)
            {
                mobile = developmentOtpMobile;
            }
            else if (!pnlOtp.Visible)
            {
                if (mobile.Length != 10)
                {
                    LogLoginFailure("Invalid mobile number format.");
                    lblMessage.Text = "Enter a valid 10-digit Mobile Number.";
                    return;
                }

                var otp = GenerateOtp();
                long otpId;
                bool rateLimitAllowed = TryCreateOtpRequest(
                    mobile, otp, Request.UserHostAddress, out otpId);
                if (!rateLimitAllowed)
                    LogLoginFailure("OTP rate limit reached.");

                DataTable userCheck = Database.Table(
                    @"SELECT u.UserId,u.FullName,r.RoleName
                      FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId
                      WHERE u.MobileNumber=@Mobile AND u.IsActive=1",
                    new SqlParameter("@Mobile", mobile));
                bool registeredUser = userCheck.Rows.Count > 0;
                if (!registeredUser)
                {
                    LogLoginFailure("Mobile number is not registered as an active user.");
                }

                string smsMode = System.Configuration.ConfigurationManager.AppSettings["Sms:Mode"] ?? "LogOnly";
                if (registeredUser && rateLimitAllowed &&
                    smsMode.Equals("Live", StringComparison.OrdinalIgnoreCase))
                {
                    QueueOtpSms(mobile, otp, otpId);
                }
                else if (registeredUser)
                {
                    LogLoginFailure("OTP SMS delivery is not enabled.");
                }

                pnlOtp.Visible = true;
                txtMobile.ReadOnly = true;
                btnSubmit.Text = "Verify and sign in";
                lblMessage.CssClass = "success";
                lblMessage.Text = "If this number is registered, an OTP may be sent. Never share it.";
                return;
            }

            var otpValue = txtOtp.Text.Trim();
            if (developmentOtpEnabled && string.IsNullOrEmpty(otpValue))
                otpValue = (Request.Form[txtOtp.UniqueID] ?? "").Trim();
            if (otpValue.Length != 6)
            {
                LogLoginFailure("OTP format was invalid.");
                lblMessage.Text = "Enter the 6-digit OTP.";
                return;
            }
            long? expectedOtpId = null;
            if (developmentOtpEnabled)
            {
                long parsedOtpId;
                if (!long.TryParse(Convert.ToString(Session[DevelopmentOtpIdSessionKey]), out parsedOtpId))
                {
                    LogLoginFailure("Development OTP session reference was missing.");
                    lblMessage.Text = "The code is invalid or expired. Request a new one.";
                    return;
                }
                expectedOtpId = parsedOtpId;
            }

            if (!TryConsumeOtp(mobile, otpValue, expectedOtpId))
            {
                LogLoginFailure("OTP verification failed.");
                lblMessage.Text = "The code is invalid or expired. Request a new one.";
                return;
            }
            Session.Remove(DevelopmentOtpSessionKey);
            Session.Remove(DevelopmentOtpExpirySessionKey);
            Session.Remove(DevelopmentOtpMobileSessionKey);
            Session.Remove(DevelopmentOtpIdSessionKey);

            DataTable user = Database.Table(
                @"SELECT u.UserId,u.FullName,r.RoleName
                  FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId
                  WHERE u.MobileNumber=@Mobile AND u.IsActive=1",
                new SqlParameter("@Mobile", mobile));
            if (user.Rows.Count == 0)
            {
                LogLoginFailure("Account is not registered as an active user.");
                lblMessage.Text = "This Mobile Number is not registered as an active user.";
                return;
            }
            var u = user.Rows[0];
            Database.Execute("UPDATE Users SET LastLoginAt=SYSUTCDATETIME() WHERE UserId=@UserId",
                new SqlParameter("@UserId", u["UserId"]));
            Database.Execute(
                @"INSERT INTO LoginHistory(UserId,MobileNumber,Success,IPAddress,DeviceInfo)
                  VALUES(@UserId,@Mobile,1,@Ip,@Device)",
                new SqlParameter("@UserId", u["UserId"]),
                new SqlParameter("@Mobile", mobile),
                new SqlParameter("@Ip", Request.UserHostAddress ?? ""),
                new SqlParameter("@Device", Request.UserAgent ?? ""));
            Security.SignIn(Convert.ToInt32(u["UserId"]), Convert.ToString(u["RoleName"]), Convert.ToString(u["FullName"]));
            AuditLogger.Write(Context, "LOGIN", "User", Convert.ToString(u["UserId"]),
                "User signed in successfully.", null, null, true, null);
            Response.Redirect("~/Dashboard.aspx");
        }

        private bool IsDevelopmentOtpEnabled()
        {
            string setting = System.Configuration.ConfigurationManager.AppSettings["Login:DevelopmentMode"] ?? "";
            return Request.IsLocal && setting.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private void RequestDevelopmentOtp(string mobile)
        {
            DataTable user = Database.Table(
                @"SELECT u.UserId
                  FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId
                  WHERE u.MobileNumber=@Mobile AND u.IsActive=1",
                new SqlParameter("@Mobile", mobile));
            if (user.Rows.Count == 0)
            {
                LogLoginFailure("Development OTP mobile number was not registered.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "This Mobile Number is not registered as an active user.";
                return;
            }

            string otp = GenerateOtp();
            long otpId;
            // This branch is restricted to loopback development requests.
            if (!TryCreateOtpRequest(
                mobile, otp, Request.UserHostAddress, out otpId, enforceRateLimits: false))
            {
                LogLoginFailure("Development OTP rate limit reached.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "A new code cannot be requested yet. Wait before trying again.";
                return;
            }

            Session[DevelopmentOtpSessionKey] = otp;
            Session[DevelopmentOtpExpirySessionKey] = DateTime.UtcNow.AddMinutes(5);
            Session[DevelopmentOtpMobileSessionKey] = mobile;
            Session[DevelopmentOtpIdSessionKey] = otpId;
            pnlOtp.Visible = true;
            pnlDevelopmentOtp.Visible = true;
            txtMobile.ReadOnly = true;
            txtOtp.Text = "";
            ltDevelopmentOtp.Text = System.Web.HttpUtility.HtmlEncode(otp);
            btnSubmit.Text = "Verify and sign in";
            lblMessage.CssClass = "success";
            lblMessage.Text = "Development OTP generated. It expires in 5 minutes.";
        }

        private static bool TryCreateOtpRequest(
            string mobile, string otp, string ipAddress, out long otpId, bool enforceRateLimits = true)
        {
            otpId = 0;
            string normalizedIp = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress;

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                if (enforceRateLimits)
                {
                    int mobileRequests;
                    bool cooldownActive;
                    using (var command = new SqlCommand(
                        @"SELECT COUNT(*),
                                 CASE WHEN MAX(CreatedAt)>=DATEADD(SECOND,-@CooldownSeconds,SYSUTCDATETIME())
                                      THEN 1 ELSE 0 END
                          FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
                          WHERE MobileNumber=@Mobile
                            AND CreatedAt>=DATEADD(MINUTE,-@WindowMinutes,SYSUTCDATETIME())",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                        command.Parameters.Add("@CooldownSeconds", SqlDbType.Int).Value = OtpCooldownSeconds;
                        command.Parameters.Add("@WindowMinutes", SqlDbType.Int).Value = OtpMobileWindowMinutes;
                        using (var reader = command.ExecuteReader())
                        {
                            reader.Read();
                            mobileRequests = reader.GetInt32(0);
                            cooldownActive = reader.GetInt32(1) == 1;
                        }
                    }

                    if (cooldownActive || mobileRequests >= OtpMobileLimit)
                    {
                        transaction.Rollback();
                        return false;
                    }

                    if (normalizedIp != null)
                    {
                        int ipRequests;
                        using (var command = new SqlCommand(
                            @"SELECT COUNT(*)
                              FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
                              WHERE RequestIp=@RequestIp
                                AND CreatedAt>=DATEADD(HOUR,-@WindowHours,SYSUTCDATETIME())",
                            connection, transaction))
                        {
                            command.Parameters.Add("@RequestIp", SqlDbType.VarChar, 45).Value = normalizedIp;
                            command.Parameters.Add("@WindowHours", SqlDbType.Int).Value = OtpIpWindowHours;
                            ipRequests = Convert.ToInt32(command.ExecuteScalar());
                        }

                        if (ipRequests >= OtpIpLimit)
                        {
                            transaction.Rollback();
                            return false;
                        }
                    }
                }

                using (var command = new SqlCommand(
                    @"INSERT INTO dbo.OtpRequests(MobileNumber,OtpHash,ExpiresAt,Attempts,RequestIp)
                      VALUES(@Mobile,@OtpHash,DATEADD(MINUTE,5,SYSUTCDATETIME()),0,@RequestIp);
                      SELECT CONVERT(bigint,SCOPE_IDENTITY());",
                    connection, transaction))
                {
                    command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                    command.Parameters.Add("@OtpHash", SqlDbType.VarChar, 200).Value = Security.HashOtp(otp);
                    command.Parameters.Add("@RequestIp", SqlDbType.VarChar, 45).Value =
                        (object)normalizedIp ?? DBNull.Value;
                    otpId = Convert.ToInt64(command.ExecuteScalar());
                }

                transaction.Commit();
                return true;
            }
        }

        private static bool TryConsumeOtp(string mobile, string otp, long? expectedOtpId)
        {
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                long otpId;
                string otpHash;
                int attempts;
                using (var command = new SqlCommand(
                    @"SELECT TOP (1) OtpId,OtpHash,Attempts
                      FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
                      WHERE MobileNumber=@Mobile AND ConsumedAt IS NULL
                        AND ExpiresAt>SYSUTCDATETIME()
                        AND (@OtpId IS NULL OR OtpId=@OtpId)
                      ORDER BY OtpId DESC",
                    connection, transaction))
                {
                    command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                    command.Parameters.Add("@OtpId", SqlDbType.BigInt).Value =
                        expectedOtpId.HasValue ? (object)expectedOtpId.Value : DBNull.Value;
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            transaction.Rollback();
                            return false;
                        }
                        otpId = reader.GetInt64(0);
                        otpHash = reader.GetString(1);
                        attempts = reader.GetInt32(2);
                    }
                }

                if (attempts >= 3)
                {
                    transaction.Rollback();
                    return false;
                }

                if (!EqualsOtp(otpHash, otp))
                {
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.OtpRequests
                          SET Attempts=Attempts+1
                          WHERE OtpId=@OtpId AND Attempts<3
                            AND ConsumedAt IS NULL AND ExpiresAt>SYSUTCDATETIME()",
                        connection, transaction))
                    {
                        command.Parameters.Add("@OtpId", SqlDbType.BigInt).Value = otpId;
                        command.ExecuteNonQuery();
                    }
                    transaction.Commit();
                    return false;
                }

                using (var command = new SqlCommand(
                    @"UPDATE dbo.OtpRequests SET ConsumedAt=SYSUTCDATETIME()
                      WHERE OtpId=@OtpId AND Attempts<3
                        AND ConsumedAt IS NULL AND ExpiresAt>SYSUTCDATETIME()",
                    connection, transaction))
                {
                    command.Parameters.Add("@OtpId", SqlDbType.BigInt).Value = otpId;
                    if (command.ExecuteNonQuery() != 1)
                    {
                        transaction.Rollback();
                        return false;
                    }
                }

                transaction.Commit();
                return true;
            }
        }

        private static void QueueOtpSms(string mobile, string otp, long otpId)
        {
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(cancellationToken =>
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        InvalidateOtp(otpId);
                        return;
                    }

                    try
                    {
                        var delivery = SmsGateway.SendAcl(
                            mobile,
                            "Mandai sign-in code: " + otp +
                            ". Never share it. Mandai staff will never ask for it.");
                        if (!delivery.Success)
                        {
                            InvalidateOtp(otpId);
                            System.Diagnostics.Trace.TraceWarning(
                                "OTP SMS delivery failed for request {0}.", otpId);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceError(
                            "OTP SMS worker failed for request {0}; exception type: {1}.",
                            otpId, ex.GetType().FullName);
                        InvalidateOtp(otpId);
                    }
                });
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "OTP SMS work could not be queued for request {0}; exception type: {1}.",
                    otpId, ex.GetType().FullName);
                InvalidateOtp(otpId);
            }
        }

        private static void InvalidateOtp(long otpId)
        {
            try
            {
                Database.Execute(
                    "UPDATE dbo.OtpRequests SET ConsumedAt=SYSUTCDATETIME() WHERE OtpId=@OtpId",
                    new SqlParameter("@OtpId", otpId));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "OTP invalidation failed for request {0}; exception type: {1}.",
                    otpId, ex.GetType().FullName);
            }
        }

        void LogLoginFailure(string reason)
        {
            AuditLogger.Write(Context, "LOGIN", "User", null,
                "Login attempt failed.", null, null, false, reason);
        }

        private static bool EqualsOtp(string hash, string otp)
        {
            return string.Equals(hash, Security.HashOtp(otp), StringComparison.Ordinal);
        }

        private static string GenerateOtp()
        {
            byte[] bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(bytes);
            uint value = BitConverter.ToUInt32(bytes, 0);
            return (100000 + value % 900000)
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string NormalizeMobile(string value)
        {
            var digits = "";
            foreach (char c in value ?? "") if (char.IsDigit(c)) digits += c;
            if (digits.Length == 12 && digits.StartsWith("91")) digits = digits.Substring(2);
            return digits;
        }
    }
}
