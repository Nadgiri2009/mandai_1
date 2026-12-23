<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReceiptVerification.aspx.cs" Inherits="MandaiSystem.ReceiptVerification" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Mandai Receipt Verification</title>
    <link href="Styles/site.css" rel="stylesheet" />
    <style>
        .verification-page { max-width: 720px; margin: 8vh auto; padding: 24px; }
        .verification-card { padding: 28px; border: 1px solid #e2e8f0; border-radius: 10px; background: #fff; }
        .verification-card h1 { margin-top: 0; }
        .verification-grid { display: grid; grid-template-columns: repeat(auto-fit,minmax(220px,1fr)); gap: 16px; }
        .verification-field span,.verification-field strong { display: block; }
        .verification-field span { color: #64748b; font-size: 13px; }
        .verification-field strong { margin-top: 4px; overflow-wrap: anywhere; }
        .verification-status { margin-top: 20px; padding: 14px; border-radius: 6px; background: #f1f5f9; }
        .verification-error { color: #9f1239; }
        @media print { body { background: #fff; } .verification-page { margin: 0; padding: 0; } }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <main class="verification-page">
            <section class="verification-card">
                <h1>Mandai receipt verification</h1>
                <asp:Panel runat="server" ID="pnlError" CssClass="verification-error">
                    <p><asp:Literal runat="server" ID="ltError" /></p>
                </asp:Panel>
                <asp:Panel runat="server" ID="pnlReceipt" Visible="false">
                    <p>Receipt details and payment status are read from Mandai records.</p>
                    <div class="verification-grid">
                        <div class="verification-field"><span>Receipt number</span><strong><asp:Literal runat="server" ID="ltReceiptNumber" /></strong></div>
                        <div class="verification-field"><span>Date</span><strong><asp:Literal runat="server" ID="ltDate" /></strong></div>
                        <div class="verification-field"><span>Receipt type</span><strong><asp:Literal runat="server" ID="ltType" /></strong></div>
                        <div class="verification-field"><span>Customer identification</span><strong><asp:Literal runat="server" ID="ltCustomerIdentification" /></strong></div>
                        <div class="verification-field"><span>PTN number</span><strong><asp:Literal runat="server" ID="ltPtnNumber" /></strong></div>
                        <div class="verification-field"><span>Total payable</span><strong><asp:Literal runat="server" ID="ltTotalPayable" /></strong></div>
                        <div class="verification-field"><span>Amount paid</span><strong><asp:Literal runat="server" ID="ltAmountPaid" /></strong></div>
                        <div class="verification-field"><span>Outstanding balance</span><strong><asp:Literal runat="server" ID="ltOutstanding" /></strong></div>
                    </div>
                    <p class="verification-status">Server-verified payment status: <strong><asp:Literal runat="server" ID="ltStatus" /></strong></p>
                </asp:Panel>
            </section>
        </main>
    </form>
</body>
</html>
