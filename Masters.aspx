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
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtMarketSearch" CssClass="input" Placeholder="Search markets" />
            <asp:Button runat="server" ID="btnSearchMarkets" CssClass="button secondary" Text="Search" OnClick="btnSearchMarkets_Click" />
        </div>
        <asp:Label runat="server" ID="lblMarketsPageInfo" CssClass="muted" />
        <div class="table-wrap master-table-wrap">
            <asp:GridView runat="server" ID="gvMarkets" AllowPaging="true" PageSize="10" AutoGenerateColumns="false" OnPageIndexChanging="gvMarkets_PageIndexChanging" OnRowCommand="gvMarkets_RowCommand">
                <Columns>
                    <asp:BoundField DataField="MarketId" HeaderText="ID" />
                    <asp:BoundField DataField="MarketCode" HeaderText="Code" />
                    <asp:BoundField DataField="MarketName" HeaderText="Name" />
                    <asp:BoundField DataField="MarketNameMr" HeaderText="Name (Marathi)" />
                    <asp:BoundField DataField="Ward" HeaderText="Ward" />
                    <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                    <asp:TemplateField HeaderText="Actions"><ItemTemplate><div class="actions">
                        <asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditMarket" CommandArgument='<%# Eval("MarketId") %>' ToolTip="Edit market" aria-label="Edit market">
                            <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                        </asp:LinkButton>
                        <asp:LinkButton runat="server" CssClass="icon-action" CommandName="ToggleMarket" CommandArgument='<%# Eval("MarketId") %>'
                            ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate market" : "Activate market" %>'
                            aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate market" : "Activate market" %>'
                            OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this market?\");" : "" %>'>
                            <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                        </asp:LinkButton>
                        <asp:LinkButton runat="server" CssClass="icon-action delete-action" Visible='<%# Security.CurrentRole()=="SuperAdmin" %>' CommandName="DeleteMarket" CommandArgument='<%# Eval("MarketId") %>' ToolTip="Delete market" aria-label="Delete market" OnClientClick="return confirm('Delete this market?');">
                            <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z"/></svg>
                        </asp:LinkButton>
                    </div></ItemTemplate></asp:TemplateField>
                </Columns>
                <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
                <EmptyDataTemplate>No markets match this search.</EmptyDataTemplate>
            </asp:GridView>
        </div>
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
                <asp:GridView runat="server" ID="gvOtaGaleFeeHistory" AllowPaging="true" PageSize="10" AutoGenerateColumns="false" OnPageIndexChanging="gvOtaGaleFeeHistory_PageIndexChanging" EmptyDataText="No fee changes have been recorded yet.">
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
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtTypeSearch" CssClass="input" Placeholder="Search receipt types" />
            <asp:Button runat="server" ID="btnSearchTypes" CssClass="button secondary" Text="Search" OnClick="btnSearchTypes_Click" />
        </div>
        <asp:Label runat="server" ID="lblTypesPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvTypes" AllowPaging="true" PageSize="10" AutoGenerateColumns="false" CssClass="table-wrap" OnPageIndexChanging="gvTypes_PageIndexChanging" OnRowCommand="gvTypes_RowCommand">
            <Columns>
                <asp:BoundField DataField="ReceiptTypeId" HeaderText="ID" />
                <asp:BoundField DataField="TypeName" HeaderText="Type" />
                <asp:BoundField DataField="FixedBaseAmount" HeaderText="Base" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="FixedCGSTAmount" HeaderText="CGST" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="FixedSGSTAmount" HeaderText="SGST" DataFormatString="{0:N2}" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions"><ItemTemplate><div class="actions">
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditType" CommandArgument='<%# Eval("ReceiptTypeId") %>' ToolTip="Edit receipt type" aria-label="Edit receipt type">
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                    </asp:LinkButton>
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="ToggleType" CommandArgument='<%# Eval("ReceiptTypeId") %>'
                        ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate receipt type" : "Activate receipt type" %>'
                        aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate receipt type" : "Activate receipt type" %>'
                        OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this receipt type?\");" : "" %>'>
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                    </asp:LinkButton>
                </div></ItemTemplate></asp:TemplateField>
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No receipt types match this search.</EmptyDataTemplate>
        </asp:GridView>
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
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtGstSearch" CssClass="input" Placeholder="Search market" />
            <asp:Button runat="server" ID="btnSearchGst" CssClass="button secondary" Text="Search" OnClick="btnSearchGst_Click" />
        </div>
        <asp:Label runat="server" ID="lblGstPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvGst" AllowPaging="true" PageSize="10" AutoGenerateColumns="false" CssClass="table-wrap" OnPageIndexChanging="gvGst_PageIndexChanging">
            <Columns>
                <asp:BoundField DataField="MarketName" HeaderText="Market" />
                <asp:BoundField DataField="CGSTPercent" HeaderText="CGST %" />
                <asp:BoundField DataField="SGSTPercent" HeaderText="SGST %" />
                <asp:BoundField DataField="ParvanaFeeAmount" HeaderText="Fee" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="EffectiveFrom" HeaderText="From" DataFormatString="{0:dd-MM-yyyy}" />
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No GST configurations match this search.</EmptyDataTemplate>
        </asp:GridView>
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
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtEmployeeSearch" CssClass="input" Placeholder="Search name, mobile or role" />
            <asp:Button runat="server" ID="btnSearchEmployees" CssClass="button secondary" Text="Search" OnClick="btnSearchEmployees_Click" />
        </div>
        <asp:Label runat="server" ID="lblEmployeesPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvEmployees" AllowPaging="true" PageSize="10" AutoGenerateColumns="false" CssClass="table-wrap" OnPageIndexChanging="gvEmployees_PageIndexChanging" OnRowCommand="gvEmployees_RowCommand">
            <Columns>
                <asp:BoundField DataField="UserId" HeaderText="ID" />
                <asp:BoundField DataField="FullName" HeaderText="Name" />
                <asp:BoundField DataField="MobileNumber" HeaderText="Mobile" />
                <asp:BoundField DataField="RoleName" HeaderText="Role" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions"><ItemTemplate><div class="actions">
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="EditEmployee" CommandArgument='<%# Eval("UserId") %>' ToolTip="Edit employee" aria-label="Edit employee">
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                    </asp:LinkButton>
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="ToggleEmployee" CommandArgument='<%# Eval("UserId") %>'
                        Visible='<%# Security.CurrentRole()=="SuperAdmin" || (Convert.ToString(Eval("RoleName"))!="SuperAdmin" && Convert.ToInt32(Eval("UserId"))!=Security.CurrentUserId()) %>'
                        ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate employee" : "Activate employee" %>'
                        aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate employee" : "Activate employee" %>'
                        OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this employee?\");" : "" %>'>
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                    </asp:LinkButton>
                </div></ItemTemplate></asp:TemplateField>
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No employees match this search.</EmptyDataTemplate>
        </asp:GridView>
        <section class="fee-history">
            <h3>Employee and Market Officer Assignments</h3>
            <p class="muted">Receipt access is limited to the markets assigned here. Revoke an assignment to remove it without deleting its history.</p>
            <div class="grid">
                <div class="field"><label>Employee / Market Officer</label><asp:DropDownList runat="server" ID="ddlAssignmentEmployee" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlAssignmentEmployee_SelectedIndexChanged" /></div>
                <div class="field"><label>Market</label><asp:DropDownList runat="server" ID="ddlAssignmentMarket" CssClass="select" /></div>
                <div class="field"><label>Assigned From</label><asp:TextBox runat="server" ID="txtAssignmentFrom" CssClass="input" TextMode="Date" /></div>
                <div class="field"><label>Assigned To (optional)</label><asp:TextBox runat="server" ID="txtAssignmentTo" CssClass="input" TextMode="Date" /></div>
            </div>
            <asp:Button runat="server" ID="btnAssignMarket" CssClass="button" Text="Assign Market" OnClick="btnAssignMarket_Click" />
            <div class="table-wrap">
                <asp:GridView runat="server" ID="gvAssignments" AutoGenerateColumns="false" OnRowCommand="gvAssignments_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="MarketName" HeaderText="Market" />
                        <asp:BoundField DataField="AssignedFrom" HeaderText="From" DataFormatString="{0:dd-MM-yyyy}" />
                        <asp:BoundField DataField="AssignedTo" HeaderText="To" DataFormatString="{0:dd-MM-yyyy}" />
                        <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                        <asp:TemplateField HeaderText="Actions"><ItemTemplate>
                            <asp:LinkButton runat="server" CommandName="RevokeAssignment" CommandArgument='<%# Eval("Id") %>'
                                Text="Revoke" Visible='<%# Convert.ToBoolean(Eval("IsActive")) %>'
                                OnClientClick="return confirm('Revoke this market assignment?');" />
                        </ItemTemplate></asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>No market assignments are recorded for this user.</EmptyDataTemplate>
                </asp:GridView>
            </div>
        </section>
    </asp:Panel>
</asp:Content>
