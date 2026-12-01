<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Customers.aspx.cs" Inherits="MandaiSystem.Customers" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Customers</h1>
    <p class="muted">Search by name, mobile, email, OTA/Gale, market, or receipt number.</p>
    <div class="toolbar card">
        <div class="field" style="width:100%;max-width:420px"><label>Search</label><asp:TextBox runat="server" ID="txtSearch" CssClass="input" /></div>
        <asp:Button runat="server" ID="btnSearch" CssClass="button" Text="Search" OnClick="btnSearch_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <asp:GridView runat="server" ID="gvCustomers" AutoGenerateColumns="false" CssClass="card table-wrap">
        <Columns>
            <asp:BoundField DataField="FullName" HeaderText="Customer" />
            <asp:BoundField DataField="MobileNumber" HeaderText="Mobile" />
            <asp:BoundField DataField="Email" HeaderText="Email" />
            <asp:TemplateField HeaderText="Properties"><ItemTemplate>
                <%# Eval("Properties") %>
            </ItemTemplate></asp:TemplateField>
            <asp:TemplateField HeaderText="Receipts"><ItemTemplate>
                <%# Eval("ReceiptHistory") %>
            </ItemTemplate></asp:TemplateField>
        </Columns>
    </asp:GridView>
</asp:Content>
