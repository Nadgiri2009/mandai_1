"use client";

import { useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";

interface SearchResult {
  customerId: number;
  fullName: string;
  mobileNumber: string;
  email?: string;
  properties: { propertyId: number; otaGaleNo: string; marketName: string; closedAt?: string }[];
  receipts: { receiptNumber: string; issueDate: string; totalAmount: number; status: string }[];
}

export default function CustomersPage() {
  const [search, setSearch] = useState("");
  const [results, setResults] = useState<SearchResult[]>([]);
  const [searched, setSearched] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function runSearch() {
    setBusy(true);
    setError(null);
    setSearched(true);
    try {
      const res = await api.get<SearchResult[]>(`/customers?search=${encodeURIComponent(search)}`);
      setResults(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Search failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Customers</h1>
      <p className="text-sm text-slate-500 mb-6">Global search by name, mobile, email, OTA/Gale, market, or receipt number.</p>

      <div className="mobile-toolbar mb-6 max-w-md sm:flex-row">
        <input
          className="input-field"
          placeholder="Search anything…"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          onKeyDown={(e) => e.key === "Enter" && runSearch()}
        />
        <button className="btn-primary" onClick={runSearch} disabled={busy}>
          Search
        </button>
      </div>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="space-y-4">
        {results.length === 0 && !error && !searched && (
          <div className="card p-4 text-xs text-slate-400">No results yet - search above.</div>
        )}
        {results.length === 0 && !error && searched && (
          <div className="card p-4 text-xs text-slate-400">No matching customers found.</div>
        )}

        {results.map((customer) => (
          <div key={customer.customerId} className="card p-4">
            <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 mb-4">
              <div>
                <p className="text-sm font-semibold">{customer.fullName}</p>
                <p className="text-xs text-slate-500">{customer.mobileNumber}{customer.email ? ` • ${customer.email}` : ""}</p>
              </div>
              <span className="text-xs text-slate-400">{customer.receipts.length} receipts</span>
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <div>
                <p className="text-xs font-semibold uppercase text-slate-500 mb-2">Properties</p>
                {customer.properties.length > 0 ? (
                  <ul className="space-y-2 text-xs">
                    {customer.properties.map((property) => (
                      <li key={property.propertyId}>
                        <div className="font-medium">{property.otaGaleNo}</div>
                        <div className="text-slate-500">{property.marketName}{property.closedAt ? ` • Closed ${new Date(property.closedAt).toLocaleDateString("en-IN")}` : ""}</div>
                      </li>
                    ))}
                  </ul>
                ) : (
                  <p className="text-xs text-slate-400">None on record.</p>
                )}
              </div>

              <div>
                <p className="text-xs font-semibold uppercase text-slate-500 mb-2">Receipt History</p>
                {customer.receipts.length > 0 ? (
                  <div className="space-y-2 text-xs">
                    {customer.receipts.map((receipt) => (
                      <div key={receipt.receiptNumber} className="flex justify-between gap-2 border-b pb-2">
                        <div>
                          <div className="font-mono">{receipt.receiptNumber}</div>
                          <div className="text-slate-500">{new Date(receipt.issueDate).toLocaleDateString("en-IN")}</div>
                        </div>
                        <div className="text-right">
                          <div>₹{receipt.totalAmount.toFixed(2)}</div>
                          <div className="text-slate-500">{receipt.status}</div>
                        </div>
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-xs text-slate-400">No receipts yet.</p>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>
    </AppShell>
  );
}
