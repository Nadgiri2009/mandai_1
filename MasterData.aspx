<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="MasterData.aspx.cs" Inherits="MandaiSystem.MasterData" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Peth and Customer Master</h1>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card toolbar">
        <asp:DropDownList runat="server" ID="ddlSection" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlSection_SelectedIndexChanged">
            <asp:ListItem Text="Peth Master" Value="Peth" />
            <asp:ListItem Text="Gale Customer Master" Value="Gale" />
            <asp:ListItem Text="Ota Customer Master" Value="Ota" />
            <asp:ListItem Text="Market-2 Workbook Data" Value="Market2" />
            <asp:ListItem Text="Zone Master" Value="Zone" />
        </asp:DropDownList>
    </div>

    <asp:Panel runat="server" ID="pnlPeth" CssClass="card">
        <h2>Peth Master</h2>
        <asp:FileUpload runat="server" ID="fuPeth" accept=".xlsx" />
        <asp:Button runat="server" ID="btnPreviewPeth" CssClass="button" Text="Preview Peth Excel" OnClick="btnPreviewPeth_Click" />
        <asp:Button runat="server" ID="btnImportInitialPeth" CssClass="button secondary" Text="Import supplied Peth.xlsx" OnClick="btnImportInitialPeth_Click" />
        <asp:Button runat="server" ID="btnExportPeth" CssClass="button secondary" Text="Export Excel" OnClick="btnExportPeth_Click" />
        <asp:Label runat="server" ID="lblPethPreview" CssClass="success" />
        <asp:GridView runat="server" ID="gvPethPreview" AutoGenerateColumns="false" CssClass="table-wrap">
            <Columns>
                <asp:BoundField DataField="ExcelRow" HeaderText="Row" />
                <asp:BoundField DataField="ExternalId" HeaderText="ID" />
                <asp:BoundField DataField="MarathiName" HeaderText="Marathi Name" />
                <asp:BoundField DataField="EnglishName" HeaderText="English Name" />
                <asp:CheckBoxField DataField="Valid" HeaderText="Valid" />
                <asp:CheckBoxField DataField="Duplicate" HeaderText="Review" />
                <asp:BoundField DataField="Warnings" HeaderText="Review notes" />
                <asp:BoundField DataField="Errors" HeaderText="Validation" />
            </Columns>
        </asp:GridView>
        <asp:Button runat="server" ID="btnCommitPeth" CssClass="button" Text="Confirm Peth Import" Visible="false" OnClick="btnCommitPeth_Click" />
        <asp:Button runat="server" ID="btnCancelPeth" CssClass="button secondary" Text="Cancel" Visible="false" OnClick="btnCancelPeth_Click" />

        <h3>Add or Edit Peth</h3>
        <div class="grid">
            <div class="field"><label>Source ID</label><asp:TextBox runat="server" ID="txtPethId" CssClass="input" /></div>
            <div class="field"><label>Marathi Name</label><asp:TextBox runat="server" ID="txtPethMr" CssClass="input" /></div>
            <div class="field"><label>English Name</label><asp:TextBox runat="server" ID="txtPethEn" CssClass="input" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfPethId" />
        <asp:Button runat="server" ID="btnSavePeth" CssClass="button" Text="Save Peth" OnClick="btnSavePeth_Click" />
        <asp:TextBox runat="server" ID="txtPethSearch" CssClass="input" Placeholder="Search Marathi or English name" />
        <asp:DropDownList runat="server" ID="ddlPethStatus" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlPethStatus_SelectedIndexChanged">
            <asp:ListItem Text="All" Value="All" />
            <asp:ListItem Text="Active" Value="Active" />
            <asp:ListItem Text="Inactive" Value="Inactive" />
        </asp:DropDownList>
        <asp:Button runat="server" ID="btnSearchPeth" CssClass="button secondary" Text="Search" OnClick="btnSearchPeth_Click" />
        <asp:Label runat="server" ID="lblPethPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvPeth" AllowPaging="true" PageSize="10" AutoGenerateColumns="false"
            CssClass="table-wrap" OnPageIndexChanging="gvPeth_PageIndexChanging" OnRowCommand="gvPeth_RowCommand">
            <Columns>
                <asp:BoundField DataField="ExternalPethId" HeaderText="ID" />
                <asp:BoundField DataField="PethNameMr" HeaderText="Peth (Marathi)" />
                <asp:BoundField DataField="PethNameEn" HeaderText="Peth (English)" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <div class="actions">
                            <asp:LinkButton runat="server" CommandName="EditPeth" CommandArgument='<%# Eval("PethId") %>'
                                CssClass="icon-action" ToolTip="Edit Peth" aria-label="Edit Peth">
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                            </asp:LinkButton>
                            <asp:LinkButton runat="server" CommandName="TogglePeth" CommandArgument='<%# Eval("PethId") %>'
                                CssClass="icon-action" ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate Peth" : "Activate Peth" %>'
                                aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate Peth" : "Activate Peth" %>'
                                OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this Peth?\");" : "" %>'>
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                            </asp:LinkButton>
                        </div>
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No Peth records match this search.</EmptyDataTemplate>
        </asp:GridView>
    </asp:Panel>

    <asp:Panel runat="server" ID="pnlCustomers" Visible="false" CssClass="card">
        <h2><asp:Literal runat="server" ID="ltCustomerTitle" Text="Gale Customer Master" /></h2>
        <asp:Panel runat="server" ID="pnlGalePropertyAdmin" Visible="false" CssClass="gale-property-admin">
            <h3>Gale / Property Information</h3>
            <p class="muted">Search a Gale property by number or its linked PTN. Owner information is kept on the market-specific property record and does not change older receipts.</p>
            <div class="toolbar">
                <div class="field">
                    <asp:Label runat="server" AssociatedControlID="ddlGalePropertyMarket" Text="Market" />
                    <asp:DropDownList runat="server" ID="ddlGalePropertyMarket" CssClass="select" />
                </div>
                <div class="field">
                    <asp:Label runat="server" AssociatedControlID="txtGalePropertySearch" Text="Gale No or linked PTN" />
                    <asp:TextBox runat="server" ID="txtGalePropertySearch" CssClass="input" MaxLength="50" />
                </div>
                <asp:Button runat="server" ID="btnFindGaleProperty" CssClass="button secondary" Text="Find property" OnClick="btnFindGaleProperty_Click" />
            </div>
            <asp:GridView runat="server" ID="gvGaleProperties" AutoGenerateColumns="false" CssClass="table-wrap"
                OnRowCommand="gvGaleProperties_RowCommand">
                <Columns>
                    <asp:BoundField DataField="OtaGaleNo" HeaderText="Gale No" />
                    <asp:BoundField DataField="PTNNumber" HeaderText="PTN" />
                    <asp:BoundField DataField="FullName" HeaderText="Linked customer" />
                    <asp:TemplateField HeaderText="Action">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CommandName="SelectGaleProperty"
                                CommandArgument='<%# Eval("PropertyId") %>' CssClass="button secondary">Edit property</asp:LinkButton>
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate>No Gale properties match the selected market and search.</EmptyDataTemplate>
            </asp:GridView>
            <asp:HiddenField runat="server" ID="hfGalePropertyId" />
            <div class="grid">
                <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleLocation" Text="Gale Location" /><asp:TextBox runat="server" ID="txtGaleLocation" CssClass="input" MaxLength="200" /></div>
                <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleOwner" Text="Gale Owner" /><asp:TextBox runat="server" ID="txtGaleOwner" CssClass="input" MaxLength="150" /></div>
                <div class="field"><asp:Label runat="server" AssociatedControlID="txtOwnerMobileNumber" Text="Mobile Number" /><asp:TextBox runat="server" ID="txtOwnerMobileNumber" CssClass="input" MaxLength="10" inputmode="numeric" /></div>
                <div class="field"><asp:Label runat="server" AssociatedControlID="ddlGaleGSTRegistered" Text="GST Registered" />
                    <asp:DropDownList runat="server" ID="ddlGaleGSTRegistered" ClientIDMode="Static" CssClass="select">
                        <asp:ListItem Text="Not recorded" Value="" />
                        <asp:ListItem Text="Yes" Value="Yes" />
                        <asp:ListItem Text="No" Value="No" />
                    </asp:DropDownList>
                </div>
                <div class="field" id="galeGstinField"><asp:Label runat="server" AssociatedControlID="txtGaleGSTIN" Text="GSTIN" /><asp:TextBox runat="server" ID="txtGaleGSTIN" ClientIDMode="Static" CssClass="input" MaxLength="15" /></div>
                <div class="field"><asp:Label runat="server" AssociatedControlID="ddlGaleRentType" Text="Rent Type" />
                    <asp:DropDownList runat="server" ID="ddlGaleRentType" CssClass="select">
                        <asp:ListItem Text="Not recorded" Value="" />
                        <asp:ListItem Text="Monthly" Value="Monthly" />
                        <asp:ListItem Text="Yearly" Value="Yearly" />
                    </asp:DropDownList>
                </div>
                <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleRentAmount" Text="Monthly / Yearly Rent" /><asp:TextBox runat="server" ID="txtGaleRentAmount" CssClass="input" TextMode="Number" min="0" step="0.01" inputmode="decimal" /></div>
                <div class="field wide"><asp:Label runat="server" AssociatedControlID="txtGaleOwnerAddress" Text="Address" /><asp:TextBox runat="server" ID="txtGaleOwnerAddress" CssClass="textarea" TextMode="MultiLine" MaxLength="500" /></div>
                <asp:Panel runat="server" ID="pnlGaleSensitiveDetails" CssClass="grid wide" Visible="false">
                    <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleAccountHolder" Text="Account Holder Name" /><asp:TextBox runat="server" ID="txtGaleAccountHolder" CssClass="input" MaxLength="150" /></div>
                    <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleBankAccount" Text="Bank Account Number" /><asp:TextBox runat="server" ID="txtGaleBankAccount" CssClass="input" MaxLength="18" inputmode="numeric" autocomplete="off" /></div>
                    <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleIFSC" Text="IFSC Code" /><asp:TextBox runat="server" ID="txtGaleIFSC" CssClass="input" MaxLength="11" autocapitalize="characters" /></div>
                    <div class="field"><asp:Label runat="server" AssociatedControlID="txtGaleBranch" Text="Branch" /><asp:TextBox runat="server" ID="txtGaleBranch" CssClass="input" MaxLength="150" /></div>
                    <div class="field wide"><asp:Label runat="server" AssociatedControlID="txtGaleOwnerPermanentLocation" Text="Gale Owner Permanent Location" /><asp:TextBox runat="server" ID="txtGaleOwnerPermanentLocation" CssClass="textarea" TextMode="MultiLine" MaxLength="500" /></div>
                </asp:Panel>
            </div>
            <asp:Button runat="server" ID="btnSaveGaleProperty" CssClass="button" Text="Save Gale property information" OnClick="btnSaveGaleProperty_Click" />
            <asp:Button runat="server" ID="btnClearGaleProperty" CssClass="button secondary" Text="Clear form" OnClick="btnClearGaleProperty_Click" CausesValidation="false" />
        </asp:Panel>
        <asp:FileUpload runat="server" ID="fuCustomer" accept=".xlsx" />
        <asp:Button runat="server" ID="btnPreviewCustomer" CssClass="button" Text="Preview Excel" OnClick="btnPreviewCustomer_Click" />
        <asp:Button runat="server" ID="btnImportInitialCustomer" CssClass="button secondary" Text="Import supplied workbook" OnClick="btnImportInitialCustomer_Click" />
        <asp:Button runat="server" ID="btnExportCustomer" CssClass="button secondary" Text="Export Excel" OnClick="btnExportCustomer_Click" />
        <asp:Label runat="server" ID="lblCustomerPreview" CssClass="success" />
        <asp:GridView runat="server" ID="gvCustomerPreview" AutoGenerateColumns="false" CssClass="table-wrap">
            <Columns>
                <asp:BoundField DataField="ExcelRow" HeaderText="Row" />
                <asp:BoundField DataField="SourceType" HeaderText="Source" />
                <asp:BoundField DataField="GaleOtaNumber" HeaderText="Gala/Ota Number" />
                <asp:BoundField DataField="PTNNumber" HeaderText="PTN Number" />
                <asp:BoundField DataField="FirstNameMr" HeaderText="First" />
                <asp:BoundField DataField="MiddleNameMr" HeaderText="Middle" />
                <asp:BoundField DataField="LastNameMr" HeaderText="Last" />
                <asp:BoundField DataField="BusinessType" HeaderText="Business" />
                <asp:CheckBoxField DataField="Valid" HeaderText="Valid" />
                <asp:CheckBoxField DataField="Duplicate" HeaderText="Review" />
                <asp:BoundField DataField="Warnings" HeaderText="Review notes" />
                <asp:BoundField DataField="Errors" HeaderText="Validation" />
            </Columns>
        </asp:GridView>
        <asp:Button runat="server" ID="btnCommitCustomer" CssClass="button" Text="Confirm Customer Import" Visible="false" OnClick="btnCommitCustomer_Click" />
        <asp:Button runat="server" ID="btnCancelCustomer" CssClass="button secondary" Text="Cancel" Visible="false" OnClick="btnCancelCustomer_Click" />

        <h3>Add or Edit Customer</h3>
        <div class="grid">
            <asp:Panel runat="server" ID="pnlCustomerOtaNumber" CssClass="field">
                <label>Gala_Ote_Number</label><asp:TextBox runat="server" ID="txtCustomerGalaNo" CssClass="input" />
            </asp:Panel>
            <div class="field"><label>PTN Number</label><asp:TextBox runat="server" ID="txtCustomerPtn" CssClass="input" /></div>
            <div class="field"><label>First Name (Marathi)</label><asp:TextBox runat="server" ID="txtCustomerFirst" CssClass="input" /></div>
            <div class="field"><label>Middle Name (Marathi)</label><asp:TextBox runat="server" ID="txtCustomerMiddle" CssClass="input" /></div>
            <div class="field"><label>Last Name (Marathi)</label><asp:TextBox runat="server" ID="txtCustomerLast" CssClass="input" /></div>
            <div class="field"><label>Business Type</label><asp:TextBox runat="server" ID="txtCustomerBusiness" CssClass="input" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfCustomerId" />
        <asp:Button runat="server" ID="btnSaveCustomer" CssClass="button" Text="Save Customer" OnClick="btnSaveCustomer_Click" />
        <asp:TextBox runat="server" ID="txtCustomerSearch" CssClass="input" Placeholder="Search PTN or Gala/Ota number" />
        <asp:DropDownList runat="server" ID="ddlCustomerStatus" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlCustomerStatus_SelectedIndexChanged">
            <asp:ListItem Text="All statuses" Value="All" />
            <asp:ListItem Text="Active" Value="Active" />
            <asp:ListItem Text="Inactive" Value="Inactive" />
        </asp:DropDownList>
        <asp:Button runat="server" ID="btnSearchCustomer" CssClass="button secondary" Text="Search" OnClick="btnSearchCustomer_Click" />
        <asp:Label runat="server" ID="lblCustomerPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvCustomers" AllowPaging="true" PageSize="10" AutoGenerateColumns="false"
            CssClass="table-wrap" OnPageIndexChanging="gvCustomers_PageIndexChanging" OnRowCommand="gvCustomers_RowCommand">
            <Columns>
                <asp:BoundField DataField="SourceType" HeaderText="Source" />
                <asp:BoundField DataField="GaleOtaNumber" HeaderText="Ota identification number (blank for Gale)" />
                <asp:BoundField DataField="PTNNumber" HeaderText="PTN" />
                <asp:BoundField DataField="FirstNameMr" HeaderText="First" />
                <asp:BoundField DataField="MiddleNameMr" HeaderText="Middle" />
                <asp:BoundField DataField="LastNameMr" HeaderText="Last" />
                <asp:BoundField DataField="BusinessType" HeaderText="Business" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <div class="actions">
                            <asp:LinkButton runat="server" CommandName="EditCustomer" CommandArgument='<%# Eval("CustomerMasterId") %>'
                                CssClass="icon-action" ToolTip="Edit customer" aria-label="Edit customer">
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                            </asp:LinkButton>
                            <asp:LinkButton runat="server" CommandName="ToggleCustomer" CommandArgument='<%# Eval("CustomerMasterId") %>'
                                CssClass="icon-action" ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate customer" : "Activate customer" %>'
                                aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate customer" : "Activate customer" %>'
                                OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this customer?\");" : "" %>'>
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                            </asp:LinkButton>
                        </div>
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No customer records match this search.</EmptyDataTemplate>
        </asp:GridView>
    </asp:Panel>

    <asp:Panel runat="server" ID="pnlMarket2" Visible="false" CssClass="card">
        <h2>Market-2 Workbook Data</h2>
        <p class="muted">
            Upload the Market-2 workbook to store its typed records. On New Receipt, entering a PTN
            preloads the matching current rent, GST rates, and Parvana fee; administrators can adjust
            the suggested base amount for the specific circumstances.
        </p>
        <asp:FileUpload runat="server" ID="fuMarket2" accept=".xlsx" />
        <asp:Button runat="server" ID="btnPreviewMarket2" CssClass="button" Text="Preview Market-2 Excel" OnClick="btnPreviewMarket2_Click" />
        <asp:Label runat="server" ID="lblMarket2Preview" CssClass="success" />
        <asp:GridView runat="server" ID="gvMarket2Preview" AutoGenerateColumns="false" CssClass="table-wrap">
            <Columns>
                <asp:BoundField DataField="SourceSheet" HeaderText="Sheet" />
                <asp:BoundField DataField="ExcelRow" HeaderText="Excel Row" />
                <asp:BoundField DataField="RecordKind" HeaderText="Record Type" />
                <asp:BoundField DataField="MandaiCode" HeaderText="Mandai Code" />
                <asp:BoundField DataField="GalaOteNumber" HeaderText="Gala/Ota Number" />
                <asp:BoundField DataField="PTNNumber" HeaderText="PTN" />
                <asp:BoundField DataField="FirstNameMr" HeaderText="First Name (Marathi)" />
                <asp:BoundField DataField="CurrentTotal" HeaderText="Current Total" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="PreviousTotal" HeaderText="Previous Total" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="MandaiMatchStatus" HeaderText="Mandai Match" />
                <asp:BoundField DataField="MatchedFirstNameMr" HeaderText="Matched Mandai First Name" />
                <asp:BoundField DataField="Warnings" HeaderText="Review notes" />
            </Columns>
            <EmptyDataTemplate>No data rows found in the workbook.</EmptyDataTemplate>
        </asp:GridView>
        <asp:Button runat="server" ID="btnCommitMarket2" CssClass="button" Text="Confirm Market-2 Import" Visible="false" OnClick="btnCommitMarket2_Click" />
        <asp:Button runat="server" ID="btnCancelMarket2" CssClass="button secondary" Text="Cancel" Visible="false" OnClick="btnCancelMarket2_Click" />

        <h3>Current backend records</h3>
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtMarket2Search" CssClass="input" Placeholder="Search PTN, market code, number, or name" />
            <asp:Button runat="server" ID="btnSearchMarket2" CssClass="button secondary" Text="Search" OnClick="btnSearchMarket2_Click" />
            <asp:Button runat="server" ID="btnExportMarket2" CssClass="button secondary" Text="Export all imported data" OnClick="btnExportMarket2_Click" />
        </div>
        <asp:Label runat="server" ID="lblMarket2PageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvMarket2Records" AllowPaging="true" PageSize="10" AutoGenerateColumns="false"
            CssClass="table-wrap" OnPageIndexChanging="gvMarket2Records_PageIndexChanging">
            <Columns>
                <asp:BoundField DataField="SourceSheet" HeaderText="Sheet" />
                <asp:BoundField DataField="ExcelRowNumber" HeaderText="Excel Row" />
                <asp:BoundField DataField="RecordKind" HeaderText="Source" />
                <asp:BoundField DataField="MandaiCode" HeaderText="Mandai Code" />
                <asp:BoundField DataField="GalaOteNumber" HeaderText="Gala/Ota Number" />
                <asp:BoundField DataField="PTNNumber" HeaderText="PTN" />
                <asp:BoundField DataField="FirstNameMr" HeaderText="First Name (Marathi)" />
                <asp:BoundField DataField="BusinessType" HeaderText="Business Type" />
                <asp:BoundField DataField="MandaiMatchStatus" HeaderText="Mandai Match" />
                <asp:BoundField DataField="MatchedFirstNameMr" HeaderText="Matched Mandai First Name" />
                <asp:BoundField DataField="MatchedBusinessType" HeaderText="Matched Mandai Business" />
                <asp:BoundField DataField="PreviousTotal" HeaderText="Previous Total" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="CurrentTotal" HeaderText="Current Total" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="GalaArea" HeaderText="Area" DataFormatString="{0:N2}" />
            </Columns>
            <EmptyDataTemplate>No Market-2 records have been imported.</EmptyDataTemplate>
        </asp:GridView>
    </asp:Panel>

    <asp:Panel runat="server" ID="pnlZones" Visible="false" CssClass="card">
        <h2>Zone Master</h2>
        <div class="grid">
            <div class="field"><label>Zone Code</label><asp:TextBox runat="server" ID="txtZoneCode" CssClass="input" /></div>
            <div class="field"><label>Zone Name</label><asp:TextBox runat="server" ID="txtZoneName" CssClass="input" /></div>
            <div class="field"><label>Zone Name (Marathi)</label><asp:TextBox runat="server" ID="txtZoneMr" CssClass="input" /></div>
        </div>
        <asp:HiddenField runat="server" ID="hfZoneId" />
        <asp:Button runat="server" ID="btnSaveZone" CssClass="button" Text="Save Zone" OnClick="btnSaveZone_Click" />
        <div class="toolbar">
            <asp:TextBox runat="server" ID="txtZoneSearch" CssClass="input" Placeholder="Search zone code or name" />
            <asp:Button runat="server" ID="btnSearchZone" CssClass="button secondary" Text="Search" OnClick="btnSearchZone_Click" />
        </div>
        <asp:Label runat="server" ID="lblZonePageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvZones" AllowPaging="true" PageSize="10" AutoGenerateColumns="false"
            CssClass="table-wrap" OnPageIndexChanging="gvZones_PageIndexChanging" OnRowCommand="gvZones_RowCommand">
            <Columns>
                <asp:BoundField DataField="ZoneCode" HeaderText="Code" />
                <asp:BoundField DataField="ZoneName" HeaderText="Zone" />
                <asp:BoundField DataField="ZoneNameMr" HeaderText="Zone (Marathi)" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <div class="actions">
                            <asp:LinkButton runat="server" CommandName="EditZone" CommandArgument='<%# Eval("ZoneId") %>'
                                CssClass="icon-action" ToolTip="Edit zone" aria-label="Edit zone">
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zm17.71-10.04a1 1 0 0 0 0-1.42l-2.5-2.5a1 1 0 0 0-1.42 0l-1.83 1.83 3.75 3.75 2-1.66z"/></svg>
                            </asp:LinkButton>
                            <asp:LinkButton runat="server" CommandName="ToggleZone" CommandArgument='<%# Eval("ZoneId") %>'
                                CssClass="icon-action" ToolTip='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate zone" : "Activate zone" %>'
                                aria-label='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate zone" : "Activate zone" %>'
                                OnClientClick='<%# Convert.ToBoolean(Eval("IsActive")) ? "return confirm(\"Deactivate this zone?\");" : "" %>'>
                                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 2a8 8 0 1 1 0 16 8 8 0 0 1 0-16zm-1 3h2v5h-2zm0 7h2v2h-2z"/></svg>
                            </asp:LinkButton>
                        </div>
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
            <PagerSettings Mode="NextPrevious" PreviousPageText="Previous" NextPageText="Next" />
            <EmptyDataTemplate>No zones are configured.</EmptyDataTemplate>
        </asp:GridView>
    </asp:Panel>
    <script type="text/javascript">
        (function () {
            var registered = document.getElementById('ddlGaleGSTRegistered');
            var gstin = document.getElementById('galeGstinField');
            function updateGstinVisibility() {
                if (registered && gstin) {
                    gstin.hidden = registered.value !== 'Yes';
                    if (registered.value === 'No') {
                        var gstinInput = document.getElementById('txtGaleGSTIN');
                        if (gstinInput) gstinInput.value = '';
                    }
                }
            }
            if (registered) {
                registered.addEventListener('change', updateGstinVisibility);
                updateGstinVisibility();
            }
        })();
    </script>
</asp:Content>
