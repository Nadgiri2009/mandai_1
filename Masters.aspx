<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Masters.aspx.cs" Inherits="MandaiSystem.Masters" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Master</h1>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card toolbar">
        <asp:DropDownList runat="server" ID="ddlSection" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlSection_SelectedIndexChanged">
            <asp:ListItem Text="Markets" Value="markets" />
            <asp:ListItem Text="Receipt Types" Value="types" />
            <asp:ListItem Text="GST Configuration" Value="gst" />
            <asp:ListItem Text="OTA/Gale Parvana Fee" Value="ota-gale-fee" />
            <asp:ListItem Text="Employees" Value="employees" />
        </asp:DropDownList>
    </div>
    <asp:Panel runat="server" ID="pnlMarkets" CssClass="card">
        <h2>Markets</h2>
        <div class="grid">
            <div class="field"><label>Market Code</label><asp:TextBox runat="server" ID="txtMarketCode" CssClass="input" /></div>
            <div class="field"><label>Market Name</label><asp:TextBox runat="server" ID="txtMarketName" CssClass="input" /></div>
            <div class="field"><label>Market Name (Marathi)</label><asp:TextBox runat="server" ID="txtMarketNameMr" CssClass="input" /></div>
            <div class="field"><label>Ward</label><asp:TextBox runat="server" ID="txtWard" CssClass="input" /></div>
            <div class="field"><label>Address</label><asp:TextBox runat="server" ID="txtAddress" CssClass="input" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfMarketId" />
        <asp:Button runat="server" ID="btnSaveMarket" CssClass="button" Text="Save Market" OnClick="btnSaveMarket_Click" />
        <div class="table-wrap" style="margin-top:16px"><asp:GridView runat="server" ID="gvMarkets" AutoGenerateColumns="false" OnRowCommand="gvMarkets_RowCommand">
            <Columns><asp:BoundField DataField="MarketCode" HeaderText="Code" /><asp:BoundField DataField="MarketName" HeaderText="Name" /><asp:BoundField DataField="Ward" HeaderText="Ward" /><asp:CheckBoxField DataField="IsActive" HeaderText="Active" /><asp:TemplateField HeaderText="Actions"><ItemTemplate><div class="actions"><asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditMarket" CommandArgument='<%# Eval("MarketId") %>' ToolTip="Edit market" aria-label="Edit market"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg></asp:LinkButton><asp:LinkButton runat="server" CssClass="icon-action delete-action" Visible='<%# Security.CurrentRole()=="SuperAdmin" %>' CommandName="DeleteMarket" CommandArgument='<%# Eval("MarketId") %>' ToolTip="Delete market" aria-label="Delete market" OnClientClick="return confirm('Delete this market?');"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z"/></svg></asp:LinkButton></div></ItemTemplate></asp:TemplateField></Columns>
        </asp:GridView></div>
    </asp:Panel>
    <asp:Panel runat="server" ID="pnlOtaGaleFee" Visible="false" CssClass="card">
        <h2>OTA/Gale Parvana Fee</h2>
        <p class="muted">Applied to every OTA/Gale receipt, regardless of employee or market.</p>
        <div class="field fee-field">
            <label>Parvana Fee (INR)</label>
            <asp:TextBox runat="server" ID="txtOtaGaleFee" CssClass="input" TextMode="Number" min="0" step="0.01" />
        </div>
        <asp:Button runat="server" ID="btnSaveOtaGaleFee" CssClass="button" Text="Save Fee" OnClick="btnSaveOtaGaleFee_Click" />
        <div class="fee-history">
            <h3>Fee Change History</h3>
            <div class="table-wrap">
                <asp:GridView runat="server" ID="gvOtaGaleFeeHistory" AutoGenerateColumns="false" EmptyDataText="No fee changes have been recorded yet.">
                    <Columns>
                        <asp:BoundField DataField="SerialNumber" HeaderText="Sr. No." />
                        <asp:BoundField DataField="ChangedAt" HeaderText="Changed At (UTC)" DataFormatString="{0:dd-MM-yyyy HH:mm}" />
                        <asp:BoundField DataField="PreviousFeeAmount" HeaderText="Previous Amount (INR)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="NewFeeAmount" HeaderText="New Amount (INR)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="ChangedByName" HeaderText="Changed By" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </asp:Panel>
    <asp:Panel runat="server" ID="pnlTypes" Visible="false" CssClass="card">
        <h2>Receipt Types</h2>
        <div class="grid">
            <div class="field"><label>Type Name</label><asp:TextBox runat="server" ID="txtTypeName" CssClass="input" /></div>
            <div class="field"><label>Fixed Base Amount</label><asp:TextBox runat="server" ID="txtFixedBase" CssClass="input" /></div>
            <div class="field"><label>Fixed CGST Amount</label><asp:TextBox runat="server" ID="txtFixedCgst" CssClass="input" /></div>
            <div class="field"><label>Fixed SGST Amount</label><asp:TextBox runat="server" ID="txtFixedSgst" CssClass="input" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfTypeId" />
        <asp:Button runat="server" ID="btnSaveType" CssClass="button" Text="Save Receipt Type" OnClick="btnSaveType_Click" />
        <asp:GridView runat="server" ID="gvTypes" AutoGenerateColumns="false" CssClass="table-wrap" OnRowCommand="gvTypes_RowCommand"><Columns><asp:BoundField DataField="TypeName" HeaderText="Type" /><asp:BoundField DataField="FixedBaseAmount" HeaderText="Base" DataFormatString="{0:N2}" /><asp:BoundField DataField="FixedCGSTAmount" HeaderText="CGST" DataFormatString="{0:N2}" /><asp:BoundField DataField="FixedSGSTAmount" HeaderText="SGST" DataFormatString="{0:N2}" /><asp:TemplateField HeaderText="Actions"><ItemTemplate><asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditType" CommandArgument='<%# Eval("ReceiptTypeId") %>' ToolTip="Edit receipt type" aria-label="Edit receipt type"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg></asp:LinkButton></ItemTemplate></asp:TemplateField></Columns></asp:GridView>
    </asp:Panel>
    <asp:Panel runat="server" ID="pnlGst" Visible="false" CssClass="card">
        <h2>GST Configuration</h2>
        <div class="grid">
            <div class="field"><label>Market (blank = global)</label><asp:DropDownList runat="server" ID="ddlGstMarket" CssClass="select" /></div>
            <div class="field"><label>CGST %</label><asp:TextBox runat="server" ID="txtCgst" CssClass="input" /></div>
            <div class="field"><label>SGST %</label><asp:TextBox runat="server" ID="txtSgst" CssClass="input" /></div>
            <div class="field"><label>Parvana Fee</label><asp:TextBox runat="server" ID="txtParvana" CssClass="input" /></div>
            <div class="field"><label>Effective From</label><asp:TextBox runat="server" ID="txtEffective" CssClass="input" TextMode="Date" /></div>
        </div>
        <asp:Button runat="server" ID="btnSaveGst" CssClass="button" Text="Save GST Configuration" OnClick="btnSaveGst_Click" />
        <asp:GridView runat="server" ID="gvGst" AutoGenerateColumns="false" CssClass="table-wrap"><Columns><asp:BoundField DataField="MarketName" HeaderText="Market" /><asp:BoundField DataField="CGSTPercent" HeaderText="CGST %" /><asp:BoundField DataField="SGSTPercent" HeaderText="SGST %" /><asp:BoundField DataField="ParvanaFeeAmount" HeaderText="Fee" DataFormatString="{0:N2}" /><asp:BoundField DataField="EffectiveFrom" HeaderText="From" DataFormatString="{0:dd-MM-yyyy}" /></Columns></asp:GridView>
    </asp:Panel>
    <asp:Panel runat="server" ID="pnlEmployees" Visible="false" CssClass="card">
        <h2>Employees and Market Officers</h2>
        <div class="grid">
            <div class="field"><label>Mobile Number</label><asp:TextBox runat="server" ID="txtEmployeeMobile" CssClass="input" MaxLength="10" /></div>
            <div class="field"><label>Full Name</label><asp:TextBox runat="server" ID="txtEmployeeName" CssClass="input" /></div>
            <div class="field"><label>Email</label><asp:TextBox runat="server" ID="txtEmployeeEmail" CssClass="input" /></div>
            <div class="field"><label>Role</label><asp:DropDownList runat="server" ID="ddlEmployeeRole" CssClass="select" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfEmployeeId" />
        <asp:Button runat="server" ID="btnSaveEmployee" CssClass="button" Text="Save Employee" OnClick="btnSaveEmployee_Click" />
        <asp:GridView runat="server" ID="gvEmployees" AutoGenerateColumns="false" CssClass="table-wrap" OnRowCommand="gvEmployees_RowCommand"><Columns><asp:BoundField DataField="FullName" HeaderText="Name" /><asp:BoundField DataField="MobileNumber" HeaderText="Mobile" /><asp:BoundField DataField="RoleName" HeaderText="Role" /><asp:CheckBoxField DataField="IsActive" HeaderText="Active" /><asp:TemplateField HeaderText="Actions"><ItemTemplate><asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditEmployee" CommandArgument='<%# Eval("UserId") %>' ToolTip="Edit employee" aria-label="Edit employee"><svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg></asp:LinkButton></ItemTemplate></asp:TemplateField></Columns></asp:GridView>
    </asp:Panel>
</asp:Content>
