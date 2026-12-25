<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="ReceiptFieldConfiguration.aspx.cs" Inherits="MandaiSystem.ReceiptFieldConfigurationPage" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Receipt Field Configuration</h1>
    <p class="muted">Configure predefined receipt fields only. System-required receipt fields stay visible and mandatory; changes apply on each user's next request.</p>
    <asp:Label runat="server" ID="lblMessage" />
    <section class="card">
        <div class="table-wrap">
            <asp:GridView runat="server" ID="gvFields" AutoGenerateColumns="false" DataKeyNames="FieldKey" OnRowDataBound="gvFields_RowDataBound">
                <Columns>
                    <asp:BoundField DataField="FieldKey" HeaderText="Field" />
                    <asp:TemplateField HeaderText="Label">
                        <ItemTemplate><asp:TextBox runat="server" ID="txtLabel" CssClass="input" Text='<%# Bind("FieldLabel") %>' MaxLength="120" /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Type">
                        <ItemTemplate><asp:DropDownList runat="server" ID="ddlFieldType" CssClass="select" /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Visible">
                        <ItemTemplate><asp:CheckBox runat="server" ID="chkVisible" Checked='<%# Bind("IsVisible") %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Required">
                        <ItemTemplate><asp:CheckBox runat="server" ID="chkRequired" Checked='<%# Bind("IsRequired") %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Order">
                        <ItemTemplate><asp:TextBox runat="server" ID="txtOrder" CssClass="input" Text='<%# Bind("DisplayOrder") %>' TextMode="Number" min="1" max="999" /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Show when">
                        <ItemTemplate><asp:DropDownList runat="server" ID="ddlCondition" CssClass="select" /></ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate>No receipt fields are configured.</EmptyDataTemplate>
            </asp:GridView>
        </div>
        <asp:Button runat="server" ID="btnSave" CssClass="button" Text="Save Field Configuration" OnClick="btnSave_Click" />
    </section>
</asp:Content>
