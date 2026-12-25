<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="RolePermissions.aspx.cs" Inherits="MandaiSystem.RolePermissionsPage" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Role Permissions</h1>
    <p class="muted">Changes take effect on each user's next request. SuperAdmin remains the protected application administrator.</p>
    <asp:Label runat="server" ID="lblMessage" />
    <section class="card">
        <div class="field">
            <label for="<%= ddlRole.ClientID %>">Role</label>
            <asp:DropDownList runat="server" ID="ddlRole" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlRole_SelectedIndexChanged" />
        </div>
        <h2>Allowed operations</h2>
        <asp:CheckBoxList runat="server" ID="cblPermissions" RepeatLayout="Flow" RepeatDirection="Vertical" CssClass="permission-list" />
        <asp:Button runat="server" ID="btnSave" CssClass="button" Text="Save Permissions" OnClick="btnSave_Click" />
    </section>
</asp:Content>
