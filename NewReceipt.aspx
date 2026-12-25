<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="NewReceipt.aspx.cs" Inherits="MandaiSystem.NewReceipt" %>
<asp:Content ID="HeadContent1" ContentPlaceHolderID="HeadContent" runat="server">
    <script src="https://checkout.razorpay.com/v1/checkout.js"></script>
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New Receipt</h1>
    <p class="muted">Entering a PTN loads its imported Market-2 details and configured rates. GALE/OTA base amounts can be adjusted for the applicable circumstances.</p>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <asp:Panel runat="server" ID="pnlForm" CssClass="card">
        <div class="receipt-ptn-row">
            <asp:Panel runat="server" ID="pnlCustomerIdentity" CssClass="field receipt-ptn-top">
                <asp:Label runat="server" ID="lblPtnField" AssociatedControlID="txtCustomerPtn" Text="PTN Number" />
                <asp:TextBox runat="server" ID="txtCustomerPtn" CssClass="input" MaxLength="30"
                    AutoPostBack="true" OnTextChanged="txtCustomerPtn_TextChanged" />
            </asp:Panel>
            <asp:Panel runat="server" ID="pnlRecordType" Visible="false" CssClass="field receipt-source-record">
                <label>Detected Record Type</label>
                <strong><asp:Literal runat="server" ID="ltRecordType" /></strong>
                <div class="receipt-source-details"><asp:Literal runat="server" ID="ltRecordSheet" Mode="PassThrough" /></div>
            </asp:Panel>
        </div>
        <div class="grid">
            <asp:Panel runat="server" ID="pnlMarketField" CssClass="field"><asp:Label runat="server" ID="lblMarketField" AssociatedControlID="ddlMarket" Text="Market Name" /><asp:DropDownList runat="server" ID="ddlMarket" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlMarket_SelectedIndexChanged" /></asp:Panel>
            <asp:Panel runat="server" ID="pnlTypeField" CssClass="field"><asp:Label runat="server" ID="lblTypeField" AssociatedControlID="ddlType" Text="Receipt Type" /><asp:DropDownList runat="server" ID="ddlType" CssClass="select" AutoPostBack="true" OnSelectedIndexChanged="ddlType_SelectedIndexChanged" /></asp:Panel>
            <asp:Panel runat="server" ID="pnlPethField" CssClass="field"><asp:Label runat="server" ID="lblPethField" AssociatedControlID="ddlPeth" Text="Peth (Marathi / English)" /><asp:DropDownList runat="server" ID="ddlPeth" CssClass="select" required="required" /></asp:Panel>
            <div class="field">
                <label for="pethSearch">Find Peth</label>
                <input type="search" id="pethSearch" class="input" placeholder="Marathi or English name" />
            </div>
            <asp:Panel runat="server" ID="pnlZoneField" CssClass="field"><asp:Label runat="server" ID="lblZoneField" AssociatedControlID="ddlZone" Text="Zone (optional)" /><asp:DropDownList runat="server" ID="ddlZone" CssClass="select" /></asp:Panel>
        </div>
        <div class="grid">
            <asp:Panel runat="server" ID="pnlGaleNumber" CssClass="field">
                <label>Gale Number (where mapped)</label>
                <asp:TextBox runat="server" ID="txtGaleNumber" CssClass="input" ReadOnly="true" />
            </asp:Panel>
            <asp:Panel runat="server" ID="pnlProperty" CssClass="field">
                <asp:Label runat="server" ID="lblPropertyLabel" AssociatedControlID="txtProperty" Text="Property / Source Number" />
                <asp:TextBox runat="server" ID="txtProperty" CssClass="input" MaxLength="30" />
            </asp:Panel>
            <asp:Panel runat="server" ID="pnlMobileField" CssClass="field"><asp:Label runat="server" ID="lblMobileField" AssociatedControlID="txtMobile" Text="Customer Mobile Number" /><asp:TextBox runat="server" ID="txtMobile" CssClass="input" MaxLength="10" /></asp:Panel>
            <asp:Panel runat="server" ID="pnlCustomerField" CssClass="field"><asp:Label runat="server" ID="lblCustomerField" AssociatedControlID="txtCustomer" Text="Customer Name" /><asp:TextBox runat="server" ID="txtCustomer" CssClass="input" /></asp:Panel>
            <asp:Panel runat="server" ID="pnlCustomerBusinessType" CssClass="field">
                <asp:Label runat="server" ID="lblBusinessTypeField" AssociatedControlID="txtCustomerBusinessType" Text="Business Type" />
                <asp:TextBox runat="server" ID="txtCustomerBusinessType" CssClass="input" ReadOnly="true" />
            </asp:Panel>
            <div class="field"><label>Employee</label><asp:TextBox runat="server" ID="txtEmployee" CssClass="input" ReadOnly="true" /></div>
        </div>
        <asp:Panel runat="server" ID="pnlFeri" Visible="false" CssClass="card receipt-details-section">
            <h2>Feri Parvana Details</h2>
            <div class="grid">
                <asp:Panel runat="server" ID="pnlAddressField" CssClass="field"><asp:Label runat="server" ID="lblAddressField" AssociatedControlID="txtAddress" Text="Applicant Address" /><asp:TextBox runat="server" ID="txtAddress" CssClass="textarea" TextMode="MultiLine" /></asp:Panel>
                <div class="field"><label>Business Type</label><asp:TextBox runat="server" ID="txtBusinessType" CssClass="input" /></div>
                <div class="field">
                    <label>Date From</label>
                    <asp:TextBox runat="server" ID="txtDateFrom" CssClass="input" TextMode="Date" AutoPostBack="true" OnTextChanged="txtDateFrom_TextChanged" />
                </div>
                <div class="field"><label>Annual Validity / Date To</label><asp:TextBox runat="server" ID="txtDateTo" CssClass="input" TextMode="Date" ReadOnly="true" /></div>
                <div class="field"><label>Particulars</label><asp:TextBox runat="server" ID="txtParticulars" CssClass="input" Text="Feri Parvana Fee" /></div>
            </div>
        </asp:Panel>
        <asp:Panel runat="server" ID="pnlPaymentModeField" CssClass="field receipt-payment-field">
            <asp:Label runat="server" ID="lblPaymentModeField" AssociatedControlID="ddlPaymentMode" Text="Payment Mode" />
            <asp:DropDownList runat="server" ID="ddlPaymentMode" CssClass="select">
                <asp:ListItem Text="Cash" Value="Cash" />
                <asp:ListItem Text="Razorpay (Card / UPI / Netbanking)" Value="Razorpay" />
            </asp:DropDownList>
        </asp:Panel>
        <div class="card receipt-financial-summary" aria-live="polite">
            <h2>Rate Calculation &amp; Payment Summary</h2>
            <div class="receipt-financial-subsection">
                <h3>Rate &amp; Tax Breakdown</h3>
                <table id="rateBreakdownTable" class="receipt-rate-table" hidden="hidden">
                    <thead>
                        <tr><th scope="col">Particulars</th><th scope="col">Amount</th></tr>
                    </thead>
                    <tbody>
                        <tr>
                            <th scope="row"><asp:Label runat="server" ID="lblBaseAmount" AssociatedControlID="txtBaseAmount" Text="Base / Rent Amount (adjustable)" /></th>
                            <td><div class="receipt-money-cell"><span aria-hidden="true">&#8377;</span><asp:TextBox runat="server" ID="txtBaseAmount" CssClass="input" inputmode="decimal" required="required" /></div></td>
                        </tr>
                        <asp:Literal runat="server" ID="ltBreakdown" Mode="PassThrough" />
                    </tbody>
                </table>
                <p id="rateBreakdownEmpty" class="receipt-rate-empty">Rate details will appear after a market, PTN, and receipt type are selected.</p>
            </div>
            <div class="receipt-financial-subsection">
                <h3>Previous Balance</h3>
                <div class="receipt-previous-summary">
                    <div><span>Previous Amount</span><strong>&#8377;<asp:Literal runat="server" ID="ltPreviousAmount" Text="0.00" /></strong></div>
                    <div><span>Previous Amount Paid</span><strong>&#8377;<asp:Literal runat="server" ID="ltPreviousAmountPaid" Text="0.00" /></strong></div>
                    <div><span>Previous Outstanding Balance</span><strong>&#8377;<asp:Literal runat="server" ID="ltPreviousOutstanding" Text="0.00" /></strong></div>
                </div>
                <details class="receipt-payment-history">
                    <summary>Previous Payment History</summary>
                    <%= RenderPreviousPaymentHistory() %>
                </details>
            </div>
            <div class="receipt-financial-subsection">
                <h3>Final Payment Calculation</h3>
                <p class="receipt-calculation-note">Current Amount from the rate calculation above + Previous Outstanding Balance = Total Amount Payable.</p>
                <div class="receipt-payment-collection">
                    <div class="receipt-financial-total"><span>Total Amount Payable</span><strong>&#8377;<span id="totalPayableSummary"><asp:Literal runat="server" ID="ltTotalPayable" Text="0.00" /></span></strong></div>
                    <div class="receipt-payment-entry">
                        <label for="amountReceivedInput">Amount Received</label>
                        <input type="number" id="amountReceivedInput" name="amountReceived"
                            class="input" min="0.01" step="0.01" inputmode="decimal" required="required"
                            value="<%= System.Web.HttpUtility.HtmlAttributeEncode(DisplayedAmountReceived()) %>" />
                        <button type="button" id="setFullPayment" class="button secondary">Use full payable amount</button>
                    </div>
                    <div class="receipt-remaining-amount" aria-live="polite">
                        <span>Remaining Amount</span>
                        <strong>&#8377;<span id="remainingAmountSummary">0.00</span></strong>
                    </div>
                </div>
                <div class="receipt-payment-feedback">
                    <div class="receipt-payment-status-row">
                        <span>Payment status</span>
                        <strong id="paymentStatusSummary" class="receipt-payment-status" data-status="unpaid" aria-live="polite">Unpaid</strong>
                    </div>
                    <div class="receipt-payment-progress" role="progressbar" aria-label="Payment progress"
                        aria-valuemin="0" aria-valuemax="100" aria-valuenow="0" aria-valuetext="Unpaid">
                        <span id="paymentProgressBar"></span>
                    </div>
                </div>
            </div>
            <asp:Literal runat="server" ID="ltCurrentAmount" Text="0.00" Visible="false" />
        </div>
        <div class="receipt-submit-row"><asp:Button runat="server" ID="btnCreate" CssClass="button" Text="Make Payment" OnClick="btnCreate_Click" /></div>
    </asp:Panel>
    <asp:HiddenField runat="server" ID="hdnRazorpayPaymentId" />
    <asp:HiddenField runat="server" ID="hdnRazorpaySignature" />
    <asp:HiddenField runat="server" ID="hdnRazorpayOrderId" />
    <asp:HiddenField runat="server" ID="hdnRazorpayCancelled" />
    <asp:HiddenField runat="server" ID="hfCustomerId" />
    <asp:HiddenField runat="server" ID="hfPropertyId" />
    <asp:HiddenField runat="server" ID="hfPreviousOutstanding" Value="0" />
    <asp:Button runat="server" ID="btnVerifyRazorpay" CssClass="postback-trigger" UseSubmitBehavior="false" CausesValidation="false" OnClick="btnVerifyRazorpay_Click" />
    <asp:Button runat="server" ID="btnCancelRazorpay" CssClass="postback-trigger" UseSubmitBehavior="false" CausesValidation="false" OnClick="btnCancelRazorpay_Click" />
    <asp:Panel runat="server" ID="pnlResult" Visible="false" CssClass="card print-receipt">
        <div class="receipt-verification-qr"><asp:Literal runat="server" ID="ltVerificationQr" /></div>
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
            var pethSearch = document.getElementById('pethSearch');
            var pethSelect = document.getElementById('<%= ddlPeth.ClientID %>');
            if (pethSearch && pethSelect) {
                var pethOptions = Array.prototype.slice.call(pethSelect.options);
                pethSearch.addEventListener('input', function () {
                    var query = (pethSearch.value || '').trim().toLocaleLowerCase();
                    pethOptions.forEach(function (option, index) {
                        if (index === 0) {
                            option.hidden = false;
                            return;
                        }
                        option.hidden = query.length > 0 &&
                            option.text.toLocaleLowerCase().indexOf(query) === -1;
                    });
                });
            }

            var previousOutstanding = document.getElementById('<%= hfPreviousOutstanding.ClientID %>');
            var currentAmountSummary = document.getElementById('currentAmountSummary');
            var totalPayableSummary = document.getElementById('totalPayableSummary');
            var paymentAmountInput = document.getElementById('amountReceivedInput');
            var remainingAmountSummary = document.getElementById('remainingAmountSummary');
            var fullPaymentButton = document.getElementById('setFullPayment');
            var paymentStatusSummary = document.getElementById('paymentStatusSummary');
            var paymentProgress = document.querySelector('.receipt-payment-progress');
            var paymentProgressBar = document.getElementById('paymentProgressBar');
            var rateBreakdownTable = document.getElementById('rateBreakdownTable');
            var rateBreakdownEmpty = document.getElementById('rateBreakdownEmpty');

            function setAmount(name, value) {
                var target = rateBreakdownTable &&
                    rateBreakdownTable.querySelector('[data-breakdown-value="' + name + '"]');
                if (target) target.textContent = value;
            }

            function setRateBreakdownVisible(visible) {
                if (rateBreakdownTable) rateBreakdownTable.hidden = !visible;
                if (rateBreakdownEmpty) rateBreakdownEmpty.hidden = visible;
            }

            function formatAmount(value) {
                return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            }

            function updatePaymentSummary() {
                var payable = Number((totalPayableSummary && totalPayableSummary.textContent || '0').replace(/,/g, ''));
                if (!isFinite(payable) || payable < 0) payable = 0;
                var receivedText = paymentAmountInput ? paymentAmountInput.value : '';
                var received = Number((receivedText || '0').replace(/,/g, ''));
                if (!isFinite(received)) received = 0;
                if (remainingAmountSummary) remainingAmountSummary.textContent = formatAmount(payable - received);
                var status = 'Unpaid';
                var statusKey = 'unpaid';
                if (receivedText && received < 0) {
                    status = 'Invalid amount';
                    statusKey = 'invalid';
                } else if (received > payable) {
                    status = 'Amount exceeds payable';
                    statusKey = 'invalid';
                } else if (received > 0 && payable > 0 && received >= payable) {
                    status = 'Fully Paid';
                    statusKey = 'paid';
                } else if (received > 0) {
                    status = 'Partially Paid';
                    statusKey = 'partial';
                }
                if (paymentStatusSummary) {
                    paymentStatusSummary.textContent = status;
                    paymentStatusSummary.setAttribute('data-status', statusKey);
                }
                var progressPercent = payable > 0
                    ? Math.min(Math.max(received, 0), payable) / payable * 100
                    : 0;
                if (paymentProgressBar) paymentProgressBar.style.width = progressPercent + '%';
                if (paymentProgress) {
                    paymentProgress.setAttribute('aria-valuenow', String(Math.round(progressPercent)));
                    paymentProgress.setAttribute('aria-valuetext',
                        formatAmount(Math.min(Math.max(received, 0), payable)) + ' of ' + formatAmount(payable) + ' rupees');
                }
                if (paymentAmountInput) {
                    paymentAmountInput.max = payable.toFixed(2);
                    paymentAmountInput.setCustomValidity(
                        receivedText && received > payable ? 'Amount received cannot exceed the total payable amount.' : '');
                }
                if (fullPaymentButton) fullPaymentButton.disabled = payable <= 0;
            }

            if (paymentAmountInput) paymentAmountInput.addEventListener('input', updatePaymentSummary);
            if (fullPaymentButton) {
                fullPaymentButton.addEventListener('click', function () {
                    if (!totalPayableSummary || !paymentAmountInput) return;
                    paymentAmountInput.value = totalPayableSummary.textContent.replace(/,/g, '').trim();
                    updatePaymentSummary();
                });
            }

            var amountInput = document.getElementById('<%= txtBaseAmount.ClientID %>');
            var calculation = rateBreakdownTable &&
                rateBreakdownTable.querySelector('[data-calculation-mode]');
            if (!amountInput || !calculation) {
                setRateBreakdownVisible(false);
                updatePaymentSummary();
                return;
            }

            function updateFinancialSummary(currentAmount) {
                var previous = Number((previousOutstanding && previousOutstanding.value || '0').replace(/,/g, ''));
                if (!isFinite(previous) || previous < 0) previous = 0;
                if (currentAmountSummary) currentAmountSummary.textContent = formatAmount(currentAmount);
                if (totalPayableSummary) totalPayableSummary.textContent = formatAmount(previous + currentAmount);
                updatePaymentSummary();
            }

            function updateBreakdown() {
                var baseAmount = Number((amountInput.value || '').replace(/,/g, ''));
                if (!isFinite(baseAmount) || baseAmount <= 0) {
                    setAmount('cgst', '');
                    setAmount('sgst', '');
                    setAmount('fee', '');
                    setAmount('total', '');
                    setRateBreakdownVisible(false);
                    updateFinancialSummary(0);
                    return;
                }

                setRateBreakdownVisible(true);
                var fixed = calculation.getAttribute('data-calculation-mode') === 'fixed';
                var cgst = fixed
                    ? Number(calculation.getAttribute('data-fixed-cgst'))
                    : Math.round(baseAmount * Number(calculation.getAttribute('data-cgst-rate')) / 100);
                var sgst = fixed
                    ? Number(calculation.getAttribute('data-fixed-sgst'))
                    : Math.round(baseAmount * Number(calculation.getAttribute('data-sgst-rate')) / 100);
                var fee = Number(calculation.getAttribute('data-fee'));

                setAmount('cgst', formatAmount(cgst));
                setAmount('sgst', formatAmount(sgst));
                setAmount('fee', formatAmount(fee));
                var currentAmount = baseAmount + cgst + sgst + fee;
                setAmount('total', formatAmount(currentAmount));
                updateFinancialSummary(currentAmount);
            }

            amountInput.addEventListener('input', updateBreakdown);
            var initialBaseAmount = Number((amountInput.value || '').replace(/,/g, ''));
            if (isFinite(initialBaseAmount) && initialBaseAmount > 0)
                amountInput.value = formatAmount(initialBaseAmount);
            updateBreakdown();
        })();
    </script>
</asp:Content>
