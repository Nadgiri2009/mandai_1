<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="NewReceipt.aspx.cs" Inherits="MandaiSystem.NewReceipt" %>
<asp:Content ID="HeadContent1" ContentPlaceHolderID="HeadContent" runat="server">
    <script src="https://checkout.razorpay.com/v1/checkout.js"></script>
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New Receipt</h1>
    <p class="muted">Market, GST rate, and rate card are looked up from configured master data.</p>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <asp:Panel runat="server" ID="pnlForm" CssClass="card">
        <div class="grid">
            <div class="field"><label>Employee Name</label><asp:TextBox runat="server" ID="txtEmployee" CssClass="input" ReadOnly="true" /></div>
            <div class="field"><label>Market</label><asp:DropDownList runat="server" ID="ddlMarket" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlMarket_SelectedIndexChanged" /></div>
            <div class="field"><label>Receipt Type</label><asp:DropDownList runat="server" ID="ddlType" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlType_SelectedIndexChanged" /></div>
            <asp:Panel runat="server" ID="pnlProperty" CssClass="field">
                <label><asp:Literal runat="server" ID="ltPropertyLabel" Text="OTA/Gale No." /></label>
                <asp:TextBox runat="server" ID="txtProperty" CssClass="input" />
            </asp:Panel>
            <div class="field"><label>Customer Mobile Number</label><asp:TextBox runat="server" ID="txtMobile" CssClass="input" MaxLength="10" /></div>
            <div class="field"><label>Customer Name</label><asp:TextBox runat="server" ID="txtCustomer" CssClass="input" /></div>
        </div>
        <div class="receipt-amount-row">
            <div class="field receipt-base-field"><label>Base Amount</label><asp:TextBox runat="server" ID="txtBaseAmount" CssClass="input" /></div>
            <asp:Literal runat="server" ID="ltBreakdown" Mode="PassThrough" />
        </div>
        <asp:Panel runat="server" ID="pnlFeri" Visible="false" CssClass="card receipt-details-section">
            <h2>Feri Parvana Details</h2>
            <div class="grid">
                <div class="field"><label>Applicant Address</label><asp:TextBox runat="server" ID="txtAddress" CssClass="textarea" TextMode="MultiLine" /></div>
                <div class="field"><label>Business Type</label><asp:TextBox runat="server" ID="txtBusinessType" CssClass="input" /></div>
                <div class="field">
                    <label>Date From</label>
                    <asp:TextBox runat="server" ID="txtDateFrom" CssClass="input" TextMode="Date" AutoPostBack="true" OnTextChanged="txtDateFrom_TextChanged" />
                </div>
                <div class="field"><label>Annual Validity / Date To</label><asp:TextBox runat="server" ID="txtDateTo" CssClass="input" TextMode="Date" ReadOnly="true" /></div>
                <div class="field"><label>Particulars</label><asp:TextBox runat="server" ID="txtParticulars" CssClass="input" Text="Feri Parvana Fee" /></div>
            </div>
        </asp:Panel>
        <div class="field" style="max-width:320px;margin-top:12px">
            <label>Payment Mode</label>
            <asp:DropDownList runat="server" ID="ddlPaymentMode" CssClass="select">
                <asp:ListItem Text="Cash" Value="Cash" />
                <asp:ListItem Text="Razorpay (Card / UPI / Netbanking)" Value="Razorpay" />
            </asp:DropDownList>
        </div>
        <div style="margin-top:16px"><asp:Button runat="server" ID="btnCreate" CssClass="button" Text="Generate Receipt" OnClick="btnCreate_Click" /></div>
    </asp:Panel>
    <asp:HiddenField runat="server" ID="hdnRazorpayPaymentId" />
    <asp:HiddenField runat="server" ID="hdnRazorpaySignature" />
    <asp:HiddenField runat="server" ID="hdnRazorpayOrderId" />
    <asp:HiddenField runat="server" ID="hdnRazorpayCancelled" />
    <asp:Button runat="server" ID="btnVerifyRazorpay" CssClass="postback-trigger" UseSubmitBehavior="false" CausesValidation="false" OnClick="btnVerifyRazorpay_Click" />
    <asp:Button runat="server" ID="btnCancelRazorpay" CssClass="postback-trigger" UseSubmitBehavior="false" CausesValidation="false" OnClick="btnCancelRazorpay_Click" />
    <asp:Panel runat="server" ID="pnlResult" Visible="false" CssClass="card print-receipt">
        <h2>Receipt Generated</h2>
        <p class="receipt-number"><span>Receipt No.</span><strong><asp:Literal runat="server" ID="ltReceiptNumber" /></strong></p>
        <asp:Literal runat="server" ID="ltResultDetails" />
        <div class="receipt-actions">
            <button type="button" class="icon-action" onclick="window.print()" title="Print receipt" aria-label="Print receipt">
                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 9V2h12v7H6zm10-2V4H8v3h8zM6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2v4H6v-4zm2 2h8v-5H8v5zm11-6a1 1 0 1 0 0-2 1 1 0 0 0 0 2z"/></svg>
            </button>
            <asp:HyperLink runat="server" ID="hlDownloadPdf" CssClass="icon-action" Visible="false" ToolTip="Download receipt PDF" aria-label="Download receipt PDF">
                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M6 2h9l5 5v15H6a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2zm8 2v4h4l-4-4zM7 13h10v2H7v-2zm0 4h10v2H7v-2zm-1-8v2h12V9H6z"/></svg>
            </asp:HyperLink>
            <asp:LinkButton runat="server" ID="btnNew" CssClass="icon-action" OnClick="btnNew_Click" ToolTip="Create new receipt" aria-label="Create new receipt">
                <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M19 13h-6v6h-2v-6H5v-2h6V5h2v6h6v2z"/></svg>
            </asp:LinkButton>
        </div>
    </asp:Panel>
    <script type="text/javascript">
        (function () {
            var amountInput = document.getElementById('<%= txtBaseAmount.ClientID %>');
            var amountRow = document.querySelector('.receipt-amount-row');
            var calculation = amountRow && amountRow.querySelector('[data-calculation-mode]');
            if (!amountInput || !amountRow || !calculation) return;

            function setAmount(name, value) {
                var target = amountRow.querySelector('[data-breakdown-value="' + name + '"]');
                if (target) target.textContent = value;
            }

            function formatAmount(value) {
                return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            }

            function updateBreakdown() {
                var baseAmount = Number((amountInput.value || '').replace(/,/g, ''));
                if (!isFinite(baseAmount) || baseAmount <= 0) {
                    setAmount('cgst', '-');
                    setAmount('sgst', '-');
                    setAmount('fee', '-');
                    setAmount('total', '-');
                    return;
                }

                var fixed = calculation.getAttribute('data-calculation-mode') === 'fixed';
                var cgst = fixed
                    ? Number(calculation.getAttribute('data-fixed-cgst'))
                    : Math.round(baseAmount * Number(calculation.getAttribute('data-cgst-rate'))) / 100;
                var sgst = fixed
                    ? Number(calculation.getAttribute('data-fixed-sgst'))
                    : Math.round(baseAmount * Number(calculation.getAttribute('data-sgst-rate'))) / 100;
                var fee = Number(calculation.getAttribute('data-fee'));

                setAmount('cgst', formatAmount(cgst));
                setAmount('sgst', formatAmount(sgst));
                setAmount('fee', formatAmount(fee));
                setAmount('total', formatAmount(baseAmount + cgst + sgst + fee));
            }

            amountInput.addEventListener('input', updateBreakdown);
            updateBreakdown();
        })();
    </script>
</asp:Content>
