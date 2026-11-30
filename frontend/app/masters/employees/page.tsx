"use client";

import { useEffect, useState } from "react";
import AppShell from "@/components/AppShell";
import ActionIconButton from "@/components/ActionIconButton";
import { api, ApiError } from "@/lib/api";
import { useAuth } from "@/lib/auth";

interface Employee {
  userId: number;
  fullName: string;
  mobileNumber: string;
  roleId: number;
  roleName: string;
  isActive: boolean;
  marketIds: number[];
}

interface Market {
  marketId: number;
  marketName: string;
  marketCode: string;
  isActive: boolean;
}

interface RoleOption {
  roleId: number;
  roleName: string;
}

export default function EmployeesMasterPage() {
  const { user } = useAuth();
  const canDelete = user?.role === "SuperAdmin";
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [markets, setMarkets] = useState<Market[]>([]);
  const [roles, setRoles] = useState<RoleOption[]>([]);
  const [form, setForm] = useState({ fullName: "", mobileNumber: "", roleId: "", isActive: true });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [assignmentBusy, setAssignmentBusy] = useState<number | null>(null);

  function resetForm() {
    setForm({ fullName: "", mobileNumber: "", roleId: "", isActive: true });
    setEditingId(null);
  }

  function load() {
    api.get<Employee[]>("/masters/employees").then(setEmployees).catch((err) => setError(err instanceof ApiError ? err.message : "Could not load employees."));
    api.get<RoleOption[]>("/masters/user-roles").then(setRoles).catch(() => {});
    api.get<Market[]>("/masters/markets?includeInactive=false").then(setMarkets).catch(() => {});
  }

  useEffect(() => {
    load();
  }, []);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const payload = {
        fullName: form.fullName.trim(),
        mobileNumber: form.mobileNumber.trim(),
        roleId: Number(form.roleId),
        isActive: form.isActive
      };
      if (editingId) {
        await api.put(`/masters/employees/${editingId}`, payload);
      } else {
        await api.post("/masters/employees", payload);
      }
      resetForm();
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save user.");
    } finally {
      setBusy(false);
    }
  }

  function startEdit(employee: Employee) {
    if (employee.roleName === "Admin" || employee.roleName === "SuperAdmin") return;
    setEditingId(employee.userId);
    setForm({
      fullName: employee.fullName,
      mobileNumber: employee.mobileNumber,
      roleId: String(employee.roleId),
      isActive: employee.isActive
    });
  }

  async function saveAssignments(employee: Employee, event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setAssignmentBusy(employee.userId);
    const marketIds = Array.from(new FormData(event.currentTarget).getAll("marketId")).map(Number);
    try {
      await api.put(`/masters/employees/${employee.userId}/market-assignments`, { marketIds });
      load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save market assignments.");
    } finally {
      setAssignmentBusy(null);
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Employees</h1>
      <p className="text-sm text-slate-500 mb-6">
        All users with system access are stored live in SQL Server. Create and maintain employee or auditor accounts here; the reserved admin mobile remains managed by the system.
      </p>

      <form onSubmit={handleSubmit} className="card p-5 mb-6 grid grid-cols-1 md:grid-cols-4 gap-4 items-end">
        <div>
          <label className="label-field">Full Name</label>
          <input className="input-field" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
        </div>
        <div>
          <label className="label-field">Mobile Number</label>
          <input className="input-field" maxLength={10} value={form.mobileNumber} onChange={(e) => setForm({ ...form, mobileNumber: e.target.value.replace(/\D/g, "") })} required />
        </div>
        <div>
          <label className="label-field">Role</label>
          <select className="input-field" value={form.roleId} onChange={(e) => setForm({ ...form, roleId: e.target.value })} required>
            <option value="">Select role…</option>
            {roles.map((role) => <option key={role.roleId} value={role.roleId}>{role.roleName}</option>)}
          </select>
        </div>
        <label className="flex items-center gap-2 text-sm text-slate-600">
          <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
          Active
        </label>
        <div className="md:col-span-4 flex gap-3">
          <button className="btn-primary" disabled={busy}>{busy ? "Saving…" : editingId ? "Update User" : "Add User"}</button>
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
              <th className="py-2 pr-4">Name</th>
              <th className="py-2 pr-4">Mobile</th>
              <th className="py-2 pr-4">Role</th>
              <th className="py-2 pr-4">Assigned Markets</th>
              <th className="py-2 pr-4">Active</th>
              <th className="py-2">Actions</th>
            </tr>
          </thead>
          <tbody>
            {employees.map((e, index) => (
              <tr key={e.userId} className="border-b last:border-0">
                <td className="py-2 pr-4">{index + 1}</td>
                <td className="py-2 pr-4">{e.fullName}</td>
                <td className="py-2 pr-4 font-mono text-xs">{e.mobileNumber}</td>
                <td className="py-2 pr-4">{e.roleName}</td>
                <td className="py-2 pr-4">
                  {e.roleName === "Admin" || e.roleName === "SuperAdmin" ? (
                    <span className="text-xs text-slate-400">All markets</span>
                  ) : (
                    <form className="flex flex-wrap items-center gap-x-3 gap-y-1" onSubmit={(event) => saveAssignments(e, event)}>
                      {markets.map((market) => (
                        <label key={market.marketId} className="flex items-center gap-1 text-xs text-slate-600">
                          <input type="checkbox" name="marketId" value={market.marketId} defaultChecked={e.marketIds?.includes(market.marketId)} />
                          {market.marketName}
                        </label>
                      ))}
                      <ActionIconButton
                        icon="save"
                        label={assignmentBusy === e.userId ? `Saving market assignments for ${e.fullName}` : `Save market assignments for ${e.fullName}`}
                        type="submit"
                        disabled={assignmentBusy === e.userId}
                      />
                    </form>
                  )}
                </td>
                <td className="py-2 pr-4">{e.isActive ? "Yes" : "No"}</td>
                <td className="py-2">
                  {(e.roleName === "Admin" || e.roleName === "SuperAdmin") ? (
                    <span className="text-xs text-slate-400">Reserved</span>
                  ) : (
                    <div className="flex items-center gap-1">
                      <ActionIconButton icon="edit" label={`Edit ${e.fullName}`} onClick={() => startEdit(e)} />
                      {canDelete && <ActionIconButton icon="delete" label={`Delete ${e.fullName}`} onClick={async () => {
                        if (!window.confirm("Delete this user?")) return;
                        setError(null);
                        try {
                          await api.delete(`/masters/employees/${e.userId}`);
                          load();
                        } catch (err) {
                          setError(err instanceof ApiError ? err.message : "Could not delete user.");
                        }
                      }} />}
                    </div>
                  )}
                </td>
              </tr>
            ))}
            {employees.length === 0 && !error && (
              <tr><td colSpan={7} className="py-6 text-center text-xs text-slate-400">No employees found.</td></tr>
            )}
          </tbody>
        </table>
        </div>
      </div>
    </AppShell>
  );
}
