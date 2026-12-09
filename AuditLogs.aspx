<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="AuditLogs.aspx.cs" Inherits="MandaiSystem.AuditLogs" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Audit Logs</h1>
    <p class="muted">Read-only activity history for administrative and receipt operations.</p>
    <div class="card toolbar">
        <div class="field"><label>Employee</label><asp:DropDownList runat="server" ID="ddlEmployee" CssClass="select" /></div>
        <div class="field"><label>Module</label><asp:DropDownList runat="server" ID="ddlModule" CssClass="select" /></div>
        <div class="field"><label>Action</label><asp:DropDownList runat="server" ID="ddlAction" CssClass="select" /></div>
        <div class="field"><label>Date from</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Date to</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Status</label><asp:DropDownList runat="server" ID="ddlStatus" CssClass="select">
            <asp:ListItem Text="All statuses" Value="" />
            <asp:ListItem Text="Success" Value="1" />
            <asp:ListItem Text="Failure" Value="0" />
        </asp:DropDownList></div>
        <asp:Button runat="server" ID="btnSearch" CssClass="button" Text="Apply filters" OnClick="btnSearch_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap audit-log">
        <asp:GridView runat="server" ID="gvLogs" AutoGenerateColumns="false" AllowPaging="true" PageSize="20"
            OnPageIndexChanging="gvLogs_PageIndexChanging" OnRowCommand="gvLogs_RowCommand">
            <Columns>
                <asp:BoundField DataField="SerialNumber" HeaderText="Sr. No." />
                <asp:BoundField DataField="UserName" HeaderText="Employee / User" />
                <asp:BoundField DataField="ModuleName" HeaderText="Module" />
                <asp:BoundField DataField="Action" HeaderText="Action" />
                <asp:BoundField DataField="AffectedRecord" HeaderText="Affected Record" />
                <asp:BoundField DataField="Description" HeaderText="Description" />
                <asp:BoundField DataField="Timestamp" HeaderText="Date &amp; Time" DataFormatString="{0:dd-MM-yyyy HH:mm:ss}" />
                <asp:BoundField DataField="ActionStatus" HeaderText="Status" />
                <asp:TemplateField HeaderText="Details"><ItemTemplate>
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="ViewAuditDetails"
                        CommandArgument='<%# Eval("AuditLogId") %>' ToolTip="View Details" aria-label="View Details">
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 5c-5.5 0-9.5 5.2-10.5 6.7a.5.5 0 0 0 0 .6C2.5 13.8 6.5 19 12 19s9.5-5.2 10.5-6.7a.5.5 0 0 0 0-.6C21.5 10.2 17.5 5 12 5zm0 11a4 4 0 1 1 0-8 4 4 0 0 1 0 8zm0-2a2 2 0 1 0 0-4 2 2 0 0 0 0 4z"/></svg>
                    </asp:LinkButton>
                </ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
    <asp:Panel runat="server" ID="pnlDetails" Visible="false" CssClass="card audit-detail">
        <h2>Activity Details</h2>
        <dl class="audit-detail-grid">
            <dt>Employee / User</dt><dd><asp:Literal runat="server" ID="ltDetailUser" /></dd>
            <dt>Employee ID</dt><dd><asp:Literal runat="server" ID="ltDetailEmployeeId" /></dd>
            <dt>Role</dt><dd><asp:Literal runat="server" ID="ltDetailRole" /></dd>
            <dt>Module / Page</dt><dd><asp:Literal runat="server" ID="ltDetailPage" /></dd>
            <dt>Action</dt><dd><asp:Literal runat="server" ID="ltDetailAction" /></dd>
            <dt>Record</dt><dd><asp:Literal runat="server" ID="ltDetailRecord" /></dd>
            <dt>Description</dt><dd><asp:Literal runat="server" ID="ltDetailDescription" /></dd>
            <dt>Timestamp</dt><dd><asp:Literal runat="server" ID="ltDetailTimestamp" /></dd>
            <dt>IP address</dt><dd><asp:Literal runat="server" ID="ltDetailIp" /></dd>
            <dt>Browser / device</dt><dd><asp:Literal runat="server" ID="ltDetailDevice" /></dd>
            <dt>Status / failure</dt><dd><asp:Literal runat="server" ID="ltDetailStatus" /></dd>
            <dt>Previous values</dt><dd><pre><asp:Literal runat="server" ID="ltBeforeValues" /></pre></dd>
            <dt>New values</dt><dd><pre><asp:Literal runat="server" ID="ltAfterValues" /></pre></dd>
        </dl>
    </asp:Panel>
</asp:Content>
