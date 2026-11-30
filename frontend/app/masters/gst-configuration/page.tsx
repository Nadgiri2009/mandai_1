"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import { api, ApiError } from "@/lib/api";

interface Market { marketId: number; marketName: string; }
interface GstConfig {
  configId: number;
  marketId?: number;
  cgstPercent: number;
  sgstPercent: number;
  parvanaFeeAmount: number;
  effectiveFrom: string;
  effectiveTo?: string;
}

export default function GstConfigurationPage() {
  const [markets, setMarkets] = useState<Market[]>([]);
  const [configs, setConfigs] = useState<GstConfig[]>([]);
  const [form, setForm] = useState({
    marketId: "" as number | "",
    cgstPercent: "",
    sgstPercent: "",
    parvanaFeeAmount: "",
    effectiveFrom: new Date().toISOString().slice(0, 10)
  });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  function load() {
    api.get<GstConfig[]>("/masters/gst-configuration").then(setConfigs).catch(() => {});
  }
  useEffect(() => {
    api.get<Market[]>("/masters/markets").then(setMarkets).catch(() => {});
    load();
  }, []);

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    setError(null); setBusy(true);
    try {
      await api.post("/masters/gst-configuration", {
        marketId: form.marketId || null,
        cgstPercent: Number(form.cgstPercent),
        sgstPercent: Number(form.sgstPercent),
        parvanaFeeAmount: Number(form.parvanaFeeAmount),
        effectiveFrom: form.effectiveFrom
      });
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save configuration.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">GST Configuration</h1>
      <p className="text-sm text-slate-500 mb-2 max-w-2xl">
        OTA and Gale receipts calculate 9% SGST and 9% CGST on the base amount. Pheri Parvana receipts keep their fixed ₹5,000 breakdown. Other receipts use the fee and tax rates configured here. Rate-based receipts cannot be issued for a market until a rate is entered here -
        confirm applicability and the correct percentage with your finance/GST officer before adding one
        (see SRS §1 and §17 for why this matters).
      </p>

      <form onSubmit={handleCreate} className="card mb-6 grid grid-cols-1 gap-4 items-end p-5 sm:grid-cols-2 lg:grid-cols-5">
        <div>
          <label className="label-field">Market (blank = global default)</label>
          <select className="input-field" value={form.marketId} onChange={(e) => setForm({ ...form, marketId: e.target.value ? Number(e.target.value) : "" })}>
            <option value="">Global default</option>
            {markets.map((m) => <option key={m.marketId} value={m.marketId}>{m.marketName}</option>)}
          </select>
        </div>
        <div>
          <label className="label-field">CGST %</label>
          <input className="input-field" type="number" step="0.01" value={form.cgstPercent} onChange={(e) => setForm({ ...form, cgstPercent: e.target.value })} required />
        </div>
        <div>
          <label className="label-field">SGST %</label>
          <input className="input-field" type="number" step="0.01" value={form.sgstPercent} onChange={(e) => setForm({ ...form, sgstPercent: e.target.value })} required />
        </div>
        <div>
          <label className="label-field">Other Receipt Parvana Fee (₹)</label>
          <input className="input-field" type="number" step="0.01" value={form.parvanaFeeAmount} onChange={(e) => setForm({ ...form, parvanaFeeAmount: e.target.value })} required />
        </div>
        <div>
          <label className="label-field">Effective From</label>
          <input className="input-field" type="date" value={form.effectiveFrom} onChange={(e) => setForm({ ...form, effectiveFrom: e.target.value })} required />
        </div>
        <button className="btn-primary sm:col-span-2 lg:col-span-1" disabled={busy}>{busy ? "Saving…" : "Save"}</button>
      </form>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-5">
        <div className="responsive-table">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b text-left text-xs uppercase text-slate-500">
                <th className="py-2 pr-4">S.No.</th>
                <th className="py-2 pr-4">Market</th>
                <th className="py-2 pr-4">CGST %</th>
                <th className="py-2 pr-4">SGST %</th>
                <th className="py-2 pr-4">Other Receipt Fee</th>
                <th className="py-2">Effective From</th>
              </tr>
            </thead>
            <tbody>
              {configs.map((c, index) => (
                <tr key={c.configId} className="border-b last:border-0">
                  <td className="py-2 pr-4">{index + 1}</td>
                  <td className="py-2 pr-4">{markets.find((m) => m.marketId === c.marketId)?.marketName ?? "Global"}</td>
                  <td className="py-2 pr-4">{c.cgstPercent}%</td>
                  <td className="py-2 pr-4">{c.sgstPercent}%</td>
                  <td className="py-2 pr-4">₹{c.parvanaFeeAmount}</td>
                  <td className="py-2">{new Date(c.effectiveFrom).toLocaleDateString("en-IN")}</td>
                </tr>
              ))}
              {configs.length === 0 && <tr><td colSpan={6} className="py-6 text-center text-xs text-slate-400">No GST configuration set yet - receipts cannot be issued until one exists.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>
    </AppShell>
  );
}
