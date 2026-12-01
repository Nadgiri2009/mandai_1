<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="ReceiptDetail.aspx.cs" Inherits="MandaiSystem.ReceiptDetail" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card print-receipt">
        <h1><asp:Literal runat="server" ID="ltNumber" /></h1>
        <asp:Literal runat="server" ID="ltDetails" />
    </div>
    <asp:HyperLink runat="server" ID="hlDownloadPdf" CssClass="button secondary" Text="Download PDF" />
    <asp:Button runat="server" ID="btnPrint" CssClass="button" Text="Print" OnClientClick="window.print();return false;" />
    <asp:Button runat="server" ID="btnVoid" CssClass="button secondary" Text="Void Receipt" OnClick="btnVoid_Click" />
</asp:Content>
