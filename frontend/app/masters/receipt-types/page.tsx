"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import ActionIconButton from "@/components/ActionIconButton";
import { api, ApiError } from "@/lib/api";
import { useAuth } from "@/lib/auth";

interface ReceiptType {
  receiptTypeId: number;
  typeName: string;
  isActive: boolean;
}

export default function ReceiptTypesMasterPage() {
  const { user } = useAuth();
  const canDelete = user?.role === "SuperAdmin";
  const [receiptTypes, setReceiptTypes] = useState<ReceiptType[]>([]);
  const [form, setForm] = useState({ typeName: "", isActive: true });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  function load() {
    api.get<ReceiptType[]>("/masters/receipt-types?includeInactive=true")
      .then(setReceiptTypes)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load receipt types."));
  }

  useEffect(() => {
    load();
  }, []);

  function resetForm() {
    setForm({ typeName: "", isActive: true });
    setEditingId(null);
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      if (editingId) {
        await api.put(`/masters/receipt-types/${editingId}`, form);
      } else {
        await api.post("/masters/receipt-types", form);
      }
      resetForm();
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save receipt type.");
    } finally {
      setBusy(false);
    }
  }

  function startEdit(receiptType: ReceiptType) {
    setEditingId(receiptType.receiptTypeId);
    setForm({ typeName: receiptType.typeName, isActive: receiptType.isActive });
  }

  async function handleDelete(id: number) {
    if (!window.confirm("Delete this receipt type?")) return;
    setError(null);
    try {
      await api.delete(`/masters/receipt-types/${id}`);
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not delete receipt type.");
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Receipt Types</h1>
      <p className="text-sm text-slate-500 mb-6">
        The receipt-type dropdown is driven directly from these live database rows. Create and maintain the options here.
      </p>

      <form onSubmit={handleSubmit} className="card p-5 mb-6 grid grid-cols-1 md:grid-cols-3 gap-4 items-end">
        <div>
          <label className="label-field">Type Name</label>
          <input className="input-field" value={form.typeName} onChange={(e) => setForm({ ...form, typeName: e.target.value })} required />
        </div>
        <label className="flex items-center gap-2 text-sm text-slate-600">
          <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
          Active
        </label>
        <div className="flex gap-3">
          <button className="btn-primary" disabled={busy}>{busy ? "Saving…" : editingId ? "Update Type" : "Add Type"}</button>
          {editingId && <button type="button" className="btn-secondary" onClick={resetForm}>Cancel</button>}
        </div>
      </form>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <div className="card p-5">
        <div className="responsive-table">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">S.No.</th>
              <th className="py-2 pr-4">Type</th>
              <th className="py-2 pr-4">Active</th>
              <th className="py-2">Actions</th>
            </tr>
          </thead>
          <tbody>
            {receiptTypes.map((receiptType, index) => (
              <tr key={receiptType.receiptTypeId} className="border-b last:border-0">
                <td className="py-2 pr-4">{index + 1}</td>
                <td className="py-2 pr-4">{receiptType.typeName}</td>
                <td className="py-2 pr-4">{receiptType.isActive ? "Yes" : "No"}</td>
                <td className="py-2">
                  <div className="flex items-center gap-1">
                    <ActionIconButton icon="edit" label={`Edit ${receiptType.typeName}`} onClick={() => startEdit(receiptType)} />
                    {canDelete && <ActionIconButton icon="delete" label={`Delete ${receiptType.typeName}`} onClick={() => handleDelete(receiptType.receiptTypeId)} />}
                  </div>
                </td>
              </tr>
            ))}
            {receiptTypes.length === 0 && <tr><td colSpan={4} className="py-6 text-center text-xs text-slate-400">No receipt types configured yet.</td></tr>}
          </tbody>
        </table>
        </div>
      </div>
    </AppShell>
  );
}