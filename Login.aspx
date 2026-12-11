<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="MandaiSystem.Login" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Sign in - Mandai System</title>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Styles/site.css") %>?v=20261201-3" />
    <style>
        body { background:#edf3f6; }
        .login-wrap { min-height:100vh; display:flex; align-items:center; justify-content:center; padding:20px; }
        .login-card { width:100%; max-width:420px; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="login-wrap">
            <div class="card login-card">
                <h1>Sign in</h1>
                <p class="muted">Enter your registered Mobile Number to receive a one-time code.</p>
                <div class="field" style="margin-bottom:14px">
                    <asp:Label runat="server" AssociatedControlID="txtMobile" Text="Mobile Number" />
                    <asp:TextBox runat="server" ID="txtMobile" CssClass="input" MaxLength="10" />
                </div>
                <asp:Panel runat="server" ID="pnlOtp" Visible="false" CssClass="field" style="margin-bottom:14px">
                    <asp:Label runat="server" AssociatedControlID="txtOtp" Text="One-time code" />
                    <asp:TextBox runat="server" ID="txtOtp" CssClass="input" MaxLength="6"
                        autocomplete="one-time-code" inputmode="numeric" />
                    <p class="muted">Never share your code. Mandai staff will never ask you for it.</p>
                </asp:Panel>
                <asp:Label runat="server" ID="lblMessage" CssClass="error" />
                <div style="margin-top:14px">
                    <asp:Button runat="server" ID="btnSubmit" CssClass="button" Text="Send verification code" OnClick="btnSubmit_Click" />
                </div>
            </div>
        </div>
    </form>
</body>
</html>
