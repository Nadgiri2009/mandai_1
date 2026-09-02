"use client";

import { useEffect, useRef, useState } from "react";
import { useParams } from "next/navigation";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";
import { openPrintWindow } from "@/lib/print";
import ReceiptPrintView, { FullReceipt } from "@/components/ReceiptPrintView";

export default function ReprintReceiptPage() {
  const params = useParams();
  const [receipt, setReceipt] = useState<FullReceipt | null>(null);
  const [error, setError] = useState<string | null>(null);
  const printRef = useRef<HTMLDivElement | null>(null);

  // Next's catch-all params may be a string or string[]; join into the original
  // receipt number which can contain slashes like "0001/2026-27/00006".
  const raw = params?.receiptNumber as string | string[] | undefined;
  const receiptNumber = Array.isArray(raw) ? raw.join("/") : raw;
  const decodedReceiptNumber = receiptNumber ? decodeURIComponent(receiptNumber) : receiptNumber;

  useEffect(() => {
    if (!receiptNumber) return;
    api
      .get<FullReceipt>(`/receipts/by-number?receiptNumber=${encodeURIComponent(decodedReceiptNumber ?? "")}`)
      .then(setReceipt)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Receipt not found."));
  }, [receiptNumber]);

  return (
    <AppShell>
      <div className="no-print mobile-toolbar mb-6 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-display font-semibold">Receipt {decodedReceiptNumber}</h1>
          <p className="text-sm text-slate-500">Reprint of a previously issued receipt.</p>
        </div>
        {receipt && (
          <button className="btn-primary" onClick={() => printRef.current && openPrintWindow(printRef.current)}>
            Print
          </button>
        )}
      </div>

      {error && <p className="no-print text-civic-rose text-sm mb-4">{error}</p>}

      {receipt && (
        <>
          <div className="no-print">
            <ReceiptPrintView receipt={receipt} />
          </div>
          <div ref={printRef} className="print-receipt">
            <ReceiptPrintView receipt={receipt} />
          </div>
        </>
      )}
    </AppShell>
  );
}
