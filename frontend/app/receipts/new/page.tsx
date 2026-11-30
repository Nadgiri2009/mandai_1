"use client";

import { useEffect, useRef, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";
import { openPrintWindow } from "@/lib/print";
import ReceiptPrintView, { FullReceipt } from "@/components/ReceiptPrintView";
import { useAuth } from "@/lib/auth";

interface Market { marketId: number; marketName: string; marketCode: string; }
interface ReceiptType { receiptTypeId: number; typeName: string; }

interface ReceiptResult {
  receiptId: number;
  receiptNumber: string;
  status: string;
  baseAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  parvanaFeeAmount: number;
  totalAmount: number;
  amountInWords: string;
  paymentUrl?: string;
}

export default function NewReceiptPage() {
  const [markets, setMarkets] = useState<Market[]>([]);
  const [receiptTypes, setReceiptTypes] = useState<ReceiptType[]>([]);
  const [marketsLoading, setMarketsLoading] = useState(true);
  const [receiptTypesLoading, setReceiptTypesLoading] = useState(true);

  const [marketId, setMarketId] = useState<number | "">("");
  const [receiptTypeId, setReceiptTypeId] = useState<number | "">("");
  const { user } = useAuth();
  const [customerMobile, setCustomerMobile] = useState("");
  const [customerName, setCustomerName] = useState("");
  const [employeeName, setEmployeeName] = useState("");
  const [propertyNumber, setPropertyNumber] = useState("");
  const [options, setOptions] = useState<string[]>([]);
  const [optionsLoading, setOptionsLoading] = useState(false);
  const [baseAmount, setBaseAmount] = useState("");
  const [overrideReason, setOverrideReason] = useState("");
  const [suggestedAmount, setSuggestedAmount] = useState<number | null>(null);
  const [amountBreakdown, setAmountBreakdown] = useState<{ base: number; cgst: number; sgst: number; parvanaFee: number; total: number } | null>(null);
  const [amountBreakdownLoading, setAmountBreakdownLoading] = useState(false);
  const [paymentMode, setPaymentMode] = useState("Cash");
  const [applicantAddress, setApplicantAddress] = useState("");
  const [businessType, setBusinessType] = useState("");
  const [dateFrom, setDateFrom] = useState("");
  const [particulars, setParticulars] = useState("Feri Parvana Fee");

  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<ReceiptResult | null>(null);
  const [fullReceipt, setFullReceipt] = useState<FullReceipt | null>(null);
  const [pendingPaymentInfo, setPendingPaymentInfo] = useState<{
    receiptNumber: string;
    paymentGateway: string;
    paymentUrl?: string;
    orderId?: string;
    keyId?: string;
  } | null>(null);
  const printRef = useRef<HTMLDivElement | null>(null);

  const selectedReceiptTypeName = receiptTypes.find((t) => t.receiptTypeId === receiptTypeId)?.typeName ?? "";
  const selectedReceiptTypeKey = selectedReceiptTypeName.trim().toLowerCase();
  const isFeriReceipt = ["receipt", "pheri parvana", "feri parvana"].includes(selectedReceiptTypeKey);
  const isOtaReceipt = selectedReceiptTypeKey === "ota";
  const isGaleReceipt = selectedReceiptTypeKey === "gale";
  const isOtaGaleReceipt = isOtaReceipt || isGaleReceipt;
  const otaGaleBreakdown = isOtaGaleReceipt ? calculateOtaGaleBreakdown(baseAmount) : null;
  const propertyLabel = isOtaReceipt ? "OTA No." : isGaleReceipt ? "GALE No." : "Ota/Gale No.";

  useEffect(() => {
    setReceiptTypesLoading(true);
    api.get<ReceiptType[]>('/masters/receipt-types')
      .then((r) => setReceiptTypes(r))
      .catch((err) => {
        setReceiptTypes([]);
        setError(err instanceof ApiError ? err.message : "Could not load receipt types.");
      })
      .finally(() => setReceiptTypesLoading(false));
  }, []);

  useEffect(() => {
    setMarketsLoading(true);
    const path = `/masters/markets?includeInactive=false${isFeriReceipt ? "&forFeriParvana=true" : ""}`;
    api.get<Market[]>(path)
      .then((availableMarkets) => {
        setMarkets(availableMarkets);
        setMarketId((current) => {
          if (current && availableMarkets.some((market) => market.marketId === current)) return current;
          return availableMarkets.length === 1 ? availableMarkets[0].marketId : "";
        });
      })
      .catch((err) => {
        setMarkets([]);
        setError(err instanceof ApiError ? err.message : "Could not load markets.");
      })
      .finally(() => setMarketsLoading(false));
  }, [isFeriReceipt]);

  useEffect(() => {
    setPropertyNumber("");
    setOptions([]);
    if (!marketId || !receiptTypeId || isFeriReceipt) return;

    setOptionsLoading(true);
    const path = isOtaReceipt
      ? `/masters/ota-gale/ota?marketId=${marketId}`
      : isGaleReceipt
        ? `/masters/ota-gale/gale?marketId=${marketId}`
        : `/receipts/ota-gale-options?marketId=${marketId}`;

    api.get<any[]>(path)
      .then((items) => {
        const list = items
          .map((it) => {
            if (isOtaReceipt) return it.otaNo ?? it.OtaNo ?? it.Ota;
            if (isGaleReceipt) return it.galeNo ?? it.GaleNo ?? it.Gale;
            return it.otaGaleNo ?? it.OtaGaleNo ?? it.otaNo ?? it.galeNo ?? it.Ota ?? it.Gale;
          })
          .filter(Boolean);
        setOptions(list);
      })
      .catch(() => setOptions([]))
      .finally(() => setOptionsLoading(false));
  }, [marketId, receiptTypeId, receiptTypes, isFeriReceipt]);

  useEffect(() => {
    if (!marketId || !receiptTypeId) {
      setSuggestedAmount(null);
      setAmountBreakdown(null);
      setAmountBreakdownLoading(false);
      return;
    }
    let active = true;
    setSuggestedAmount(null);
    setAmountBreakdown(null);
    setError(null);
    setAmountBreakdownLoading(true);
    const qs = new URLSearchParams({
      marketId: String(marketId),
      receiptTypeId: String(receiptTypeId)
    });
    api
      .get<{
        suggestedBaseAmount: number | null;
        amountBreakdown?: { baseAmount: number; cgstAmount: number; sgstAmount: number; parvanaFeeAmount: number; totalAmount: number } | null;
      }>(`/receipts/suggest-base-amount?${qs.toString()}`)
      .then((r) => {
        if (!active) return;
        setSuggestedAmount(r.suggestedBaseAmount);
        setAmountBreakdown(r.amountBreakdown ? {
          base: r.amountBreakdown.baseAmount,
          cgst: r.amountBreakdown.cgstAmount,
          sgst: r.amountBreakdown.sgstAmount,
          parvanaFee: r.amountBreakdown.parvanaFeeAmount,
          total: r.amountBreakdown.totalAmount
        } : null);
        setError(null);
      })
      .catch((err) => {
        if (!active) return;
        setSuggestedAmount(null);
        setAmountBreakdown(null);
        setError(err instanceof ApiError ? err.message : "Could not load the receipt amount configuration.");
      })
      .finally(() => { if (active) setAmountBreakdownLoading(false); });
    return () => { active = false; };
  }, [marketId, receiptTypeId]);

  useEffect(() => {
    if (isFeriReceipt) {
      setBaseAmount(String(amountBreakdown?.base ?? suggestedAmount ?? ""));
    } else {
      setBaseAmount(suggestedAmount == null ? "" : String(suggestedAmount));
    }
  }, [isFeriReceipt, amountBreakdown, suggestedAmount]);

  useEffect(() => {
    if (!isFeriReceipt || !marketId) return;
    if (!dateFrom) setDateFrom(todayIso());
  }, [isFeriReceipt, marketId]);

  useEffect(() => {
    if (user?.fullName) {
      setEmployeeName(user.fullName);
    }
  }, [user]);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setResult(null);
    setPendingPaymentInfo(null);
    if (!marketId || !receiptTypeId) { setError("Select a market and receipt type."); return; }
    if (!employeeName.trim()) { setError("Employee name is required."); return; }
    if (customerMobile.length !== 10) { setError("Customer mobile number must be 10 digits."); return; }
    if (!isFeriReceipt && !propertyNumber.trim()) { setError(`Enter ${propertyLabel}`); return; }
    const effectiveBaseAmount = isFeriReceipt ? amountBreakdown?.base ?? 0 : Number(baseAmount);
    if (!effectiveBaseAmount || effectiveBaseAmount <= 0) { setError("Enter a valid base amount."); return; }
    if (isFeriReceipt && (!applicantAddress.trim() || !businessType.trim() || !dateFrom || !particulars.trim())) {
      setError("Enter applicant address, business type, Date From, and particulars."); return;
    }

    const amountChangedFromSuggestion =
      !isFeriReceipt && suggestedAmount !== null && Number(baseAmount) !== suggestedAmount;
    if (amountChangedFromSuggestion && !overrideReason.trim()) {
      setError("Base amount differs from the rate-card suggestion - a reason is required.");
      return;
    }

    setBusy(true);
    try {
      const resAny = await api.post<any>("/receipts", {
        marketId: Number(marketId),
        receiptTypeId: Number(receiptTypeId),
        customer: { mobileNumber: customerMobile, fullName: customerName },
        employeeName: employeeName.trim(),
        property: {
          otaGaleNo: propertyNumber.trim()
        },
        baseAmount: effectiveBaseAmount,
        baseAmountOverrideReason: amountChangedFromSuggestion ? overrideReason : null,
        paymentMode,
        feriParvana: isFeriReceipt ? {
          applicantAddress: applicantAddress.trim(),
          businessType: businessType.trim(),
          dateFrom,
          details: [{ particulars: particulars.trim(), amount: effectiveBaseAmount }]
        } : null
      });

      const receiptNumber = resAny?.receipt?.receiptNumber ?? resAny?.receiptNumber ?? "";
      if (resAny?.paymentGateway) {
        setPendingPaymentInfo({
          receiptNumber: receiptNumber || "",
          paymentGateway: resAny.paymentGateway,
          paymentUrl: resAny.paymentUrl,
          orderId: resAny.gatewayRef,
          keyId: resAny.keyId
        });

        if (resAny.paymentGateway === "RAZORPAY") {
          await openRazorpayCheckout(resAny.gatewayRef, resAny.keyId, receiptNumber || resAny.gatewayRef || "Pending");
        }

        return;
      }

      setResult(resAny as ReceiptResult);
      try {
        const full = await api.get<FullReceipt>(`/receipts/by-number?receiptNumber=${encodeURIComponent(receiptNumber)}`);
        setFullReceipt(full);
      } catch {
        // Print layout will just fall back to the summary view below if this fails.
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not create receipt.");
    } finally {
      setBusy(false);
    }
  }

  function loadScript(src: string) {
    if (document.querySelector(`script[src="${src}"]`)) return Promise.resolve();
    return new Promise<void>((resolve, reject) => {
      const s = document.createElement('script');
      s.src = src;
      s.onload = () => resolve();
      s.onerror = () => reject(new Error('Failed to load script'));
      document.body.appendChild(s);
    });
  }

  async function openRazorpayCheckout(orderId: string, keyId: string, receiptNumber: string) {
    if (!orderId || !keyId) {
      setError('Payment configuration is missing.');
      return;
    }

    await loadScript('https://checkout.razorpay.com/v1/checkout.js');
    const options = {
      key: keyId,
      order_id: orderId,
      name: 'Mandai System',
      description: `Receipt ${receiptNumber}`,
      handler: async function (response: any) {
        try {
          const verifyResult = await api.post<{ verified: boolean; receiptNumber?: string }>('/payments/verify-payment', { orderId, paymentId: response.razorpay_payment_id, signature: response.razorpay_signature });
          const finalReceiptNumber = verifyResult?.receiptNumber || receiptNumber;
          const updated = await api.get<FullReceipt & ReceiptResult>(`/receipts/by-number?receiptNumber=${encodeURIComponent(finalReceiptNumber)}`);
          setResult(updated);
          setFullReceipt(updated);
          setPendingPaymentInfo(null);
        } catch (err) {
          setError(err instanceof ApiError ? err.message : 'Payment verification failed');
        }
      }
    } as any;
    // @ts-ignore
    const rzp = new (window as any).Razorpay(options);
    rzp.open();
  }

  async function refreshPaymentStatus() {
    if (!pendingPaymentInfo?.orderId) return;
    setError(null);
    setBusy(true);
    try {
      const status = await api.get<{ paymentStatus: string; receiptNumber?: string; receiptStatus?: string }>(`/payments/status?orderId=${encodeURIComponent(pendingPaymentInfo.orderId)}`);
      if (status.receiptNumber && status.receiptStatus === 'Paid') {
        const updated = await api.get<FullReceipt & ReceiptResult>(`/receipts/by-number?receiptNumber=${encodeURIComponent(status.receiptNumber)}`);
        setResult(updated);
        setFullReceipt(updated);
        setPendingPaymentInfo(null);
      } else if (status.paymentStatus === 'Success') {
        setError('Payment succeeded but receipt is still finalizing. Please try again in a moment.');
      } else {
        setError('Payment is still pending. Complete the payment and refresh again.');
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not refresh payment status.');
    } finally {
      setBusy(false);
    }
  }

  function resetForm() {
    setResult(null);
    setFullReceipt(null);
    setPendingPaymentInfo(null);
    setCustomerMobile(""); setCustomerName(""); setEmployeeName(""); setPropertyNumber("");
    setBaseAmount(""); setOverrideReason(""); setSuggestedAmount(null);
  }

  if (result) {
    return (
      <AppShell>
        <div className="no-print card w-full p-6 mb-6">
          <h1 className="text-lg font-display font-semibold mb-1">Receipt Generated</h1>
          <p className="font-mono text-sm text-civic-teal mb-4">{result.receiptNumber}</p>
          <dl className="text-sm space-y-1 mb-4">
            <Row label="Base Amount" value={result.baseAmount} />
            <Row label={isOtaGaleReceipt ? "CGST (9%)" : "CGST"} value={result.cgstAmount} />
            <Row label={isOtaGaleReceipt ? "SGST (9%)" : "SGST"} value={result.sgstAmount} />
            {result.parvanaFeeAmount > 0 && <Row label={isOtaGaleReceipt ? "Pheri Parvana Fee" : "Parvana Fee"} value={result.parvanaFeeAmount} />}
            <Row label="Total" value={result.totalAmount} bold />
          </dl>
          <p className="text-xs text-slate-500 mb-4">{result.amountInWords}</p>
          <p className="text-xs mb-4">
            Status: <StatusPill status={result.status} />
          </p>
          {result.paymentUrl && (
            <p className="text-xs text-slate-500 mb-4">
              Online payment link: <span className="font-mono">{result.paymentUrl}</span>
              <br />(stub gateway - wire a real provider before production use)
            </p>
          )}
          <div className="flex flex-col gap-3 sm:flex-row">
            <button className="btn-primary" onClick={() => printRef.current && openPrintWindow(printRef.current)} disabled={!fullReceipt}>
              Print
            </button>
            <button className="btn-secondary" onClick={resetForm}>New Receipt</button>
          </div>
          {!fullReceipt && (
            <p className="text-xs text-slate-400 mt-2">Loading printable receipt…</p>
          )}
        </div>

        {fullReceipt && (
          <>
            {/* On-screen preview of exactly what will print */}
            <div className="no-print">
              <p className="text-xs uppercase tracking-wide text-slate-500 mb-2">Print preview</p>
              <ReceiptPrintView receipt={fullReceipt} />
            </div>
            {/* Print-only copy - hidden on screen, shown by @media print rules in globals.css */}
            <div ref={printRef} className="print-receipt">
              <ReceiptPrintView receipt={fullReceipt} />
            </div>
          </>
        )}
      </AppShell>
    );
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">New Receipt</h1>
      <p className="text-sm text-slate-500 mb-6">
        Market, GST rate, and rate card are all looked up from configured master data - nothing here is hardcoded.
      </p>

      <form onSubmit={handleSubmit} className="card p-6 w-full max-w-none space-y-5">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className="label-field">Employee Name</label>
            <input className="input-field bg-slate-100" value={employeeName || "Loading agent..."} readOnly />
          </div>
          <div>
            <label className="label-field">Market</label>
            <select className="input-field" value={marketId} disabled={markets.length === 1} onChange={(e) => setMarketId(e.target.value ? Number(e.target.value) : "") }>
              {marketsLoading ? (
                <option value="">Loading markets…</option>
              ) : markets.length === 0 ? (
                <option value="">No markets found</option>
              ) : (
                <>
                  <option value="">Select market…</option>
                  {markets.map((m) => <option key={m.marketId} value={m.marketId}>{m.marketName}</option>)}
                </>
              )}
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className="label-field">Receipt Type</label>
            <select className="input-field" value={receiptTypeId} onChange={(e) => setReceiptTypeId(e.target.value ? Number(e.target.value) : "") }>
              {receiptTypesLoading ? (
                <option value="">Loading types…</option>
              ) : receiptTypes.length === 0 ? (
                <option value="">No types found</option>
              ) : (
                <>
                  <option value="">Select type…</option>
                  {receiptTypes.map((t) => <option key={t.receiptTypeId} value={t.receiptTypeId}>{t.typeName}</option>)}
                </>
              )}
            </select>
          </div>
          {!isFeriReceipt && <div>
            <label className="label-field">{propertyLabel}</label>
            <input
              className="input-field"
              value={propertyNumber}
              onChange={(e) => setPropertyNumber(e.target.value)}
              placeholder={receiptTypeId ? `Enter ${propertyLabel}` : "Select receipt type first"}
              disabled={!receiptTypeId}
            />
          </div>}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className="label-field">{isFeriReceipt ? "Contact Number" : "Customer Mobile Number"}</label>
            <input className="input-field" maxLength={10} value={customerMobile}
              onChange={(e) => setCustomerMobile(e.target.value.replace(/\D/g, ""))} />
          </div>
          <div>
            <label className="label-field">{isFeriReceipt ? "Customer Name" : "Customer Name"}</label>
            <input className="input-field" value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
          </div>
        </div>

        {isFeriReceipt && (
          <div className="border-t pt-4 space-y-4">
            <h2 className="font-display font-semibold">Feri Parvana Details</h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
              <div>
                <label className="label-field">Business Type</label>
                <input className="input-field" value={businessType} onChange={(e) => setBusinessType(e.target.value)} maxLength={150} required />
              </div>
              <div>
                <label className="label-field">Date From</label>
                <input className="input-field" type="date" min={todayIso()} value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} required />
              </div>
              <div>
                <label className="label-field">Valid To</label>
                <input className="input-field bg-slate-100" type="date" value={addYear(dateFrom)} readOnly aria-readonly="true" />
              </div>
              <div><label className="label-field">Account Head</label><input className="input-field bg-slate-100" value="फेरी परवाना शुल्क" readOnly /></div>
              <div className="sm:col-span-2"><label className="label-field">Applicant Address</label><input className="input-field" value={applicantAddress} onChange={(e) => setApplicantAddress(e.target.value)} maxLength={500} required /></div>
            </div>
            <div>
              <label className="label-field">Particulars</label>
              <input className="input-field" value={particulars} onChange={(e) => setParticulars(e.target.value)} />
              <p className="text-xs text-slate-500 mt-1">The line amount is validated against the server-calculated base amount.</p>
            </div>
          </div>
        )}

        <div className="border-t pt-4">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            {!isFeriReceipt && !isOtaGaleReceipt && <div>
              <label className="label-field">
                Base Amount {suggestedAmount != null && <span className="text-civic-teal">(rate card suggests ₹{suggestedAmount})</span>}
              </label>
              <input className="input-field bg-slate-100" type="number" value={baseAmount} onChange={(e) => setBaseAmount(e.target.value)} readOnly={isFeriReceipt} />
            </div>}
            <div>
              <label className="label-field">Payment Mode</label>
              <select className="input-field" value={paymentMode} onChange={(e) => setPaymentMode(e.target.value)}>
                <option value="Cash">Cash</option>
                <option value="Card">Card</option>
                <option value="UPI">UPI</option>
              </select>
            </div>
          </div>
          {isOtaGaleReceipt && (
            <div className="mt-4 grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
              <div>
                <label className="label-field">
                  Base Amount {suggestedAmount != null && <span className="text-civic-teal">(rate card: ₹{suggestedAmount})</span>}
                </label>
                <input
                  className="input-field"
                  type="number"
                  min="0.01"
                  step="0.01"
                  value={baseAmount}
                  onChange={(e) => setBaseAmount(e.target.value)}
                />
              </div>
              <div>
                <label className="label-field">SGST (9%)</label>
                <input className="input-field bg-slate-100" type="text" value={otaGaleBreakdown ? formatRupeesWithPaise(otaGaleBreakdown.sgst) : ""} placeholder="Enter base amount" readOnly />
              </div>
              <div>
                <label className="label-field">CGST (9%)</label>
                <input className="input-field bg-slate-100" type="text" value={otaGaleBreakdown ? formatRupeesWithPaise(otaGaleBreakdown.cgst) : ""} placeholder="Enter base amount" readOnly />
              </div>
              <div>
                <label className="label-field">Final Amount</label>
                <input className="input-field bg-slate-100 font-semibold" type="text" value={otaGaleBreakdown ? formatRupeesWithPaise(otaGaleBreakdown.total) : ""} placeholder="Enter base amount" readOnly />
              </div>
              <p className="text-xs text-slate-500 sm:col-span-2 lg:col-span-4">
                Base Amount + 9% SGST + 9% CGST = Final Amount
              </p>
            </div>
          )}
          {isFeriReceipt && (
            amountBreakdown ? (
              <p role="status" className="mt-3 rounded-md bg-teal-50 px-3 py-2 text-sm font-medium text-civic-teal">
                {formatRupees(amountBreakdown.base)} + {formatRupees(amountBreakdown.sgst)} SGST + {formatRupees(amountBreakdown.cgst)} CGST
                {" = "}{formatRupees(amountBreakdown.total)}
              </p>
            ) : (
              <p className="text-xs text-slate-500">{amountBreakdownLoading ? "Loading the configured amount breakdown…" : "The server-calculated amount breakdown is unavailable. Check the receipt-type and GST configuration."}</p>
            )
          )}
          {!isFeriReceipt && suggestedAmount != null && Number(baseAmount) !== suggestedAmount && baseAmount !== "" && (
            <div className="mt-3">
              <label className="label-field">Override Reason (required - amount differs from rate card)</label>
              <input className="input-field" value={overrideReason} onChange={(e) => setOverrideReason(e.target.value)} />
            </div>
          )}

        </div>

        {pendingPaymentInfo && !result && (
        <div className="card mb-6 p-5 border border-amber-200 bg-amber-50 text-slate-800">
          <h2 className="text-base font-semibold mb-2">Payment pending</h2>
          <p className="text-sm text-slate-700 mb-4">
            Online receipt generation will complete only after the payment is confirmed.
          </p>
          <div className="grid gap-2 sm:grid-cols-2 text-sm">
            {pendingPaymentInfo.receiptNumber ? (
              <div className="flex justify-between"><span className="font-medium">Receipt</span><span>{pendingPaymentInfo.receiptNumber}</span></div>
            ) : (
              <div className="flex justify-between"><span className="font-medium">Receipt</span><span>Pending</span></div>
            )}
            <div className="flex justify-between"><span className="font-medium">Gateway</span><span>{pendingPaymentInfo.paymentGateway}</span></div>
            {pendingPaymentInfo.paymentUrl && (
              <div className="flex flex-col gap-1 sm:col-span-2">
                <span className="font-medium">Payment link</span>
                <a className="text-civic-teal break-all" href={pendingPaymentInfo.paymentUrl} target="_blank" rel="noreferrer">
                  {pendingPaymentInfo.paymentUrl}
                </a>
              </div>
            )}
          </div>
          <div className="mt-4 flex flex-col gap-3 sm:flex-row">
            {pendingPaymentInfo.paymentUrl && (
              <a
                className="btn-primary w-full sm:w-auto text-center"
                href={pendingPaymentInfo.paymentUrl}
                target="_blank"
                rel="noreferrer"
              >
                Open payment page
              </a>
            )}
            <button type="button" className="btn-secondary w-full sm:w-auto" onClick={refreshPaymentStatus} disabled={busy}>
              Refresh payment status
            </button>
          </div>
        </div>
      )}

      {error && <p className="text-civic-rose text-sm">{error}</p>}
      {isFeriReceipt && !amountBreakdown && !amountBreakdownLoading && (
        <p className="text-xs text-amber-700">
          Receipt generation is paused until the server returns a valid amount breakdown. Ask an administrator to verify the Pheri Parvana pricing and account-head configuration.
        </p>
      )}

      <button type="submit" disabled={busy || (isFeriReceipt && (!amountBreakdown || amountBreakdownLoading))} className="btn-primary">
          {busy ? "Generating…" : "Generate Receipt"}
        </button>
      </form>
    </AppShell>
  );
}

function Row({ label, value, bold }: { label: string; value: number; bold?: boolean }) {
  return (
    <div className={`flex justify-between ${bold ? "font-semibold border-t pt-1 mt-1" : ""}`}>
      <dt>{label}</dt>
      <dd>₹{value.toFixed(2)}</dd>
    </div>
  );
}

function formatRupees(amount: number): string {
  return `₹${amount.toLocaleString("en-IN", { maximumFractionDigits: 2 })}`;
}

function formatRupeesWithPaise(amount: number): string {
  return `₹${amount.toLocaleString("en-IN", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

function calculateOtaGaleBreakdown(baseAmount: string): { cgst: number; sgst: number; total: number } | null {
  const match = /^(\d+)(?:\.(\d{0,2}))?$/.exec(baseAmount.trim());
  if (!match) return null;

  const baseCents = Number(match[1]) * 100 + Number((match[2] ?? "").padEnd(2, "0"));
  const taxNumerator = baseCents * 9;
  if (!Number.isSafeInteger(taxNumerator)) return null;

  let taxCents = Math.floor(taxNumerator / 100);
  const remainder = taxNumerator % 100;
  if (remainder > 50 || (remainder === 50 && taxCents % 2 !== 0)) taxCents += 1;

  const taxAmount = taxCents / 100;
  return { cgst: taxAmount, sgst: taxAmount, total: (baseCents + taxCents * 2) / 100 };
}

function StatusPill({ status }: { status: string }) {
  const styles: Record<string, string> = {
    Paid: "bg-civic-teal/10 text-civic-teal",
    Pending: "bg-civic-amber/10 text-civic-amber"
  };
  return <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${styles[status] ?? ""}`}>{status}</span>;
}

function todayIso() {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}-${String(now.getDate()).padStart(2, "0")}`;
}

function addYear(value: string) {
  if (!value) return "";
  const [year, month, day] = value.split("-").map(Number);
  const targetYear = year + 1;
  const targetDay = month === 2 && day === 29 && !isLeapYear(targetYear) ? 28 : day;
  return `${targetYear}-${String(month).padStart(2, "0")}-${String(targetDay).padStart(2, "0")}`;
}

function isLeapYear(year: number) {
  return year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);
}
