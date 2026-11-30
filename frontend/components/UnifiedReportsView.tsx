"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { ActionIconSvg } from "@/components/ActionIconButton";
import { api, ApiError } from "@/lib/api";
import { exportRowsToExcel, exportRowsToPdf } from "@/lib/reportExport";

type GroupBy = "date" | "employee" | "market";

interface Employee { userId: number; fullName: string; }
interface Market { marketId: number; marketName: string; }
interface SummaryRow { key: string; total: number; count: number; }
interface GstSummary { totalCGST: number; totalSGST: number; totalParvana: number; totalBase: number; }
interface TxnRow {
  receiptNumber: string;
  issueDate: string;
  customerName: string;
  marketName: string;
  employeeName: string;
  totalAmount: number;
  paymentMode: string;
  status: string;
}
interface ListResponse { total: number; page: number; pageSize: number; items: TxnRow[]; }

export default function UnifiedReportsView() {
  const today = new Date().toISOString().slice(0, 10);
  const monthAgo = new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10);

  const [employees, setEmployees] = useState<Employee[]>([]);
  const [markets, setMarkets] = useState<Market[]>([]);
  const [from, setFrom] = useState(monthAgo);
  const [to, setTo] = useState(today);
  const [groupBy, setGroupBy] = useState<GroupBy>("date");
  const [employeeId, setEmployeeId] = useState("");
  const [marketId, setMarketId] = useState("");
  const [paymentMode, setPaymentMode] = useState("");
  const [rows, setRows] = useState<SummaryRow[]>([]);
  const [gst, setGst] = useState<GstSummary | null>(null);
  const [transactions, setTransactions] = useState<TxnRow[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    api.get<Employee[]>("/masters/employees").then(setEmployees).catch(() => {});
    api.get<Market[]>("/masters/markets").then(setMarkets).catch(() => {});
  }, []);

  async function runReport() {
    setBusy(true); setError(null);
    try {
      const summaryParams = new URLSearchParams({
        from,
        to,
        groupBy,
        ...(employeeId ? { employeeId } : {}),
        ...(marketId ? { marketId } : {}),
        ...(paymentMode ? { paymentMode } : {})
      });
      const detailParams = new URLSearchParams({
        page: "1",
        pageSize: "50",
        ...(employeeId ? { employeeId } : {}),
        ...(marketId ? { marketId } : {}),
        ...(paymentMode ? { paymentMode } : {}),
        from,
        to
      });

      const [summary, gstSummary, detail] = await Promise.all([
        api.get<SummaryRow[]>(`/reports/collection-summary?${summaryParams.toString()}`),
        api.get<GstSummary>(`/reports/gst-summary?from=${from}&to=${to}${marketId ? `&marketId=${marketId}` : ""}`),
        api.get<ListResponse>(`/receipts?${detailParams.toString()}`)
      ]);
      setRows(summary);
      setGst(gstSummary);
      setTransactions(detail.items);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Report failed.");
    } finally {
      setBusy(false);
    }
  }

  function exportExcel() {
    exportRowsToExcel(
      transactions.map((r) => ({
        "Receipt No.": r.receiptNumber,
        Date: new Date(r.issueDate).toLocaleDateString("en-IN"),
        Employee: r.employeeName,
        Market: r.marketName,
        Mode: r.paymentMode,
        Amount: r.totalAmount.toFixed(2),
        Status: r.status
      })),
      "Unified Report",
      `unified-report-${from}-to-${to}.xlsx`
    );
  }

  function exportPdf() {
    exportRowsToPdf(
      `Unified Report ${from} to ${to}`,
      ["Receipt No.", "Date", "Employee", "Market", "Mode", "Amount", "Status"],
      transactions.map((r) => [
        r.receiptNumber,
        new Date(r.issueDate).toLocaleDateString("en-IN"),
        r.employeeName,
        r.marketName,
        r.paymentMode,
        `₹${r.totalAmount.toFixed(2)}`,
        r.status
      ]),
      `unified-report-${from}-to-${to}.pdf`
    );
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Audit & Summary Reports</h1>
      <p className="text-sm text-slate-500 mb-6">Review collection totals and detailed receipt transactions with one shared filter set.</p>

      <div className="card p-4 sm:p-5 mb-6 mobile-toolbar items-end">
        <div>
          <label className="label-field">From</label>
          <input type="date" className="input-field" value={from} onChange={(e) => setFrom(e.target.value)} />
        </div>
        <div>
          <label className="label-field">To</label>
          <input type="date" className="input-field" value={to} onChange={(e) => setTo(e.target.value)} />
        </div>
        <div>
          <label className="label-field">Group By</label>
          <select className="input-field" value={groupBy} onChange={(e) => setGroupBy(e.target.value as GroupBy)}>
            <option value="date">Daily</option>
            <option value="employee">Employee</option>
            <option value="market">Market</option>
          </select>
        </div>
        <div>
          <label className="label-field">Employee</label>
          <select className="input-field sm:w-48" value={employeeId} onChange={(e) => setEmployeeId(e.target.value)}>
            <option value="">All employees</option>
            {employees.map((e) => <option key={e.userId} value={e.userId}>{e.fullName}</option>)}
          </select>
        </div>
        <div>
          <label className="label-field">Market</label>
          <select className="input-field sm:w-48" value={marketId} onChange={(e) => setMarketId(e.target.value)}>
            <option value="">All markets</option>
            {markets.map((m) => <option key={m.marketId} value={m.marketId}>{m.marketName}</option>)}
          </select>
        </div>
        <div>
          <label className="label-field">Payment Mode</label>
          <select className="input-field sm:w-40" value={paymentMode} onChange={(e) => setPaymentMode(e.target.value)}>
            <option value="">All</option>
            <option value="Cash">Cash</option>
            <option value="Card">Card</option>
            <option value="UPI">UPI</option>
            <option value="Bank">Bank</option>
          </select>
        </div>
        <button className="btn-primary" onClick={runReport} disabled={busy}>{busy ? "Running…" : "Run Report"}</button>
        <button className="btn-secondary" onClick={exportExcel} disabled={transactions.length === 0}>Export Excel</button>
        <button className="btn-secondary" onClick={exportPdf} disabled={transactions.length === 0}>Export PDF</button>
      </div>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      {gst && (
        <div className="grid grid-cols-1 gap-3 mb-6 sm:grid-cols-2 lg:grid-cols-4">
          <MiniKpi label="Base Total" value={gst.totalBase} />
          <MiniKpi label="CGST" value={gst.totalCGST} />
          <MiniKpi label="SGST" value={gst.totalSGST} />
          <MiniKpi label="Parvana Fee" value={gst.totalParvana} />
        </div>
      )}

      <div className="card p-5 mb-6">
        <div className="flex items-center justify-between mb-3">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-600">Collection Summary</h2>
          <span className="text-xs text-slate-500">Grouped by {groupBy}</span>
        </div>
        <div className="responsive-table"><table className="w-full min-w-[620px] text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">{groupBy === "date" ? "Date" : groupBy === "employee" ? "Employee" : "Market"}</th>
              <th className="py-2 pr-4">Total Collection</th>
              <th className="py-2">Receipt Count</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.key} className="border-b last:border-0">
                <td className="py-2 pr-4">{r.key}</td>
                <td className="py-2 pr-4">₹{r.total.toFixed(2)}</td>
                <td className="py-2">{r.count}</td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={3} className="py-6 text-center text-xs text-slate-400">Run a report to see grouped results.</td></tr>}
          </tbody>
        </table></div>
      </div>

      <div className="card p-5">
        <div className="flex items-center justify-between mb-3">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-600">Receipt Detail List</h2>
          <span className="text-xs text-slate-500">Same filters applied to the detailed list</span>
        </div>
        <div className="responsive-table"><table className="w-full min-w-[620px] text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">Receipt No.</th>
              <th className="py-2 pr-4">Date</th>
              <th className="py-2 pr-4">Employee</th>
              <th className="py-2 pr-4">Market</th>
              <th className="py-2 pr-4">Mode</th>
              <th className="py-2 pr-4">Amount</th>
              <th className="py-2 pr-4">Status</th>
              <th className="py-2">Action</th>
            </tr>
          </thead>
          <tbody>
            {transactions.map((r) => (
              <tr key={r.receiptNumber} className="border-b last:border-0">
                <td className="py-2 pr-4 font-mono text-xs">{r.receiptNumber}</td>
                <td className="py-2 pr-4">{new Date(r.issueDate).toLocaleDateString("en-IN")}</td>
                <td className="py-2 pr-4">{r.employeeName}</td>
                <td className="py-2 pr-4">{r.marketName}</td>
                <td className="py-2 pr-4">{r.paymentMode}</td>
                <td className="py-2 pr-4">₹{r.totalAmount.toFixed(2)}</td>
                <td className="py-2 pr-4">{r.status}</td>
                <td className="py-2 pr-4">
                  <a
                    href={`/receipts/${encodeURIComponent(r.receiptNumber)}`}
                    aria-label={`View and print receipt ${r.receiptNumber}`}
                    title="View / Print"
                    className="inline-flex h-11 w-11 items-center justify-center rounded-md text-civic-teal transition-colors hover:bg-teal-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-civic-teal focus-visible:ring-offset-2"
                  >
                    <ActionIconSvg name="view" />
                  </a>
                </td>
              </tr>
            ))}
            {transactions.length === 0 && <tr><td colSpan={8} className="py-6 text-center text-xs text-slate-400">Run a report to see detailed transactions.</td></tr>}
          </tbody>
        </table></div>
      </div>
    </AppShell>
  );
}

function MiniKpi({ label, value }: { label: string; value: number }) {
  return (
    <div className="card p-4">
      <p className="kpi-label">{label}</p>
      <p className="text-lg font-display font-semibold">₹{value.toFixed(2)}</p>
    </div>
  );
}
