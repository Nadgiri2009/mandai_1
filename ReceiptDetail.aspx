<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="ReceiptDetail.aspx.cs" Inherits="MandaiSystem.ReceiptDetail" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="receipt-shell">
        <div class="receipt-paper print-receipt">
            <div class="receipt-verification-qr"><asp:Literal runat="server" ID="ltVerificationQr" /></div>
            <header class="receipt-header">
                <h1>Mandai Receipt</h1>
                <p>Official payment receipt</p>
                <div class="receipt-number">
                    <span>Receipt No.</span>
                    <strong><asp:Literal runat="server" ID="ltNumber" /></strong>
                </div>
            </header>
        <asp:Literal runat="server" ID="ltDetails" />
        </div>
        <div class="receipt-actions no-print">
            <asp:HyperLink runat="server" ID="hlDownloadPdf" CssClass="button secondary" Text="Download PDF" />
            <asp:Button runat="server" ID="btnPrint" CssClass="button" Text="Print" OnClientClick="window.print();return false;" />
            <asp:Button runat="server" ID="btnVoid" CssClass="button secondary" Text="Void Receipt" OnClick="btnVoid_Click" />
        </div>
    </div>
</asp:Content>
