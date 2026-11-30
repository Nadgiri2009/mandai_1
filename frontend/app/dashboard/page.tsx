"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";

interface DashboardSummary {
  todaysCollection: number;
  monthlyCollection: number;
  cashCollection: number;
  onlineCollection: number;
  totalReceipts: number;
  pendingPayments: number;
  employeeWise: { employeeName: string; total: number }[];
  marketWise: { marketName: string; total: number }[];
  recentTransactions: {
    receiptNumber: string;
    customerName: string;
    marketName: string;
    amount: number;
    paymentMode: string;
    status: string;
    issueDate: string;
  }[];
}

function money(n: number) {
  return `₹${n.toLocaleString("en-IN", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

export default function DashboardPage() {
  const [data, setData] = useState<DashboardSummary | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .get<DashboardSummary>("/dashboard/summary")
      .then(setData)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load dashboard."));
  }, []);

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Dashboard</h1>
      <p className="text-sm text-slate-500 mb-6">Live collection figures, computed from issued receipts.</p>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      {!data && !error && <p className="text-sm text-slate-500">Loading…</p>}

      {data && (
        <>
          <div className="mb-8 grid grid-cols-2 gap-3 sm:grid-cols-3 xl:grid-cols-6">
            <Kpi label="Today's Collection" value={money(data.todaysCollection)} tone="teal" />
            <Kpi label="Monthly Collection" value={money(data.monthlyCollection)} tone="blue" />
            <Kpi label="Cash Collection" value={money(data.cashCollection)} tone="green" />
            <Kpi label="Online Collection" value={money(data.onlineCollection)} tone="indigo" />
            <Kpi label="Total Receipts (MTD)" value={data.totalReceipts.toString()} tone="slate" />
            <Kpi label="Pending Payments" value={data.pendingPayments.toString()} tone="amber" />
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-6 mb-8">
            <div className="card p-4 sm:p-5">
              <h2 className="text-sm font-semibold mb-3">Employee-wise Collection (MTD)</h2>
              {data.employeeWise.length === 0 && <p className="text-xs text-slate-400">No receipts issued this month yet.</p>}
              <ul className="space-y-2">
                {data.employeeWise.map((e) => (
                  <BarRow key={e.employeeName} label={e.employeeName} value={e.total} max={data.employeeWise[0]?.total || 1} />
                ))}
              </ul>
            </div>
            <div className="card p-4 sm:p-5">
              <h2 className="text-sm font-semibold mb-3">Market-wise Collection (MTD)</h2>
              {data.marketWise.length === 0 && <p className="text-xs text-slate-400">No receipts issued this month yet.</p>}
              <ul className="space-y-2">
                {data.marketWise.map((m) => (
                  <BarRow key={m.marketName} label={m.marketName} value={m.total} max={data.marketWise[0]?.total || 1} />
                ))}
              </ul>
            </div>
          </div>

          <div className="card p-4 sm:p-5">
            <h2 className="text-sm font-semibold mb-3">Recent Transactions</h2>
            <div className="responsive-table">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b text-left text-xs uppercase text-slate-500">
                    <th className="py-2 pr-4">S.No.</th>
                    <th className="py-2 pr-4">Receipt No.</th>
                    <th className="py-2 pr-4">Date</th>
                    <th className="py-2 pr-4">Customer</th>
                    <th className="py-2 pr-4">Market</th>
                    <th className="py-2 pr-4">Amount</th>
                    <th className="py-2 pr-4">Mode</th>
                    <th className="py-2">Status</th>
                  </tr>
                </thead>
                <tbody>
                  {data.recentTransactions.map((t, index) => (
                    <tr key={t.receiptNumber} className="border-b last:border-0">
                      <td className="py-2 pr-4">{index + 1}</td>
                      <td className="py-2 pr-4 font-mono text-xs">{t.receiptNumber}</td>
                      <td className="py-2 pr-4">{new Date(t.issueDate).toLocaleDateString("en-IN")}</td>
                      <td className="py-2 pr-4">{t.customerName}</td>
                      <td className="py-2 pr-4">{t.marketName}</td>
                      <td className="py-2 pr-4">{money(t.amount)}</td>
                      <td className="py-2 pr-4">{t.paymentMode}</td>
                      <td className="py-2">
                        <StatusBadge status={t.status} />
                      </td>
                    </tr>
                  ))}
                  {data.recentTransactions.length === 0 && (
                    <tr><td colSpan={8} className="py-4 text-center text-xs text-slate-400">No transactions yet.</td></tr>
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
    </AppShell>
  );
}

function Kpi({ label, value, tone }: { label: string; value: string; tone: "teal" | "blue" | "green" | "indigo" | "slate" | "amber" }) {
  const toneStyles = {
    teal: "border-l-civic-teal bg-civic-teal/5",
    blue: "border-l-sky-500 bg-sky-50",
    green: "border-l-emerald-500 bg-emerald-50",
    indigo: "border-l-indigo-500 bg-indigo-50",
    slate: "border-l-slate-500 bg-slate-50",
    amber: "border-l-civic-amber bg-civic-amber/5"
  };
  return (
    <div className={`card border-l-4 p-3 sm:p-4 ${toneStyles[tone]}`}>
      <p className="kpi-label">{label}</p>
      <p className="kpi-value text-lg sm:text-xl">{value}</p>
    </div>
  );
}

function BarRow({ label, value, max }: { label: string; value: number; max: number }) {
  const pct = Math.max(4, Math.round((value / max) * 100));
  return (
    <li>
      <div className="flex justify-between text-xs mb-1">
        <span>{label}</span>
        <span className="text-slate-500">{money(value)}</span>
      </div>
      <div className="h-2 bg-civic-mist rounded-full overflow-hidden">
        <div className="h-full bg-civic-teal rounded-full" style={{ width: `${pct}%` }} />
      </div>
    </li>
  );
}

function StatusBadge({ status }: { status: string }) {
  const styles: Record<string, string> = {
    Paid: "bg-civic-teal/10 text-civic-teal",
    Pending: "bg-civic-amber/10 text-civic-amber",
    Failed: "bg-civic-rose/10 text-civic-rose",
    Void: "bg-slate-200 text-slate-600"
  };
  return <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${styles[status] ?? ""}`}>{status}</span>;
}
