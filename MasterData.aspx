<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="MasterData.aspx.cs" Inherits="MandaiSystem.MasterData" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Peth and Customer Master</h1>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card toolbar">
        <asp:DropDownList runat="server" ID="ddlSection" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlSection_SelectedIndexChanged">
            <asp:ListItem Text="Peth Master" Value="Peth" />
            <asp:ListItem Text="Gale Customer Master" Value="Gale" />
            <asp:ListItem Text="Ota Customer Master" Value="Ota" />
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
        <asp:GridView runat="server" ID="gvPeth" AllowPaging="true" PageSize="20" AutoGenerateColumns="false"
            CssClass="table-wrap" OnPageIndexChanging="gvPeth_PageIndexChanging" OnRowCommand="gvPeth_RowCommand">
            <Columns>
                <asp:BoundField DataField="ExternalPethId" HeaderText="ID" />
                <asp:BoundField DataField="PethNameMr" HeaderText="Peth (Marathi)" />
                <asp:BoundField DataField="PethNameEn" HeaderText="Peth (English)" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="EditPeth" CommandArgument='<%# Eval("PethId") %>' CssClass="icon-action" Text="Edit" />
                        <asp:LinkButton runat="server" CommandName="TogglePeth" CommandArgument='<%# Eval("PethId") %>' CssClass="icon-action" Text='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate" : "Activate" %>' />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>

    <asp:Panel runat="server" ID="pnlCustomers" Visible="false" CssClass="card">
        <h2><asp:Literal runat="server" ID="ltCustomerTitle" Text="Gale Customer Master" /></h2>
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
        <asp:Button runat="server" ID="btnSearchCustomer" CssClass="button secondary" Text="Search" OnClick="btnSearchCustomer_Click" />
        <asp:GridView runat="server" ID="gvCustomers" AllowPaging="true" PageSize="20" AutoGenerateColumns="false"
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
                        <asp:LinkButton runat="server" CommandName="EditCustomer" CommandArgument='<%# Eval("CustomerMasterId") %>' CssClass="icon-action" Text="Edit" />
                        <asp:LinkButton runat="server" CommandName="ToggleCustomer" CommandArgument='<%# Eval("CustomerMasterId") %>' CssClass="icon-action" Text='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate" : "Activate" %>' />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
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
        <asp:GridView runat="server" ID="gvZones" AutoGenerateColumns="false" CssClass="table-wrap" OnRowCommand="gvZones_RowCommand">
            <Columns>
                <asp:BoundField DataField="ZoneCode" HeaderText="Code" />
                <asp:BoundField DataField="ZoneName" HeaderText="Zone" />
                <asp:BoundField DataField="ZoneNameMr" HeaderText="Zone (Marathi)" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="EditZone" CommandArgument='<%# Eval("ZoneId") %>' CssClass="icon-action" Text="Edit" />
                        <asp:LinkButton runat="server" CommandName="ToggleZone" CommandArgument='<%# Eval("ZoneId") %>' CssClass="icon-action" Text='<%# Convert.ToBoolean(Eval("IsActive")) ? "Deactivate" : "Activate" %>' />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
