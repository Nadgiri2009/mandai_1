"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import ActionIconButton from "@/components/ActionIconButton";
import { api, ApiError } from "@/lib/api";
import { useAuth } from "@/lib/auth";

interface Market {
  marketId: number;
  marketCode: string;
  marketName: string;
  marketNameMr?: string;
  address?: string;
  ward?: string;
  isActive: boolean;
}

export default function MarketsMasterPage() {
  const { user } = useAuth();
  const canDelete = user?.role === "SuperAdmin";
  const [markets, setMarkets] = useState<Market[]>([]);
  const [form, setForm] = useState({ marketCode: "", marketName: "", marketNameMr: "", address: "", ward: "" });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  function load() {
    api.get<Market[]>("/masters/markets").then(setMarkets).catch(() => {});
  }
  useEffect(load, []);

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    setError(null); setBusy(true);
    try {
      const payload = { ...form, marketCode: form.marketCode.toUpperCase(), isActive: true };
      if (editingId) {
        await api.put(`/masters/markets/${editingId}`, payload);
      } else {
        await api.post("/masters/markets", payload);
      }
      setForm({ marketCode: "", marketName: "", marketNameMr: "", address: "", ward: "" });
      setEditingId(null);
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save market.");
    } finally {
      setBusy(false);
    }
  }

  async function handleDelete(id: number) {
    if (!window.confirm("Delete this market?")) return;
    setError(null);
    try {
      await api.delete(`/masters/markets/${id}`);
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not delete market.");
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Markets</h1>
      <p className="text-sm text-slate-500 mb-6">
        No markets are pre-loaded. Add each real mandai here before it can be used at the receipt counter.
      </p>

      <form onSubmit={handleCreate} className="card mb-6 grid grid-cols-1 gap-4 items-end p-5 sm:grid-cols-2 lg:grid-cols-3">
        <div>
          <label className="label-field">Market Code</label>
          <input className="input-field" value={form.marketCode} onChange={(e) => setForm({ ...form, marketCode: e.target.value.toUpperCase() })} required />
        </div>
        <div>
          <label className="label-field">Market Name</label>
          <input className="input-field" value={form.marketName} onChange={(e) => setForm({ ...form, marketName: e.target.value })} required />
        </div>
        <div>
          <label className="label-field">Market Name (Marathi)</label>
          <input className="input-field" value={form.marketNameMr} onChange={(e) => setForm({ ...form, marketNameMr: e.target.value })} />
        </div>
        <div>
          <label className="label-field">Ward</label>
          <input className="input-field" value={form.ward} onChange={(e) => setForm({ ...form, ward: e.target.value })} />
        </div>
        <div className="sm:col-span-2">
          <label className="label-field">Address</label>
          <input className="input-field" value={form.address} onChange={(e) => setForm({ ...form, address: e.target.value })} />
        </div>
        <button className="btn-primary w-full sm:w-auto" disabled={busy}>{busy ? "Saving…" : editingId ? "Update Market" : "Add Market"}</button>
        {editingId && (
          <button type="button" className="btn-secondary" onClick={() => {
            setEditingId(null);
            setForm({ marketCode: "", marketName: "", marketNameMr: "", address: "", ward: "" });
          }}>
            Cancel
          </button>
        )}
      </form>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-5">
        <div className="responsive-table">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b text-left text-xs uppercase text-slate-500">
                <th className="py-2 pr-4">S.No.</th>
                <th className="py-2 pr-4">Code</th>
                <th className="py-2 pr-4">Name</th>
                <th className="py-2 pr-4">Ward</th>
                <th className="py-2 pr-4">Active</th>
                <th className="py-2">Actions</th>
              </tr>
            </thead>
            <tbody>
              {markets.map((m, index) => (
                <tr key={m.marketId} className="border-b last:border-0">
                  <td className="py-2 pr-4">{index + 1}</td>
                  <td className="py-2 pr-4 font-mono text-xs">{m.marketCode}</td>
                  <td className="py-2 pr-4">{m.marketName}</td>
                  <td className="py-2 pr-4">{m.ward}</td>
                  <td className="py-2 pr-4">{m.isActive ? "Yes" : "No"}</td>
                  <td className="py-2">
                    <div className="flex items-center gap-1">
                    <ActionIconButton icon="edit" label={`Edit ${m.marketName}`} onClick={() => {
                      setEditingId(m.marketId);
                      setForm({ marketCode: m.marketCode, marketName: m.marketName, marketNameMr: m.marketNameMr ?? "", address: m.address ?? "", ward: m.ward ?? "" });
                    }} />
                    {canDelete && <ActionIconButton icon="delete" label={`Delete ${m.marketName}`} onClick={() => handleDelete(m.marketId)} />}
                    </div>
                  </td>
                </tr>
              ))}
              {markets.length === 0 && <tr><td colSpan={6} className="py-6 text-center text-xs text-slate-400">No markets configured yet.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>
    </AppShell>
  );
}
