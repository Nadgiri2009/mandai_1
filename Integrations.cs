using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public static class RazorpayGateway
{
    public sealed class OrderResult
    {
        public string OrderId;
        public string ResponseJson;
    }

    public static string KeyId
    {
        get { return ConfigurationManager.AppSettings["Razorpay:KeyId"] ?? ""; }
    }

    public static string KeySecret
    {
        get { return ConfigurationManager.AppSettings["Razorpay:KeySecret"] ?? ""; }
    }

    public static OrderResult CreateOrder(long receiptId, decimal amount, string receiptNumber)
    {
        if (string.IsNullOrWhiteSpace(KeyId) || string.IsNullOrWhiteSpace(KeySecret))
            throw new InvalidOperationException("Razorpay credentials are not configured.");

        int paise = (int)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
        string json = "{\"amount\":" + paise.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            ",\"currency\":\"INR\",\"receipt\":\"" + receiptNumber.Replace("\"", "") + "\",\"payment_capture\":1}";
        var request = (HttpWebRequest)WebRequest.Create("https://api.razorpay.com/v1/orders");
        request.Method = "POST";
        request.Accept = "application/json";
        request.ContentType = "application/json";
        request.Headers[HttpRequestHeader.Authorization] =
            "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes(KeyId + ":" + KeySecret));

        byte[] body = Encoding.UTF8.GetBytes(json);
        request.ContentLength = body.Length;
        using (var stream = request.GetRequestStream())
            stream.Write(body, 0, body.Length);

        string responseJson;
        try
        {
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                responseJson = reader.ReadToEnd();
        }
        catch (WebException ex)
        {
            using (var response = ex.Response as HttpWebResponse)
            {
                string providerResponse = ex.Message;
                if (response != null)
                {
                    using (var reader = new StreamReader(response.GetResponseStream()))
                        providerResponse = reader.ReadToEnd();
                }
                throw new InvalidOperationException("Razorpay rejected the order: " + providerResponse);
            }
        }

        var match = Regex.Match(responseJson, "\"id\"\\s*:\\s*\"([^\"]+)\"");
        if (!match.Success)
            throw new InvalidOperationException("Razorpay did not return an order ID.");
        return new OrderResult { OrderId = match.Groups[1].Value, ResponseJson = responseJson };
    }

    public static bool VerifySignature(string orderId, string paymentId, string signature)
    {
        if (string.IsNullOrWhiteSpace(KeySecret)) return false;
        var data = orderId + "|" + paymentId;
        using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(KeySecret)))
        {
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            var computed = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            return FixedTimeEquals(computed, (signature ?? "").ToLowerInvariant());
        }
    }

    static bool FixedTimeEquals(string left, string right)
    {
        if (left == null || right == null || left.Length != right.Length) return false;
        int result = 0;
        for (int i = 0; i < left.Length; i++)
            result |= left[i] ^ right[i];
        return result == 0;
    }
}

public static class SmsGateway
{
    public static (bool Success, string Response) SendAcl(string mobileNumber, string message)
    {
        string appId = ConfigurationManager.AppSettings["Sms:Acl:AppId"] ?? "";
        string userId = ConfigurationManager.AppSettings["Sms:Acl:UserId"] ?? "";
        string password = ConfigurationManager.AppSettings["Sms:Acl:Password"] ?? "";
        string sender = ConfigurationManager.AppSettings["Sms:Acl:Sender"] ?? "";
        string dltTemplateId = ConfigurationManager.AppSettings["Sms:Acl:DltTemplateId"] ?? "";
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(sender) ||
            string.IsNullOrWhiteSpace(dltTemplateId))
            return (false, "SMS_CONFIGURATION_MISSING");

        var digits = Regex.Replace(mobileNumber ?? "", "\\D", "");
        if (digits.Length == 12 && digits.StartsWith("91")) digits = digits.Substring(2);
        if (digits.Length != 10) return (false, "INVALID_MOBILE");

        var values = new System.Collections.Specialized.NameValueCollection
        {
            ["appid"] = appId,
            ["userId"] = userId,
            ["pass"] = password,
            ["contenttype"] = "1",
            ["from"] = sender,
            ["to"] = "91" + digits,
            ["text"] = message,
            ["alert"] = "1",
            ["selfid"] = "true",
            ["dlrreq"] = "true",
            ["dtm"] = dltTemplateId
        };
        var parts = new System.Collections.Generic.List<string>();
        foreach (string key in values.AllKeys)
            parts.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(values[key]));
        string formBody = string.Join("&", parts);

        try
        {
            var request = (HttpWebRequest)WebRequest.Create(
                "https://push3.aclgateway.com/servlet/com.aclwireless.pushconnectivity.listeners.TextListener");
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 30000;
            byte[] body = Encoding.UTF8.GetBytes(formBody);
            request.ContentLength = body.Length;
            using (var stream = request.GetRequestStream())
                stream.Write(body, 0, body.Length);

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return (response.StatusCode == HttpStatusCode.OK, reader.ReadToEnd());
        }
        catch (WebException ex)
        {
            using (var response = ex.Response as HttpWebResponse)
            {
                if (response == null) return (false, ex.Message);
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return (false, reader.ReadToEnd());
            }
        }
    }
}
