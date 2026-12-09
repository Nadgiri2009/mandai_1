using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;

namespace MandaiSystem
{
    public partial class Login : System.Web.UI.Page
    {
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

            if (!pnlOtp.Visible)
            {
                DataTable userCheck = Database.Table(
                    @"SELECT u.UserId,u.FullName,r.RoleName
                      FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId
                      WHERE u.MobileNumber=@Mobile AND u.IsActive=1",
                    new SqlParameter("@Mobile", mobile));
                if (userCheck.Rows.Count == 0)
                {
                    LogLoginFailure("Mobile number is not registered as an active user.");
                    lblMessage.Text = "This Mobile Number is not registered as an active user.";
                    return;
                }

                var otp = new Random().Next(100000, 1000000).ToString();
                Database.Execute(
                    @"INSERT INTO OtpRequests(MobileNumber,OtpHash,ExpiresAt,Attempts)
                      VALUES(@Mobile,@OtpHash,DATEADD(MINUTE,5,SYSUTCDATETIME()),0)",
                    new SqlParameter("@Mobile", mobile),
                    new SqlParameter("@OtpHash", Security.HashOtp(otp)));
                string smsMode = System.Configuration.ConfigurationManager.AppSettings["Sms:Mode"] ?? "LogOnly";
                if (!smsMode.Equals("LogOnly", StringComparison.OrdinalIgnoreCase))
                {
                    var sms = SmsGateway.SendAcl(
                        mobile,
                        "Your OTP Number is " + otp + ". Please enter the OTP to proceed. Thank you, Mandai Department.");
                    if (!sms.Success)
                    {
                        LogLoginFailure("OTP delivery failed.");
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "OTP SMS delivery failed: " + sms.Response;
                        return;
                    }
                }
                Database.Execute(
                    @"INSERT INTO LoginHistory(MobileNumber,Success,IPAddress,DeviceInfo)
                      VALUES(@Mobile,0,@Ip,@Device)",
                    new SqlParameter("@Mobile", mobile),
                    new SqlParameter("@Ip", Request.UserHostAddress ?? ""),
                    new SqlParameter("@Device", Request.UserAgent ?? ""));

                pnlOtp.Visible = true;
                txtMobile.ReadOnly = true;
                btnSubmit.Text = "Verify and sign in";
                lblMessage.CssClass = "success";
                lblMessage.Text = "OTP request created. In LogOnly mode the code is: " + otp;
                return;
            }

            var otpValue = txtOtp.Text.Trim();
            if (otpValue.Length != 6)
            {
                LogLoginFailure("OTP format was invalid.");
                lblMessage.Text = "Enter the 6-digit OTP.";
                return;
            }
            var row = Database.Table(
                @"SELECT TOP 1 OtpId,OtpHash,Attempts
                  FROM OtpRequests
                  WHERE MobileNumber=@Mobile AND ConsumedAt IS NULL AND ExpiresAt>SYSUTCDATETIME()
                  ORDER BY OtpId DESC",
                new SqlParameter("@Mobile", mobile)).Rows;
            if (row.Count == 0)
            {
                LogLoginFailure("OTP was expired or not requested.");
                lblMessage.Text = "OTP expired or not requested.";
                return;
            }
            var otpRow = row[0];
            int attempts = Convert.ToInt32(otpRow["Attempts"]);
            if (attempts >= 3)
            {
                LogLoginFailure("OTP attempt limit reached.");
                lblMessage.Text = "Too many attempts. Request a new OTP.";
                return;
            }
            if (!EqualsOtp(Convert.ToString(otpRow["OtpHash"]), otpValue))
            {
                Database.Execute("UPDATE OtpRequests SET Attempts=Attempts+1 WHERE OtpId=@OtpId",
                    new SqlParameter("@OtpId", otpRow["OtpId"]));
                LogLoginFailure("OTP verification failed.");
                lblMessage.Text = "Incorrect OTP.";
                return;
            }

            Database.Execute("UPDATE OtpRequests SET ConsumedAt=SYSUTCDATETIME() WHERE OtpId=@OtpId",
                new SqlParameter("@OtpId", otpRow["OtpId"]));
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

        void LogLoginFailure(string reason)
        {
            AuditLogger.Write(Context, "LOGIN", "User", null,
                "Login attempt failed.", null, null, false, reason);
        }

        private static bool EqualsOtp(string hash, string otp)
        {
            return string.Equals(hash, Security.HashOtp(otp), StringComparison.Ordinal);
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
