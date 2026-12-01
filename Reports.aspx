<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Reports.aspx.cs" Inherits="MandaiSystem.Reports" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Reports</h1>
    <div class="card toolbar">
        <div class="field"><label>From</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>To</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Group by</label><asp:DropDownList runat="server" ID="ddlGroup" CssClass="select"><asp:ListItem Text="Date" Value="date" /><asp:ListItem Text="Employee" Value="employee" /><asp:ListItem Text="Market" Value="market" /></asp:DropDownList></div>
        <asp:Button runat="server" ID="btnRun" CssClass="button" Text="Run Report" OnClick="btnRun_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap">
        <h2>Collection Summary</h2>
        <asp:GridView runat="server" ID="gvCollection" AutoGenerateColumns="false"><Columns><asp:BoundField DataField="SummaryKey" HeaderText="Summary" /><asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" /><asp:BoundField DataField="ReceiptCount" HeaderText="Count" /></Columns></asp:GridView>
    </div>
    <div class="card table-wrap">
        <h2>GST Summary</h2>
        <asp:GridView runat="server" ID="gvGst" AutoGenerateColumns="false"><Columns><asp:BoundField DataField="BaseAmount" HeaderText="Base" DataFormatString="{0:N2}" /><asp:BoundField DataField="CGSTAmount" HeaderText="CGST" DataFormatString="{0:N2}" /><asp:BoundField DataField="SGSTAmount" HeaderText="SGST" DataFormatString="{0:N2}" /><asp:BoundField DataField="ParvanaAmount" HeaderText="Parvana" DataFormatString="{0:N2}" /></Columns></asp:GridView>
    </div>
</asp:Content>
