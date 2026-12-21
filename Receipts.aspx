<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Receipts.aspx.cs" Inherits="MandaiSystem.Receipts" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Receipts</h1>
    <p class="muted">All issued receipts, live from the database.</p>
    <div class="card toolbar">
        <div class="field"><label>Employee</label><asp:DropDownList runat="server" ID="ddlEmployee" CssClass="select" /></div>
        <div class="field"><label>From date</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>To date</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Search</label><asp:TextBox runat="server" ID="txtSearch" CssClass="input" placeholder="Receipt, customer, market..." /></div>
        <div class="field"><label>Payment mode</label><asp:DropDownList runat="server" ID="ddlMode" CssClass="select"><asp:ListItem Text="All payment modes" Value="" /><asp:ListItem Text="Cash" /><asp:ListItem Text="Card" /><asp:ListItem Text="UPI" /><asp:ListItem Text="Bank" /></asp:DropDownList></div>
        <div class="field"><label>Status</label><asp:DropDownList runat="server" ID="ddlStatus" CssClass="select"><asp:ListItem Text="All statuses" Value="" /><asp:ListItem Text="Paid" /><asp:ListItem Text="Pending" /><asp:ListItem Text="Void" /></asp:DropDownList></div>
        <asp:Button runat="server" ID="btnSearch" CssClass="button" Text="Search" OnClick="btnSearch_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap receipt-list">
        <asp:GridView runat="server" ID="gvReceipts" AutoGenerateColumns="false" AllowPaging="true" AllowSorting="true" PageSize="10" OnPageIndexChanging="gvReceipts_PageIndexChanging" OnSorting="gvReceipts_Sorting" OnRowCommand="gvReceipts_RowCommand">
            <Columns>
                <asp:BoundField DataField="SerialNumber" HeaderText="Sr. No." />
                <asp:BoundField DataField="ReceiptNumber" HeaderText="Receipt No." SortExpression="ReceiptNumber" />
                <asp:BoundField DataField="IssueDate" HeaderText="Date" DataFormatString="{0:dd-MM-yyyy}" SortExpression="IssueDate" />
                <asp:BoundField DataField="CustomerName" HeaderText="Customer" SortExpression="CustomerName" />
                <asp:BoundField DataField="MarketName" HeaderText="Market" SortExpression="MarketName" />
                <asp:BoundField DataField="PethName" HeaderText="Peth (Marathi)" />
                <asp:BoundField DataField="EmployeeName" HeaderText="Created By" SortExpression="EmployeeName" />
                <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" SortExpression="TotalAmount" />
                <asp:BoundField DataField="PaymentMode" HeaderText="Mode" SortExpression="PaymentMode" />
                <asp:BoundField DataField="Status" HeaderText="Status" SortExpression="Status" />
                <asp:TemplateField HeaderText="Actions"><ItemTemplate>
                    <div class="actions">
                        <asp:HyperLink runat="server" CssClass="icon-action" NavigateUrl='<%# "~/ReceiptDetail.aspx?id=" + Eval("ReceiptId") %>' ToolTip="View Details" aria-label="View Details"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 5c-5.5 0-9.5 5.2-10.5 6.7a.5.5 0 0 0 0 .6C2.5 13.8 6.5 19 12 19s9.5-5.2 10.5-6.7a.5.5 0 0 0 0-.6C21.5 10.2 17.5 5 12 5zm0 11a4 4 0 1 1 0-8 4 4 0 0 1 0 8zm0-2a2 2 0 1 0 0-4 2 2 0 0 0 0 4z"/></svg></asp:HyperLink>
                        <asp:HyperLink runat="server" CssClass="icon-action" NavigateUrl='<%# "~/ReceiptPdf.aspx?id=" + Eval("ReceiptId") %>' ToolTip="Download receipt PDF" aria-label="Download receipt PDF"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M5 20h14v-2H5v2zM11 3h2v8h3l-4 4-4-4h3V3z"/></svg></asp:HyperLink>
                        <asp:LinkButton runat="server" Visible='<%# CanResendSms && Convert.ToString(Eval("Status"))=="Paid" %>' CssClass="icon-action" CommandName="ResendReceiptSms" CommandArgument='<%# Eval("ReceiptId") %>' ToolTip="Resend receipt PDF link by SMS" aria-label="Resend receipt PDF link by SMS"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M20 4H4a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V6a2 2 0 0 0-2-2zm0 4-8 5-8-5V6l8 5 8-5v2z"/></svg></asp:LinkButton>
                        <asp:LinkButton runat="server" Visible='<%# Security.CurrentRole()=="SuperAdmin" %>' CssClass="icon-action delete-action" CommandName="DeleteReceipt" CommandArgument='<%# Eval("ReceiptId") %>' ToolTip="Delete receipt" aria-label="Delete receipt" OnClientClick="return confirm('Remove this receipt from active records?');"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z"/></svg></asp:LinkButton>
                    </div>
                </ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
