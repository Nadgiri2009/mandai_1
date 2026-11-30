"use client";

import { FormEvent, useEffect, useState } from "react";
import Link from "next/link";
import AppShell from "@/components/AppShell";
import ActionIconButton, { ActionIconSvg } from "@/components/ActionIconButton";
import { api, ApiError } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import * as XLSX from "xlsx";
import { jsPDF } from "jspdf";
import "jspdf-autotable";

interface ReceiptRow {
  receiptId: number;
  receiptNumber: string;
  issueDate: string;
  customerName: string;
  marketName: string;
  employeeName: string;
  totalAmount: number;
  paymentMode: string;
  status: string;
}
interface ListResponse { total: number; page: number; pageSize: number; items: ReceiptRow[]; }
interface EmployeeOption { userId: number; fullName: string; }
interface MarketOption { marketId: number; marketName: string; }
interface ReceiptFilters {
  status: string;
  paymentMode: string;
  employeeId: string;
  marketId: string;
  from: string;
  to: string;
}

export default function ReceiptsListPage() {
  const { user, isReady } = useAuth();
  const canViewAll = user?.role === "Admin" || user?.role === "SuperAdmin";
  const canDelete = user?.role === "SuperAdmin";
  const [data, setData] = useState<ListResponse | null>(null);
  const [status, setStatus] = useState("");
  const [paymentMode, setPaymentMode] = useState("");
  const [employeeId, setEmployeeId] = useState("");
  const [marketId, setMarketId] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [appliedFilters, setAppliedFilters] = useState<ReceiptFilters>({
    status: "",
    paymentMode: "",
    employeeId: "",
    marketId: "",
    from: "",
    to: "",
  });
  const [employees, setEmployees] = useState<EmployeeOption[]>([]);
  const [markets, setMarkets] = useState<MarketOption[]>([]);
  const [page, setPage] = useState(1);
  const [refreshKey, setRefreshKey] = useState(0);
  const [error, setError] = useState<string | null>(null);

  function exportCSV() {
    if (!data) return;

    const worksheet = XLSX.utils.json_to_sheet(
      data.items.map((r, index) => ({
        "S.No.": (data.page - 1) * data.pageSize + index + 1,
        "Receipt No.": r.receiptNumber,
        Date: new Date(r.issueDate).toLocaleDateString("en-IN"),
        Customer: r.customerName,
        Market: r.marketName,
        Employee: r.employeeName,
        Amount: r.totalAmount.toFixed(2),
        Mode: r.paymentMode,
        Status: r.status,
      }))
    );

    const workbook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(workbook, worksheet, "Receipts");
    XLSX.writeFile(workbook, `receipts_export_page_${page}.xlsx`);
  }

  function exportPDF() {
    if (!data) return;

    const doc = new jsPDF({ unit: "pt", format: "a4" });
    const columns = [
      { header: "S.No.", dataKey: "serialNumber" },
      { header: "Receipt No.", dataKey: "receiptNumber" },
      { header: "Date", dataKey: "issueDate" },
      { header: "Customer", dataKey: "customerName" },
      { header: "Market", dataKey: "marketName" },
      { header: "Employee", dataKey: "employeeName" },
      { header: "Amount", dataKey: "totalAmount" },
      { header: "Mode", dataKey: "paymentMode" },
      { header: "Status", dataKey: "status" }
    ];
    const rows = data.items.map((r, index) => ({
      serialNumber: (data.page - 1) * data.pageSize + index + 1,
      receiptNumber: r.receiptNumber,
      issueDate: new Date(r.issueDate).toLocaleDateString("en-IN"),
      customerName: r.customerName,
      marketName: r.marketName,
      employeeName: r.employeeName,
      totalAmount: `₹${r.totalAmount.toFixed(2)}`,
      paymentMode: r.paymentMode,
      status: r.status,
    }));

    (doc as any).autoTable({
      head: [columns.map((col) => col.header)],
      body: rows.map((row) => columns.map((col) => row[col.dataKey as keyof typeof row])),
      startY: 40,
      theme: "striped",
      headStyles: { fillColor: [242, 242, 242], textColor: [34, 34, 34], fontStyle: "bold" },
      styles: { fontSize: 10, cellPadding: 4, halign: "left" },
      columnStyles: { 5: { halign: "right" } }
    });

    doc.text(`Receipts - Page ${page}`, 40, 24);
    doc.save(`receipts_export_page_${page}.pdf`);
  }

  function escapeHtml(s: string) {
    return s.replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c] || c));
  }

  useEffect(() => {
    if (!isReady || !canViewAll) return;
    api.get<MarketOption[]>("/masters/markets?includeInactive=false").then(setMarkets)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load markets."));
    api.get<EmployeeOption[]>("/masters/employees").then(setEmployees)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load employees."));
  }, [isReady, canViewAll]);

  useEffect(() => {
    if (!isReady || !user) return;
    const queryEmployeeId = canViewAll ? appliedFilters.employeeId : user.userId;
    const qs = new URLSearchParams({
      page: String(page),
      pageSize: "10",
      ...(appliedFilters.status ? { status: appliedFilters.status } : {}),
      ...(appliedFilters.paymentMode ? { paymentMode: appliedFilters.paymentMode } : {}),
      ...(queryEmployeeId ? { employeeId: queryEmployeeId } : {}),
      ...(canViewAll && appliedFilters.marketId ? { marketId: appliedFilters.marketId } : {}),
      ...(appliedFilters.from ? { from: appliedFilters.from } : {}),
      ...(appliedFilters.to ? { to: `${appliedFilters.to}T23:59:59.999` } : {})
    });
    api
      .get<ListResponse>(`/receipts?${qs.toString()}`)
      .then((response) => { setData(response); setError(null); })
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load receipts."));
  }, [page, appliedFilters, refreshKey, isReady, user?.userId, canViewAll]);

  function searchReceipts(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPage(1);
    setAppliedFilters({ status, paymentMode, employeeId, marketId, from, to });
  }

  async function deleteReceipt(receipt: ReceiptRow) {
    if (!window.confirm(`Remove receipt ${receipt.receiptNumber} from active records? This action will be audited.`)) return;
    setError(null);
    try {
      await api.delete(`/receipts/${receipt.receiptId}`);
      if (data?.items.length === 1 && page > 1) setPage((currentPage) => currentPage - 1);
      else setRefreshKey((key) => key + 1);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not delete receipt.");
    }
  }

  return (
    <AppShell>
      <div className="mobile-toolbar mb-6 sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-display font-semibold">Receipts</h1>
          <p className="text-sm text-slate-500">All issued receipts, live from the database.</p>
        </div>
        <div className="mobile-toolbar items-center">
          <div className="mobile-actions">
            <button className="btn-secondary" onClick={exportCSV} disabled={!data}>Export CSV</button>
            <button className="btn-secondary" onClick={exportPDF} disabled={!data}>Export PDF</button>
          </div>
        </div>
      </div>

      <form onSubmit={searchReceipts} className="card mb-5 grid grid-cols-1 gap-4 p-4 sm:grid-cols-2 lg:grid-cols-4">
        {canViewAll && (
          <>
            <div>
              <label className="label-field">Created By</label>
                  <select className="input-field w-full" value={employeeId} onChange={(e) => setEmployeeId(e.target.value)}>
                <option value="">All users</option>
                {employees.map((employee) => <option key={employee.userId} value={employee.userId}>{employee.fullName}</option>)}
              </select>
            </div>
            <div>
              <label className="label-field">Market</label>
              <select className="input-field w-full" value={marketId} onChange={(e) => setMarketId(e.target.value)}>
                <option value="">All markets</option>
                {markets.map((market) => <option key={market.marketId} value={market.marketId}>{market.marketName}</option>)}
              </select>
            </div>
          </>
        )}
        <div>
          <label className="label-field">From date</label>
          <input className="input-field w-full" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
        </div>
        <div>
          <label className="label-field">To date</label>
          <input className="input-field w-full" type="date" value={to} onChange={(e) => setTo(e.target.value)} />
        </div>
        <div>
          <label className="label-field">Payment mode</label>
          <select className="input-field w-full" value={paymentMode} onChange={(e) => setPaymentMode(e.target.value)}>
            <option value="">All payment modes</option>
            <option value="Cash">Cash</option>
            <option value="Card">Card</option>
            <option value="UPI">UPI</option>
            <option value="Bank">Bank</option>
          </select>
        </div>
        <div>
          <label className="label-field">Status</label>
          <select className="input-field w-full" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            <option value="Paid">Paid</option>
            <option value="Void">Void</option>
          </select>
        </div>
        <div className="flex justify-end sm:col-span-2 lg:col-span-4">
          <button className="btn-primary w-full sm:w-auto sm:min-w-32" type="submit">Search</button>
        </div>
      </form>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-5">
        <div className="responsive-table"><table className="w-full min-w-[760px] text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">S.No.</th>
              <th className="py-2 pr-4">Receipt No.</th>
              <th className="py-2 pr-4">Date</th>
              <th className="py-2 pr-4">Customer</th>
              <th className="py-2 pr-4">Market</th>
              <th className="py-2 pr-4">Created By</th>
              <th className="py-2 pr-4">Amount</th>
              <th className="py-2 pr-4">Mode</th>
              <th className="py-2 pr-4">Status</th>
              <th className="py-2">Actions</th>
            </tr>
          </thead>
          <tbody>
            {data?.items.map((r, index) => (
              <tr key={r.receiptNumber} className="border-b last:border-0">
                <td className="py-2 pr-4">{(data.page - 1) * data.pageSize + index + 1}</td>
                <td className="py-2 pr-4 font-mono text-xs">{r.receiptNumber}</td>
                <td className="py-2 pr-4">{new Date(r.issueDate).toLocaleDateString("en-IN")}</td>
                <td className="py-2 pr-4">{r.customerName}</td>
                <td className="py-2 pr-4">{r.marketName}</td>
                <td className="py-2 pr-4">{r.employeeName}</td>
                <td className="py-2 pr-4">₹{r.totalAmount.toFixed(2)}</td>
                <td className="py-2 pr-4">{r.paymentMode}</td>
                <td className="py-2 pr-4">{r.status}</td>
                <td className="py-2">
                  <div className="flex items-center gap-1">
                  <Link
                    href={`/receipts/${r.receiptNumber}`}
                    aria-label={`View and print receipt ${r.receiptNumber}`}
                    title="View / Print"
                    className="inline-flex h-11 w-11 items-center justify-center rounded-md text-civic-teal transition-colors hover:bg-teal-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-civic-teal focus-visible:ring-offset-2"
                  >
                    <ActionIconSvg name="view" />
                  </Link>
                  {canDelete && <ActionIconButton icon="delete" label={`Delete receipt ${r.receiptNumber}`} onClick={() => deleteReceipt(r)} />}
                  </div>
                </td>
              </tr>
            ))}
            {data && data.items.length === 0 && (
              <tr><td colSpan={10} className="py-6 text-center text-xs text-slate-400">No receipts found.</td></tr>
            )}
          </tbody>
        </table></div>

        {data && data.total > data.pageSize && (
          <div className="flex justify-between items-center mt-4 text-xs text-slate-500">
            <span>
              Showing {(data.page - 1) * data.pageSize + 1} to {Math.min(data.page * data.pageSize, data.total)} of {data.total} receipts
            </span>
            <div className="flex gap-2">
              <button className="btn-secondary" disabled={page === 1} onClick={() => setPage((p) => p - 1)}>Prev</button>
              <button className="btn-secondary" disabled={page * data.pageSize >= data.total} onClick={() => setPage((p) => p + 1)}>Next</button>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
}
