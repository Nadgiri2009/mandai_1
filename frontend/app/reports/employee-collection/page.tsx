"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";
import { exportRowsToExcel, exportRowsToPdf } from "@/lib/reportExport";

interface Employee { userId: number; fullName: string; }
interface CollectionTransaction {
  receiptNumber: string;
  issueDate: string;
  customerName: string;
  marketName: string;
  employeeName: string;
  totalAmount: number;
  paymentMode: string;
  status: string;
}
interface ReceiptPage { total: number; page: number; pageSize: number; items: CollectionTransaction[]; }
interface AppliedFilters { from: string; to: string; employeeId: string; paymentMode: string; }
type DateMode = "days" | "range" | "month";
type DayPreset = "30" | "31";
type MonthPreset = "3" | "6" | "9" | "12";

function isoDate(d: Date) {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}
function endOfDay(value: string) { return `${value}T23:59:59.999`; }

export default function EmployeeCollectionReportPage() {
  const today = new Date();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [employeeId, setEmployeeId] = useState<string>("");
  const [dateMode, setDateMode] = useState<DateMode>("days");
  const [from, setFrom] = useState(isoDate(today));
  const [to, setTo] = useState(isoDate(today));
  const [days, setDays] = useState<DayPreset>("30");
  const [months, setMonths] = useState<MonthPreset>("3");
  const [rows, setRows] = useState<{ key: string; total: number; count: number }[]>([]);
  const [transactions, setTransactions] = useState<ReceiptPage | null>(null);
  const [activeFilters, setActiveFilters] = useState<AppliedFilters | null>(null);
  const [paymentMode, setPaymentMode] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [detailsBusy, setDetailsBusy] = useState(false);
  const [ran, setRan] = useState(false);

  useEffect(() => {
    api.get<Employee[]>("/masters/employees").then(setEmployees).catch(() => {});
  }, []);

  function effectiveRange(): { from: string; to: string } {
    if (dateMode === "range") return { from, to };
    const end = new Date();
    const start = new Date();
    if (dateMode === "days") {
      start.setDate(start.getDate() - Number(days) + 1);
      return { from: isoDate(start), to: isoDate(end) };
    }
    start.setMonth(start.getMonth() - Number(months));
    return { from: isoDate(start), to: isoDate(end) };
  }

  async function runReport() {
    setBusy(true); setError(null); setRan(true);
    setRows([]);
    setTransactions(null);
    setActiveFilters(null);
    try {
      const { from: f, to: t } = effectiveRange();
      const usingEmployeeFilter = employeeId !== "";
      const groupBy = usingEmployeeFilter ? "date" : "employee-daily";
      const inclusiveTo = endOfDay(t);
      const qs = new URLSearchParams({ from: f, to: inclusiveTo, groupBy, ...(usingEmployeeFilter ? { employeeId } : {}) });
      if (paymentMode) qs.set("paymentMode", paymentMode);
      const receiptQs = new URLSearchParams({
        page: "1",
        pageSize: "10",
        from: f,
        to: inclusiveTo,
        status: "Paid",
        ...(usingEmployeeFilter ? { employeeId } : {}),
        ...(paymentMode ? { paymentMode } : {})
      });
      const [summary, receiptPage] = await Promise.all([
        api.get<{ key: string; total: number; count: number }[]>(`/reports/collection-summary?${qs.toString()}`),
        api.get<ReceiptPage>(`/receipts?${receiptQs.toString()}`)
      ]);
      setRows(summary);
      setTransactions(receiptPage);
      setActiveFilters({ from: f, to: inclusiveTo, employeeId, paymentMode });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Report failed.");
    } finally {
      setBusy(false);
    }
  }

  async function loadTransactionPage(page: number) {
    if (!activeFilters) return;
    setDetailsBusy(true);
    setError(null);
    try {
      const qs = new URLSearchParams({
        page: String(page),
        pageSize: "10",
        from: activeFilters.from,
        to: activeFilters.to,
        status: "Paid",
        ...(activeFilters.employeeId ? { employeeId: activeFilters.employeeId } : {}),
        ...(activeFilters.paymentMode ? { paymentMode: activeFilters.paymentMode } : {})
      });
      setTransactions(await api.get<ReceiptPage>(`/receipts?${qs.toString()}`));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not load receipt details.");
    } finally {
      setDetailsBusy(false);
    }
  }

  function exportExcel() {
    exportRowsToExcel(rows.map((r, index) => ({ "S.No.": index + 1, Key: r.key, Total: r.total.toFixed(2), Count: r.count })), "Employee Collection", "employee-collection.xlsx");
  }

  function exportPdf() {
    exportRowsToPdf("Employee Collection Report", ["S.No.", "Key", "Total Collection", "Receipt Count"], rows.map((r, index) => [index + 1, r.key, `₹${r.total.toFixed(2)}`, r.count]), "employee-collection.pdf");
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Employee Collection Report</h1>
      <p className="text-sm text-slate-500 mb-6">
        Leave Employee unselected for a daily, employee-wise breakdown across all employees.
        Select an Employee to see their day-by-day collection over the chosen period.
      </p>

      <div className="card p-4 sm:p-5 mb-6 mobile-toolbar items-end">
        <div>
          <label className="label-field">Employee</label>
          <select className="input-field sm:w-56" value={employeeId} onChange={(e) => setEmployeeId(e.target.value)}>
            <option value="">All employees (daily breakdown)</option>
            {employees.map((e) => <option key={e.userId} value={e.userId}>{e.fullName}</option>)}
          </select>
        </div>

        <div>
          <label className="label-field">Date Filter</label>
          <select className="input-field sm:w-44" value={dateMode} onChange={(e) => setDateMode(e.target.value as DateMode)}>
            <option value="days">Last 30/31 Days</option>
            <option value="range">Date Range</option>
            <option value="month">Last N Months</option>
          </select>
        </div>

        {dateMode === "range" ? (
          <>
            <div>
              <label className="label-field">From</label>
              <input type="date" className="input-field" value={from} onChange={(e) => setFrom(e.target.value)} />
            </div>
            <div>
              <label className="label-field">To</label>
              <input type="date" className="input-field" value={to} onChange={(e) => setTo(e.target.value)} />
            </div>
          </>
        ) : dateMode === "days" ? (
          <div>
            <label className="label-field">Days</label>
            <select className="input-field sm:w-40" value={days} onChange={(e) => setDays(e.target.value as DayPreset)}>
              <option value="30">Last 30 days</option>
              <option value="31">Last 31 days</option>
            </select>
          </div>
        ) : (
          <div>
            <label className="label-field">Period</label>
            <select className="input-field sm:w-40" value={months} onChange={(e) => setMonths(e.target.value as MonthPreset)}>
              <option value="3">Last 3 Months</option>
              <option value="6">Last 6 Months</option>
              <option value="9">Last 9 Months</option>
              <option value="12">Last 12 Months</option>
            </select>
          </div>
        )}

        <div>
          <label className="label-field">Payment Mode</label>
          <select className="input-field sm:w-40" value={paymentMode} onChange={(e) => setPaymentMode(e.target.value)}>
            <option value="">All modes</option>
            <option value="Cash">Cash</option>
            <option value="Card">Card</option>
            <option value="UPI">UPI</option>
            <option value="Bank">Bank</option>
          </select>
        </div>
        <div className="mobile-actions sm:flex-row">
          <button className="btn-primary" onClick={runReport} disabled={busy}>{busy ? "Running…" : "Run Report"}</button>
          <button className="btn-secondary" onClick={exportExcel} disabled={rows.length === 0}>Export Excel</button>
          <button className="btn-secondary" onClick={exportPdf} disabled={rows.length === 0}>Export PDF</button>
        </div>
      </div>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-4 sm:p-5">
        <h2 className="mb-3 text-sm font-semibold uppercase tracking-wide text-slate-600">Employee Collection</h2>
        <div className="responsive-table">
          <table className="w-full min-w-[960px] text-sm">
            <thead>
              <tr className="border-b text-left text-xs uppercase text-slate-500">
                <th className="py-2 pr-4">S.No.</th>
                <th className="py-2 pr-4">Date</th>
                <th className="py-2 pr-4">Receipt No.</th>
                <th className="py-2 pr-4">Employee</th>
                <th className="py-2 pr-4">Customer</th>
                <th className="py-2 pr-4">Market</th>
                <th className="py-2 pr-4">Amount</th>
                <th className="py-2 pr-4">Payment Mode</th>
                <th className="py-2">Status</th>
              </tr>
            </thead>
            <tbody>
              {transactions?.items.map((receipt, index) => (
                <tr key={receipt.receiptNumber} className="border-b last:border-0">
                  <td className="py-2 pr-4">{((transactions.page - 1) * transactions.pageSize) + index + 1}</td>
                  <td className="py-2 pr-4">{new Date(receipt.issueDate).toLocaleDateString("en-IN")}</td>
                  <td className="py-2 pr-4 font-mono text-xs">{receipt.receiptNumber}</td>
                  <td className="py-2 pr-4">{receipt.employeeName}</td>
                  <td className="py-2 pr-4">{receipt.customerName}</td>
                  <td className="py-2 pr-4">{receipt.marketName}</td>
                  <td className="py-2 pr-4">₹{receipt.totalAmount.toFixed(2)}</td>
                  <td className="py-2 pr-4">{receipt.paymentMode}</td>
                  <td className="py-2">{receipt.status}</td>
                </tr>
              ))}
              {!ran && <tr><td colSpan={9} className="py-6 text-center text-xs text-slate-400">Run the report to see results.</td></tr>}
              {ran && transactions === null && <tr><td colSpan={9} className="py-6 text-center text-xs text-slate-400">{busy ? "Loading report…" : "Report details are unavailable."}</td></tr>}
              {transactions && transactions.items.length === 0 && <tr><td colSpan={9} className="py-6 text-center text-xs text-slate-400">No receipts found for this filter.</td></tr>}
              {detailsBusy && <tr><td colSpan={9} className="py-6 text-center text-xs text-slate-400">Loading receipt details…</td></tr>}
            </tbody>
            {transactions && (
              <tfoot>
                <tr className="border-t-2 border-slate-300 bg-civic-mist font-semibold">
                  <td colSpan={6} className="py-3 pr-4 text-right">Total Collection</td>
                  <td className="py-3 pr-4">₹{rows.reduce((total, row) => total + row.total, 0).toFixed(2)}</td>
                  <td colSpan={2} className="py-3">Receipt Count: {rows.reduce((total, row) => total + row.count, 0)}</td>
                </tr>
              </tfoot>
            )}
          </table>
        </div>
        {transactions && transactions.total > transactions.pageSize && (
          <div className="mt-4 flex flex-col gap-3 text-xs text-slate-500 sm:flex-row sm:items-center sm:justify-between">
            <span>Showing {(transactions.page - 1) * transactions.pageSize + 1} to {Math.min(transactions.page * transactions.pageSize, transactions.total)} of {transactions.total} receipts</span>
            <div className="flex gap-2">
              <button className="btn-secondary" disabled={detailsBusy || transactions.page === 1} onClick={() => loadTransactionPage(transactions.page - 1)}>Previous</button>
              <button className="btn-secondary" disabled={detailsBusy || transactions.page * transactions.pageSize >= transactions.total} onClick={() => loadTransactionPage(transactions.page + 1)}>Next</button>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
}
