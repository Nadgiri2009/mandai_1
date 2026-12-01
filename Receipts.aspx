<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Receipts.aspx.cs" Inherits="MandaiSystem.Receipts" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Receipts</h1>
    <p class="muted">All issued receipts, live from the database.</p>
    <div class="card toolbar">
        <div class="field"><label>From date</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>To date</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Payment mode</label><asp:DropDownList runat="server" ID="ddlMode" CssClass="select"><asp:ListItem Text="All payment modes" Value="" /><asp:ListItem Text="Cash" /><asp:ListItem Text="Card" /><asp:ListItem Text="UPI" /><asp:ListItem Text="Bank" /></asp:DropDownList></div>
        <div class="field"><label>Status</label><asp:DropDownList runat="server" ID="ddlStatus" CssClass="select"><asp:ListItem Text="All statuses" Value="" /><asp:ListItem Text="Paid" /><asp:ListItem Text="Pending" /><asp:ListItem Text="Void" /></asp:DropDownList></div>
        <asp:Button runat="server" ID="btnSearch" CssClass="button" Text="Search" OnClick="btnSearch_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap">
        <asp:GridView runat="server" ID="gvReceipts" AutoGenerateColumns="false" AllowPaging="true" PageSize="10" OnPageIndexChanging="gvReceipts_PageIndexChanging" OnRowCommand="gvReceipts_RowCommand">
            <Columns>
                <asp:BoundField DataField="ReceiptNumber" HeaderText="Receipt No." />
                <asp:BoundField DataField="IssueDate" HeaderText="Date" DataFormatString="{0:dd-MM-yyyy}" />
                <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
                <asp:BoundField DataField="MarketName" HeaderText="Market" />
                <asp:BoundField DataField="EmployeeName" HeaderText="Created By" />
                <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="PaymentMode" HeaderText="Mode" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:TemplateField HeaderText="Actions"><ItemTemplate>
                    <div class="actions">
                        <asp:HyperLink runat="server" NavigateUrl='<%# "~/ReceiptDetail.aspx?id=" + Eval("ReceiptId") %>' Text="View" />
                        <asp:LinkButton runat="server" Visible='<%# Security.CurrentRole()=="SuperAdmin" %>' CssClass="icon-action delete-action" CommandName="DeleteReceipt" CommandArgument='<%# Eval("ReceiptId") %>' ToolTip="Delete receipt" aria-label="Delete receipt" OnClientClick="return confirm('Remove this receipt from active records?');"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z"/></svg></asp:LinkButton>
                    </div>
                </ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
