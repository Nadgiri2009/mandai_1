<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="AuditLogs.aspx.cs" Inherits="MandaiSystem.AuditLogs" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Audit Logs</h1>
    <asp:GridView runat="server" ID="gvLogs" AutoGenerateColumns="false" CssClass="card table-wrap" AllowPaging="true" PageSize="20" OnPageIndexChanging="gvLogs_PageIndexChanging">
        <Columns>
            <asp:BoundField DataField="Timestamp" HeaderText="Timestamp" DataFormatString="{0:dd-MM-yyyy HH:mm}" />
            <asp:BoundField DataField="FullName" HeaderText="User" />
            <asp:BoundField DataField="Action" HeaderText="Action" />
            <asp:BoundField DataField="EntityType" HeaderText="Entity" />
            <asp:BoundField DataField="EntityId" HeaderText="Entity ID" />
            <asp:BoundField DataField="IPAddress" HeaderText="IP Address" />
        </Columns>
    </asp:GridView>
</asp:Content>
