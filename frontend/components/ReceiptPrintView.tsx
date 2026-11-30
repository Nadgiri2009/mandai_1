// Formal printable receipt layout - what the citizen actually walks away with.
// Used in two places: right after a receipt is created, and on the
// standalone /receipts/[receiptNumber] reprint page. Kept as one component
// so both call sites always render an identical, audit-consistent layout.
//
// Renders from the shape returned by GET /api/v1/receipts/{receiptNumber}
// (raw Receipt entity + Market/ReceiptType/Customer/Employee navigation
// properties, camelCase-serialized). Nothing here calls any API itself -
// callers fetch and pass the object down, so this component has no side
// effects and doesn't touch existing data-fetching logic.

import { useMemo } from "react";

interface MarketRef {
  marketName: string;
  marketNameMr?: string | null;
  marketCode: string;
  address?: string | null;
  ward?: string | null;
}
interface ReceiptTypeRef {
  typeName: string;
}
interface CustomerRef {
  fullName: string;
  mobileNumber: string;
}
interface EmployeeRef {
  fullName: string;
}
interface PropertyRef {
  otaGaleNo?: string | null;
}
interface ReceiptDetailRef { particulars: string; amount: number; accountHead?: { accountHeadName: string } | null; }

export interface FullReceipt {
  receiptNumber: string;
  issueDate: string;
  financialYear: string;
  status: string;
  paymentMode: string;
  baseAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  parvanaFeeAmount: number;
  totalAmount: number;
  amountInWords: string;
  voidReason?: string | null;
  market: MarketRef;
  receiptType: ReceiptTypeRef;
  customer: CustomerRef;
  employee: EmployeeRef;
  property?: PropertyRef | null;
  applicantAddress?: string | null;
  feriParvanaPermit?: { businessType: string; dateFrom: string; dateTo: string } | null;
  details?: ReceiptDetailRef[];
}

const APP_URL = process.env.NEXT_PUBLIC_APP_URL?.replace(/\/$/, "");

export default function ReceiptPrintView({ receipt }: { receipt: FullReceipt }) {
  const isVoid = receipt.status === "Void";
  const marketHeader = "Balives Market | बाळीवेस मार्केट";
  const qrValue = useMemo(() => {
    if (typeof window === "undefined") return "";
    const origin = APP_URL || window.location.origin;
    return `${origin}/receipts/${encodeURIComponent(receipt.receiptNumber)}`;
  }, [receipt.receiptNumber]);

  const propertyLabel = receipt.receiptType.typeName.trim().toLowerCase() === "ota"
    ? "OTA No."
    : receipt.receiptType.typeName.trim().toLowerCase() === "gale"
      ? "GALE No."
      : "Ota/Gale No.";
  const isFeriReceipt = ["receipt", "pheri parvana", "feri parvana"].includes(receipt.receiptType.typeName.trim().toLowerCase());
  const isOtaGaleReceipt = ["ota", "gale"].includes(receipt.receiptType.typeName.trim().toLowerCase());
  const hasReceiptDetails = isFeriReceipt && (receipt.details?.length ?? 0) > 0;

  return (
    <div className="receipt-thermal-sheet border border-slate-800 bg-white" style={{ width: "100%", maxWidth: "380px", padding: "8px" }}>
      <div className="border-b border-slate-800 pb-2 mb-2">
        <div className="flex items-center justify-center gap-4 mb-2">
          <img src="/SMC.png" alt="SMC logo" className="h-12 w-auto" style={{ maxWidth: "88px" }} />
          <img
            src={`https://api.qrserver.com/v1/create-qr-code/?size=90x90&data=${encodeURIComponent(qrValue)}`}
            alt="Receipt QR code"
            className="h-12 w-12"
          />
        </div>
        <div className="text-center">
          <p className="text-[9px] uppercase tracking-wide text-slate-500">Solapur Municipal Corporation</p>
          <p className="font-display font-semibold text-[11px] leading-tight">{marketHeader}</p>
          <p className="text-[9px] font-medium mt-1">{receipt.receiptType.typeName} Receipt</p>
        </div>
      </div>

      {isVoid && (
        <p className="text-center text-civic-rose text-[10px] font-semibold border border-civic-rose py-1 mb-2">
          VOID{receipt.voidReason ? ` - ${receipt.voidReason}` : ""}
        </p>
      )}

      <div className="space-y-1 text-[10px] mb-2">
        <Line label="Receipt No." value={receipt.receiptNumber} mono />
        <Line label="Receipt Date" value={new Date(receipt.issueDate).toLocaleDateString("en-IN")} />
        <Line label={propertyLabel} value={receipt.property?.otaGaleNo || "-"} />
        <Line label="Customer" value={receipt.customer.fullName} />
        <Line label="Mobile" value={receipt.customer.mobileNumber} />
        {receipt.applicantAddress && <Line label="Address" value={receipt.applicantAddress} />}
        {receipt.feriParvanaPermit && <Line label="Business Type" value={receipt.feriParvanaPermit.businessType} />}
        {receipt.feriParvanaPermit && <Line label="Date From" value={new Date(receipt.feriParvanaPermit.dateFrom).toLocaleDateString("en-IN")} />}
        {receipt.feriParvanaPermit && <Line label="Valid To" value={new Date(receipt.feriParvanaPermit.dateTo).toLocaleDateString("en-IN")} />}
      </div>

      <table className="w-full text-[10px] border-t border-b border-slate-300 my-2">
        <tbody>
          {hasReceiptDetails
            ? receipt.details?.map((detail, index) => (
                <Row
                  key={`${detail.particulars}-${index}`}
                  label={detail.accountHead?.accountHeadName ? `${detail.accountHead.accountHeadName} - ${detail.particulars}` : detail.particulars}
                  value={detail.amount}
                />
              ))
            : <Row label="Base Amount" value={receipt.baseAmount} />}
          <Row label={isOtaGaleReceipt ? "CGST (9%)" : "CGST"} value={receipt.cgstAmount} />
          <Row label={isOtaGaleReceipt ? "SGST (9%)" : "SGST"} value={receipt.sgstAmount} />
          {receipt.parvanaFeeAmount > 0 && <Row label={isOtaGaleReceipt ? "Pheri Parvana Fee" : "Parvana Fee"} value={receipt.parvanaFeeAmount} />}
          <tr className="border-t border-slate-800 font-semibold">
            <td className="py-1">Total</td>
            <td className="py-1 text-right">Rs. {receipt.totalAmount.toFixed(2)}</td>
          </tr>
        </tbody>
      </table>

      <p className="text-[9px] italic text-slate-600 mb-2 break-words">{receipt.amountInWords}</p>

      <div className="space-y-1 text-[10px] mb-3">
        <Line label="Payment Mode" value={receipt.paymentMode} />
      </div>

      <div className="flex justify-between items-end text-[9px] text-slate-500 pt-2 border-t border-slate-300">
        <span className="pr-2">Issued by: {receipt.employee.fullName}</span>
        <span>Authorized Signature</span>
      </div>

      {qrValue && <div className="mt-3 border-t border-slate-300 pt-3" />}
      <p className="text-center text-[8px] text-slate-400 mt-2">This is a computer-generated receipt.</p>
    </div>
  );
}

function Line({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="flex justify-between gap-2">
      <span className="text-slate-500 shrink-0">{label}: </span>
      <span className={`text-right break-all ${mono ? "font-mono" : ""}`}>{value}</span>
    </div>
  );
}

function Row({ label, value }: { label: string; value: number }) {
  return (
    <tr>
      <td className="py-0.5">{label}</td>
      <td className="py-0.5 text-right">Rs. {value.toFixed(2)}</td>
    </tr>
  );
}
