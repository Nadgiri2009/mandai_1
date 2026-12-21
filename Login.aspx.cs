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

        protected override void OnInit(EventArgs e)
        {
            if (Session["LoginViewStateKey"] == null)
                Session["LoginViewStateKey"] = Guid.NewGuid().ToString("N");
            ViewStateUserKey = Convert.ToString(Session["LoginViewStateKey"]);
            bool developmentLoginEnabled = Request.IsLocal &&
                string.Equals(
                    System.Configuration.ConfigurationManager.AppSettings["Login:DevelopmentMode"],
                    "true", StringComparison.OrdinalIgnoreCase);
            ltLoginInstructions.Text = developmentLoginEnabled
                ? "Local development sign-in is enabled. Enter the mobile number of an active registered user; no OTP is sent or displayed."
                : "Enter your registered Mobile Number to receive a one-time code.";
            if (developmentLoginEnabled)
                btnSubmit.Text = "Sign in (local development)";
            base.OnInit(e);
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            lblMessage.Text = "";
            var mobile = NormalizeMobile(txtMobile.Text);
            if (mobile.Length != 10)
            {
                LogLoginFailure("Invalid mobile number format.");
                lblMessage.Text = "Enter a valid 10-digit Mobile Number.";
                return;
            }

            string developmentMode =
                System.Configuration.ConfigurationManager.AppSettings["Login:DevelopmentMode"] ?? "";
            bool developmentLoginEnabled =
                Request.IsLocal && developmentMode.Equals("true", StringComparison.OrdinalIgnoreCase);

            if (!pnlOtp.Visible)
            {
                if (developmentLoginEnabled)
                {
                    DataTable developmentUser = Database.Table(
                        @"SELECT u.UserId,u.FullName,r.RoleName
                          FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId
                          WHERE u.MobileNumber=@Mobile AND u.IsActive=1",
                        new SqlParameter("@Mobile", mobile));
                    if (developmentUser.Rows.Count == 0)
                    {
                        LogLoginFailure("Development login mobile number was not registered.");
                        lblMessage.Text = "This Mobile Number is not registered as an active user.";
                        return;
                    }

                    CompleteDevelopmentLogin(developmentUser.Rows[0], mobile);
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
            if (otpValue.Length != 6)
            {
                LogLoginFailure("OTP format was invalid.");
                lblMessage.Text = "Enter the 6-digit OTP.";
                return;
            }
            if (!TryConsumeOtp(mobile, otpValue))
            {
                LogLoginFailure("OTP verification failed.");
                lblMessage.Text = "The code is invalid or expired. Request a new one.";
                return;
            }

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

        private void CompleteDevelopmentLogin(DataRow user, string mobile)
        {
            Database.Execute("UPDATE Users SET LastLoginAt=SYSUTCDATETIME() WHERE UserId=@UserId",
                new SqlParameter("@UserId", user["UserId"]));
            Database.Execute(
                @"INSERT INTO LoginHistory(UserId,MobileNumber,Success,IPAddress,DeviceInfo)
                  VALUES(@UserId,@Mobile,1,@Ip,@Device)",
                new SqlParameter("@UserId", user["UserId"]),
                new SqlParameter("@Mobile", mobile),
                new SqlParameter("@Ip", Request.UserHostAddress ?? ""),
                new SqlParameter("@Device", Request.UserAgent ?? ""));
            Security.SignIn(Convert.ToInt32(user["UserId"]),
                Convert.ToString(user["RoleName"]), Convert.ToString(user["FullName"]));
            AuditLogger.Write(Context, "LOGIN", "User", Convert.ToString(user["UserId"]),
                "User signed in using local development login.", null, null, true, null);
            Response.Redirect("~/Dashboard.aspx");
        }

        private static bool TryCreateOtpRequest(string mobile, string otp, string ipAddress, out long otpId)
        {
            otpId = 0;
            string normalizedIp = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress;

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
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

        private static bool TryConsumeOtp(string mobile, string otp)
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
                      ORDER BY OtpId DESC",
                    connection, transaction))
                {
                    command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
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
