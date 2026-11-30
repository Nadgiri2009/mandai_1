"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";
import { exportRowsToExcel, exportRowsToPdf } from "@/lib/reportExport";

interface Employee { userId: number; fullName: string; }
type DateMode = "range" | "month";
type MonthPreset = "3" | "6" | "9" | "12";

function isoDate(d: Date) { return d.toISOString().slice(0, 10); }

export default function EmployeeCollectionReportPage() {
  const today = new Date();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [employeeId, setEmployeeId] = useState<string>("");
  const [dateMode, setDateMode] = useState<DateMode>("range");
  const [from, setFrom] = useState(isoDate(today));
  const [to, setTo] = useState(isoDate(today));
  const [months, setMonths] = useState<MonthPreset>("3");
  const [rows, setRows] = useState<{ key: string; total: number; count: number }[]>([]);
  const [mode, setMode] = useState<"daily" | "byEmployee">("daily");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [ran, setRan] = useState(false);

  useEffect(() => {
    api.get<Employee[]>("/masters/employees").then(setEmployees).catch(() => {});
  }, []);

  function effectiveRange(): { from: string; to: string } {
    if (dateMode === "range") return { from, to };
    const end = new Date();
    const start = new Date();
    start.setMonth(start.getMonth() - Number(months));
    return { from: isoDate(start), to: isoDate(end) };
  }

  async function runReport() {
    setBusy(true); setError(null); setRan(true);
    try {
      const { from: f, to: t } = effectiveRange();
      const usingEmployeeFilter = employeeId !== "";
      const groupBy = usingEmployeeFilter ? "date" : "employee-daily";
      setMode(usingEmployeeFilter ? "daily" : "byEmployee");
      const qs = new URLSearchParams({ from: f, to: t, groupBy, ...(usingEmployeeFilter ? { employeeId } : {}) });
      const summary = await api.get<{ key: string; total: number; count: number }[]>(`/reports/collection-summary?${qs.toString()}`);
      setRows(summary);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Report failed.");
    } finally {
      setBusy(false);
    }
  }

  function exportExcel() {
    exportRowsToExcel(rows.map((r) => ({ Key: r.key, Total: r.total.toFixed(2), Count: r.count })), "Employee Collection", "employee-collection.xlsx");
  }

  function exportPdf() {
    exportRowsToPdf("Employee Collection Report", ["Key", "Total Collection", "Receipt Count"], rows.map((r) => [r.key, `₹${r.total.toFixed(2)}`, r.count]), "employee-collection.pdf");
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Employee Collection Report</h1>
      <p className="text-sm text-slate-500 mb-6">
        Leave Employee unselected for a daily, employee-wise breakdown across all employees.
        Select an Employee to see their day-by-day collection over the chosen period.
      </p>

      <div className="card p-5 mb-6 flex flex-wrap gap-4 items-end">
        <div>
          <label className="label-field">Employee</label>
          <select className="input-field w-56" value={employeeId} onChange={(e) => setEmployeeId(e.target.value)}>
            <option value="">All employees (daily breakdown)</option>
            {employees.map((e) => <option key={e.userId} value={e.userId}>{e.fullName}</option>)}
          </select>
        </div>

        <div>
          <label className="label-field">Date Filter</label>
          <select className="input-field w-44" value={dateMode} onChange={(e) => setDateMode(e.target.value as DateMode)}>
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

        <button className="btn-primary" onClick={runReport} disabled={busy}>{busy ? "Running…" : "Run Report"}</button>
        <button className="btn-secondary" onClick={exportExcel} disabled={rows.length === 0}>Export Excel</button>
        <button className="btn-secondary" onClick={exportPdf} disabled={rows.length === 0}>Export PDF</button>
      </div>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-5">
        <div className="responsive-table">
        <table className="w-full min-w-[640px] text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">{mode === "daily" ? "Date / Employee" : "Date"}</th>
              <th className="py-2 pr-4">Total Collection</th>
              <th className="py-2">Receipt Count</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={`${r.key}-${i}`} className="border-b last:border-0">
                <td className="py-2 pr-4">{r.key}</td>
                <td className="py-2 pr-4">₹{r.total.toFixed(2)}</td>
                <td className="py-2">{r.count}</td>
              </tr>
            ))}
            {ran && rows.length === 0 && (
              <tr><td colSpan={3} className="py-6 text-center text-xs text-slate-400">No collections found for this filter.</td></tr>
            )}
            {!ran && (
              <tr><td colSpan={3} className="py-6 text-center text-xs text-slate-400">Run the report to see results.</td></tr>
            )}
          </tbody>
        </table>
        </div>
      </div>
    </AppShell>
  );
}
