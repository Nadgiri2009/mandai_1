"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";
import { exportRowsToExcel, exportRowsToPdf } from "@/lib/reportExport";

interface AuditRow {
  auditLogId: number;
  timestamp: string;
  action: string;
  entityType: string;
  entityId: string;
  userName: string;
  ipAddress?: string | null;
  beforeJson?: string | null;
  afterJson?: string | null;
}
interface AuditResponse { total: number; page: number; pageSize: number; items: AuditRow[]; }
type AuditSnapshot = Record<string, unknown>;

function parseSnapshot(json?: string | null): AuditSnapshot {
  if (!json) return {};
  try {
    const parsed: unknown = JSON.parse(json);
    return parsed !== null && typeof parsed === "object" && !Array.isArray(parsed)
      ? parsed as AuditSnapshot
      : {};
  } catch {
    return {};
  }
}

function snapshotValue(snapshot: AuditSnapshot, key: string): unknown {
  const matchingKey = Object.keys(snapshot).find((candidate) => candidate.toLowerCase() === key.toLowerCase());
  return matchingKey ? snapshot[matchingKey] : undefined;
}

function formatSnapshotValue(value: unknown): string {
  if (value === undefined || value === null || value === "") return "—";
  return typeof value === "string" ? value : JSON.stringify(value) ?? String(value);
}

function changedFields(item: AuditRow) {
  const before = parseSnapshot(item.beforeJson);
  const after = parseSnapshot(item.afterJson);
  const keys = new Set([...Object.keys(before), ...Object.keys(after)]);
  return [...keys]
    .filter((key) => JSON.stringify(before[key]) !== JSON.stringify(after[key]))
    .map((key) => ({ key, before: before[key], after: after[key] }));
}

function receiptNumber(item: AuditRow): string {
  const after = parseSnapshot(item.afterJson);
  const before = parseSnapshot(item.beforeJson);
  return formatSnapshotValue(snapshotValue(after, "ReceiptNumber") ?? snapshotValue(before, "ReceiptNumber"));
}

export default function AuditLogsPage() {
  const [data, setData] = useState<AuditResponse | null>(null);
  const [action, setAction] = useState("");
  const [entityType, setEntityType] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);

  function load(nextPage = page) {
    const qs = new URLSearchParams({ page: String(nextPage), pageSize: "12", ...(action ? { action } : {}), ...(entityType ? { entityType } : {}), ...(from ? { from } : {}), ...(to ? { to } : {}) });
    api.get<AuditResponse>(`/audit-logs?${qs.toString()}`).then(setData).catch((err) => setError(err instanceof ApiError ? err.message : "Could not load audit logs."));
  }

  useEffect(() => { load(1); }, [action, entityType, from, to]);

  function exportData(format: "excel" | "pdf") {
    if (!data) return;
    const rows = data.items.map((item) => ({
      Timestamp: new Date(item.timestamp).toLocaleString("en-IN"),
      Action: item.action,
      Entity: item.entityType,
      "Entity ID": item.entityId,
      "Receipt No.": receiptNumber(item),
      Changes: changedFields(item).map(({ key, before, after }) => `${key}: ${formatSnapshotValue(before)} → ${formatSnapshotValue(after)}`).join("; "),
      User: item.userName,
      IP: item.ipAddress ?? "-"
    }));
    if (format === "excel") exportRowsToExcel(rows, "Audit Logs", `audit-logs-page-${page}.xlsx`);
    else exportRowsToPdf("Audit Logs", ["Timestamp", "Action", "Entity", "Entity ID", "Receipt No.", "Changes", "User", "IP"], rows.map((row) => Object.values(row)), `audit-logs-page-${page}.pdf`);
  }

  return (
    <AppShell>
      <div className="mx-auto w-full max-w-7xl">
        <div className="mb-6 flex flex-col gap-1">
          <h1 className="text-2xl font-display font-semibold text-civic-navy">Audit Logs</h1>
          <p className="text-sm text-slate-500">Issued receipt activity for your authorized markets.</p>
        </div>

        <section className="card mb-6 p-5">
          <div className="mb-4 mobile-toolbar sm:items-center sm:justify-between">
            <div>
              <h2 className="text-sm font-semibold text-slate-700">Filter activity</h2>
              <p className="mt-0.5 text-xs text-slate-500">Use one or more filters to narrow the audit trail.</p>
            </div>
            <span className="rounded-full bg-civic-mist px-3 py-1 text-xs font-medium text-slate-500">12 records per page</span>
          </div>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div><label className="label-field">Action</label><select className="input-field w-full" value={action} onChange={(e) => { setAction(e.target.value); setPage(1); }}><option value="">All actions</option><option value="Create">Create</option><option value="Update">Update</option><option value="Payment">Payment</option><option value="Void">Void</option><option value="Delete">Delete</option></select></div>
            <div><label className="label-field">Entity</label><select className="input-field w-full" value={entityType} onChange={(e) => { setEntityType(e.target.value); setPage(1); }}><option value="">All entities</option><option value="Receipt">Receipt</option><option value="ReceiptType">Receipt Type</option><option value="Payment">Payment</option></select></div>
            <div><label className="label-field">From date</label><input aria-label="From date" className="input-field w-full" type="date" value={from} onChange={(e) => { setFrom(e.target.value); setPage(1); }} /></div>
            <div><label className="label-field">To date</label><input aria-label="To date" className="input-field w-full" type="date" value={to} onChange={(e) => { setTo(e.target.value); setPage(1); }} /></div>
          </div>
          <div className="mt-5 flex flex-wrap justify-end gap-3 border-t border-slate-100 pt-4">
            <button className="btn-primary" onClick={() => { setPage(1); load(1); }}>Search</button>
            <button className="btn-secondary" onClick={() => exportData("excel")} disabled={!data}>Export Excel</button>
            <button className="btn-secondary" onClick={() => exportData("pdf")} disabled={!data}>Export PDF</button>
          </div>
        </section>
      </div>
      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}
      <div className="mx-auto w-full max-w-7xl">
        <div className="card p-5">
          <div className="mb-4 mobile-toolbar border-b border-slate-100 pb-3 sm:items-center sm:justify-between">
            <h2 className="text-sm font-semibold text-slate-700">Activity history</h2>
            {data && <span className="text-xs text-slate-500">{data.total} total records</span>}
          </div>
          <div className="overflow-x-auto">
            <table className="min-w-[1100px] w-full text-sm">
              <thead><tr className="border-b text-left text-[11px] uppercase tracking-wide text-slate-500"><th className="whitespace-nowrap py-3 pr-5">Timestamp</th><th className="py-3 pr-5">Action</th><th className="py-3 pr-5">Entity</th><th className="py-3 pr-5">Entity ID</th><th className="py-3 pr-5">Receipt No.</th><th className="py-3 pr-5">Changes</th><th className="py-3 pr-5">User</th><th className="py-3">IP address</th></tr></thead>
              <tbody>
                {data?.items.map((item) => {
                  const changes = changedFields(item);
                  return <tr key={item.auditLogId} className="border-b last:border-0 align-top"><td className="whitespace-nowrap py-3 pr-5 text-slate-600">{new Date(item.timestamp).toLocaleString("en-IN")}</td><td className="py-3 pr-5"><span className="rounded-full bg-civic-teal/10 px-2.5 py-1 text-xs font-medium text-civic-teal">{item.action}</span></td><td className="py-3 pr-5">{item.entityType}</td><td className="py-3 pr-5 font-mono text-xs text-slate-600">{item.entityId}</td><td className="py-3 pr-5 font-mono text-xs">{receiptNumber(item)}</td><td className="max-w-[360px] py-3 pr-5 text-xs">
                    {changes.length ? <details><summary className="cursor-pointer text-civic-teal">{changes.length} field{changes.length === 1 ? "" : "s"} changed</summary><dl className="mt-2 space-y-2">{changes.map(({ key, before, after }) => <div key={key} className="break-words"><dt className="font-semibold text-slate-700">{key}</dt><dd className="text-slate-500"><span className="font-medium">Before:</span> {formatSnapshotValue(before)}</dd><dd className="text-slate-500"><span className="font-medium">After:</span> {formatSnapshotValue(after)}</dd></div>)}</dl></details> : <span className="text-slate-400">No snapshot changes</span>}
                  </td><td className="py-3 pr-5">{item.userName}</td><td className="py-3 text-xs text-slate-500">{item.ipAddress ?? "-"}</td></tr>;
                })}
                {data && data.items.length === 0 && <tr><td colSpan={8} className="py-10 text-center text-xs text-slate-400">No audit records found.</td></tr>}
              </tbody>
            </table>
          </div>
          {data && data.total > data.pageSize && <div className="mt-5 flex items-center justify-between border-t border-slate-100 pt-4 text-xs text-slate-500"><span>Page {data.page} of {Math.ceil(data.total / data.pageSize)}</span><div className="flex gap-2"><button className="btn-secondary" disabled={page === 1} onClick={() => { setPage(page - 1); load(page - 1); }}>Previous</button><button className="btn-secondary" disabled={page * data.pageSize >= data.total} onClick={() => { setPage(page + 1); load(page + 1); }}>Next</button></div></div>}
        </div>
      </div>
    </AppShell>
  );
}
