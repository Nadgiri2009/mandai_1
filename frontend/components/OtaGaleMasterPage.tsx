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

interface PropertyRow {
  propertyId: number;
  customerId: number;
  customerFullName: string;
  customerMobileNumber: string;
  customerEmail?: string;
  marketId: number;
  marketName: string;
  otaGaleNo: string;
  unitSevakar?: number;
  closedAt?: string;
}

interface OtaGaleMasterPageProps {
  recordType: "ota" | "gale";
}

export default function OtaGaleMasterPage({ recordType }: OtaGaleMasterPageProps) {
  const { user } = useAuth();
  const canDelete = user?.role === "SuperAdmin";
  const [markets, setMarkets] = useState<Market[]>([]);
  const [properties, setProperties] = useState<PropertyRow[]>([]);
  const [propertySearch, setPropertySearch] = useState("");
  const [form, setForm] = useState({
    customerFullName: "",
    customerMobileNumber: "",
    customerEmail: "",
    marketId: "",
    otaGaleNo: "",
    unitSevakar: "",
    closedAt: ""
  });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const title = recordType === "ota" ? "OTA Records" : "Gale Records";
  const description =
    recordType === "ota"
      ? "Add and maintain OTP/Gale records that are used during receipt creation and customer lookups."
      : "Add and maintain Gale records that are part of receipt creation and customer lookups.";

  useEffect(() => {
    api.get<Market[]>("/masters/markets?includeInactive=true").then(setMarkets).catch(() => {});
    loadProperties();
  }, []);

  function loadProperties(search = propertySearch) {
    const qs = new URLSearchParams(search ? { search } : {});
    api.get<PropertyRow[]>(`/masters/properties?${qs.toString()}`).then(setProperties).catch(() => {});
  }

  function resetForm() {
    setForm({ customerFullName: "", customerMobileNumber: "", customerEmail: "", marketId: "", otaGaleNo: "", unitSevakar: "", closedAt: "" });
    setEditingId(null);
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const payload = {
        customerFullName: form.customerFullName,
        customerMobileNumber: form.customerMobileNumber,
        customerEmail: form.customerEmail || null,
        marketId: Number(form.marketId),
        otaGaleNo: form.otaGaleNo,
        unitSevakar: form.unitSevakar ? Number(form.unitSevakar) : null,
        businessTypeId: null,
        educationTypeId: null,
        isHigherEducation: false,
        closedAt: form.closedAt || null
      };
      if (editingId) {
        await api.put(`/masters/properties/${editingId}`, payload);
      } else {
        await api.post("/masters/properties", payload);
      }
      resetForm();
      loadProperties();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : `Could not save ${recordType.toUpperCase()} record.`);
    } finally {
      setBusy(false);
    }
  }

  async function handleDelete(id: number) {
    if (!window.confirm(`Delete this ${recordType.toUpperCase()} record?`)) return;
    setError(null);
    try {
      await api.delete(`/masters/properties/${id}`);
      loadProperties();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Delete failed.");
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">{title}</h1>
      <p className="text-sm text-slate-500 mb-6">{description}</p>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <section className="card p-5 mb-6">
        <div className="flex items-center justify-between gap-4 mb-4">
          <div>
            <h2 className="text-lg font-display font-semibold">{title}</h2>
            <p className="text-xs text-slate-500">Create or edit customer-linked OTA/Gale property records here.</p>
          </div>
          <div className="flex gap-2">
            <input
              className="input-field sm:w-64"
              placeholder="Search customer, market, OTA/Gale number"
              value={propertySearch}
              onChange={(e) => setPropertySearch(e.target.value)}
            />
            <button type="button" className="btn-secondary" onClick={() => loadProperties()}>
              Search
            </button>
          </div>
        </div>

        <form onSubmit={handleSubmit} className="grid grid-cols-1 md:grid-cols-4 gap-4 items-end mb-4">
          <div>
            <label className="label-field">Customer Name</label>
            <input
              className="input-field"
              value={form.customerFullName}
              onChange={(e) => setForm({ ...form, customerFullName: e.target.value })}
              required
            />
          </div>
          <div>
            <label className="label-field">Customer Mobile</label>
            <input
              className="input-field"
              maxLength={10}
              value={form.customerMobileNumber}
              onChange={(e) => setForm({ ...form, customerMobileNumber: e.target.value.replace(/\D/g, "") })}
              required
            />
          </div>
          <div>
            <label className="label-field">Customer Email</label>
            <input
              className="input-field"
              type="email"
              value={form.customerEmail}
              onChange={(e) => setForm({ ...form, customerEmail: e.target.value })}
            />
          </div>
          <div>
            <label className="label-field">Market</label>
            <select
              className="input-field"
              value={form.marketId}
              onChange={(e) => setForm({ ...form, marketId: e.target.value })}
              required
            >
              <option value="">Select market…</option>
              {markets.map((market) => (
                <option key={market.marketId} value={market.marketId}>
                  {market.marketName}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className="label-field">OTA / Gale No.</label>
            <input
              className="input-field"
              value={form.otaGaleNo}
              onChange={(e) => setForm({ ...form, otaGaleNo: e.target.value })}
              required
            />
          </div>
          <div>
            <label className="label-field">Unit Sevakar</label>
            <input
              className="input-field"
              type="number"
              step="0.01"
              value={form.unitSevakar}
              onChange={(e) => setForm({ ...form, unitSevakar: e.target.value })}
            />
          </div>
          <div>
            <label className="label-field">Closed At</label>
            <input
              className="input-field"
              type="date"
              value={form.closedAt}
              onChange={(e) => setForm({ ...form, closedAt: e.target.value })}
            />
          </div>
          <div className="flex gap-3 md:col-span-4">
            <button className="btn-primary" disabled={busy}>
              {busy ? "Saving…" : editingId ? "Update Record" : "Add Record"}
            </button>
            {editingId && (
              <button type="button" className="btn-secondary" onClick={resetForm}>
                Cancel
              </button>
            )}
          </div>
        </form>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[800px] text-sm">
            <thead>
              <tr className="text-left text-xs uppercase text-slate-500 border-b">
                <th className="py-2 pr-4">S.No.</th>
                <th className="py-2 pr-4">OTA/Gale</th>
                <th className="py-2 pr-4">Customer</th>
                <th className="py-2 pr-4">Mobile</th>
                <th className="py-2 pr-4">Email</th>
                <th className="py-2 pr-4">Market</th>
                <th className="py-2 pr-4">Unit Sevakar</th>
                <th className="py-2 pr-4">Closed</th>
                <th className="py-2">Actions</th>
              </tr>
            </thead>
            <tbody>
              {properties.map((property, index) => (
                <tr key={property.propertyId} className="border-b last:border-0">
                  <td className="py-2 pr-4">{index + 1}</td>
                  <td className="py-2 pr-4">{property.otaGaleNo}</td>
                  <td className="py-2 pr-4">{property.customerFullName}</td>
                  <td className="py-2 pr-4 font-mono text-xs">{property.customerMobileNumber}</td>
                  <td className="py-2 pr-4">{property.customerEmail || "-"}</td>
                  <td className="py-2 pr-4">{property.marketName}</td>
                  <td className="py-2 pr-4">{property.unitSevakar ?? "-"}</td>
                  <td className="py-2 pr-4">{property.closedAt ? new Date(property.closedAt).toLocaleDateString("en-IN") : "Open"}</td>
                  <td className="py-2">
                    <div className="flex items-center gap-1">
                    <ActionIconButton
                      icon="edit"
                      label={`Edit ${property.otaGaleNo}`}
                      onClick={() => {
                        setEditingId(property.propertyId);
                        setForm({
                          customerFullName: property.customerFullName,
                          customerMobileNumber: property.customerMobileNumber,
                          customerEmail: property.customerEmail || "",
                          marketId: String(property.marketId),
                          otaGaleNo: property.otaGaleNo,
                          unitSevakar: property.unitSevakar != null ? String(property.unitSevakar) : "",
                          closedAt: property.closedAt ? property.closedAt.slice(0, 10) : ""
                        });
                      }}
                    />
                    {canDelete && <ActionIconButton icon="delete" label={`Delete ${property.otaGaleNo}`} onClick={() => handleDelete(property.propertyId)} />}
                    </div>
                  </td>
                </tr>
              ))}
              {properties.length === 0 && (
                <tr>
                  <td colSpan={9} className="py-6 text-center text-xs text-slate-400">
                    No {recordType.toUpperCase()} records found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>
    </AppShell>
  );
}
