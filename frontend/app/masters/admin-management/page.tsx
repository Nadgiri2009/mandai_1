"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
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

interface RoleOption {
  roleId: number;
  roleName: string;
}

interface Employee {
  userId: number;
  fullName: string;
  mobileNumber: string;
  roleId: number;
  roleName: string;
  isActive: boolean;
  email?: string | null;
  marketIds: number[];
}

interface Permit {
  permitId: number; customer: { fullName: string; mobileNumber: string };
  marketId: number; market: { marketName: string }; businessType: string;
  dateFrom: string; dateTo: string; receiptNumber?: string | null;
}

interface ReceiptType {
  receiptTypeId: number;
  typeName: string;
  isActive: boolean;
  fixedBaseAmount?: number | null;
  fixedSGSTAmount?: number | null;
  fixedCGSTAmount?: number | null;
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

type ManagementSection = "employees" | "markets" | "receiptTypes" | "pheriParvanaAmount" | "ota" | "gale" | "marketOfficers" | "pheriParvana";

function isPheriReceiptType(typeName: string) {
  return ["receipt", "pheri parvana", "feri parvana"].includes(typeName.trim().toLowerCase());
}

function formatRupees(amount: number) {
  return `₹${amount.toLocaleString("en-IN", { maximumFractionDigits: 2 })}`;
}

function isManagementSection(value: string | null): value is ManagementSection {
  return value !== null && [
    "employees",
    "markets",
    "receiptTypes",
    "pheriParvanaAmount",
    "ota",
    "gale",
    "marketOfficers",
    "pheriParvana"
  ].some((section) => section === value);
}

function todayIso() {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}-${String(now.getDate()).padStart(2, "0")}`;
}

function addYear(value: string) {
  if (!value) return "";
  const [year, month, day] = value.split("-").map(Number);
  const targetYear = year + 1;
  const targetDay = month === 2 && day === 29 && !isLeapYear(targetYear) ? 28 : day;
  return `${targetYear}-${String(month).padStart(2, "0")}-${String(targetDay).padStart(2, "0")}`;
}

function isLeapYear(year: number) {
  return year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);
}

export default function AdminManagementPage() {
  const router = useRouter();
  const { user } = useAuth();
  const canDelete = user?.role === "SuperAdmin";
  const [markets, setMarkets] = useState<Market[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [roles, setRoles] = useState<RoleOption[]>([]);
  const [receiptTypes, setReceiptTypes] = useState<ReceiptType[]>([]);
  const [properties, setProperties] = useState<PropertyRow[]>([]);
  const [permits, setPermits] = useState<Permit[]>([]);

  const [marketSearch, setMarketSearch] = useState("");
  const [employeeSearch, setEmployeeSearch] = useState("");
  const [receiptTypeSearch, setReceiptTypeSearch] = useState("");
  const [propertySearch, setPropertySearch] = useState("");
  const [permitSearch, setPermitSearch] = useState("");

  const [marketForm, setMarketForm] = useState({ marketCode: "", marketName: "", marketNameMr: "", address: "", ward: "", isActive: true });
  const [employeeForm, setEmployeeForm] = useState({ fullName: "", mobileNumber: "", email: "", roleId: "", isActive: true });
  const [receiptTypeForm, setReceiptTypeForm] = useState({ typeName: "", isActive: true });
  const [fixedAmountReceiptTypeId, setFixedAmountReceiptTypeId] = useState("");
  const [fixedAmountForm, setFixedAmountForm] = useState({ baseAmount: "4100", sgstAmount: "450", cgstAmount: "450" });
  const [fixedAmountSaved, setFixedAmountSaved] = useState(false);
  const [propertyForm, setPropertyForm] = useState({ customerFullName: "", customerMobileNumber: "", customerEmail: "", marketId: "", otaGaleNo: "", unitSevakar: "", closedAt: "" });
  const [permitForm, setPermitForm] = useState({ applicantFullName: "", applicantMobileNumber: "", applicantAddress: "", marketId: "", businessType: "", dateFrom: "" });

  const [editingMarketId, setEditingMarketId] = useState<number | null>(null);
  const [editingEmployeeId, setEditingEmployeeId] = useState<number | null>(null);
  const [editingReceiptTypeId, setEditingReceiptTypeId] = useState<number | null>(null);
  const [editingPropertyId, setEditingPropertyId] = useState<number | null>(null);
  const [editingPermitId, setEditingPermitId] = useState<number | null>(null);

  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [section, setSection] = useState<ManagementSection>("employees");
  const pheriReceiptTypes = receiptTypes.filter((receiptType) => isPheriReceiptType(receiptType.typeName));
  const selectedPheriReceiptType = pheriReceiptTypes.find((receiptType) => String(receiptType.receiptTypeId) === fixedAmountReceiptTypeId);
  const fixedAmountTotal = Number(fixedAmountForm.baseAmount || 0) + Number(fixedAmountForm.sgstAmount || 0) + Number(fixedAmountForm.cgstAmount || 0);

  useEffect(() => {
    function syncSectionFromLocation() {
      const params = new URLSearchParams(window.location.search);
      const querySection = params.get("section");
      setSection(isManagementSection(querySection) ? querySection : "employees");
    }
    function handleSectionChange(event: Event) {
      const requestedSection = (event as CustomEvent<string>).detail;
      if (isManagementSection(requestedSection)) setSection(requestedSection);
    }

    syncSectionFromLocation();
    window.addEventListener("popstate", syncSectionFromLocation);
    window.addEventListener("mandai:master-section-change", handleSectionChange);

    api.get<RoleOption[]>("/masters/user-roles").then(setRoles).catch(() => {});
    loadMarkets();
    loadEmployees();
    loadReceiptTypes();
    loadProperties();
    loadPermits();
    return () => {
      window.removeEventListener("popstate", syncSectionFromLocation);
      window.removeEventListener("mandai:master-section-change", handleSectionChange);
    };
  }, []);

  useEffect(() => {
    if (!pheriReceiptTypes.length) {
      setFixedAmountReceiptTypeId("");
      return;
    }
    if (!pheriReceiptTypes.some((receiptType) => String(receiptType.receiptTypeId) === fixedAmountReceiptTypeId)) {
      setFixedAmountReceiptTypeId(String(pheriReceiptTypes[0].receiptTypeId));
    }
  }, [receiptTypes, fixedAmountReceiptTypeId]);

  useEffect(() => {
    if (!selectedPheriReceiptType) return;
    setFixedAmountForm({
      baseAmount: String(selectedPheriReceiptType.fixedBaseAmount ?? 4100),
      sgstAmount: String(selectedPheriReceiptType.fixedSGSTAmount ?? 450),
      cgstAmount: String(selectedPheriReceiptType.fixedCGSTAmount ?? 450)
    });
  }, [selectedPheriReceiptType?.receiptTypeId, selectedPheriReceiptType?.fixedBaseAmount, selectedPheriReceiptType?.fixedSGSTAmount, selectedPheriReceiptType?.fixedCGSTAmount]);

  useEffect(() => {
    if (typeof window === "undefined") return;
    const params = new URLSearchParams(window.location.search);
    params.set("section", section);
    const newUrl = `/masters/admin-management?${params.toString()}`;
    window.history.replaceState(null, "", newUrl);
  }, [section]);

  function loadMarkets(search = marketSearch) {
    const qs = new URLSearchParams({ includeInactive: "true", ...(search ? { search } : {}) });
    api.get<Market[]>(`/masters/markets?${qs.toString()}`).then(setMarkets).catch(() => {});
  }

  function loadEmployees(search = employeeSearch) {
    const qs = new URLSearchParams(search ? { search } : {});
    api.get<Employee[]>(`/masters/employees?${qs.toString()}`).then(setEmployees).catch(() => {});
  }

  function loadReceiptTypes(search = receiptTypeSearch) {
    const qs = new URLSearchParams({ includeInactive: "true", ...(search ? { search } : {}) });
    api.get<ReceiptType[]>(`/masters/receipt-types?${qs.toString()}`).then(setReceiptTypes)
      .catch((err) => setError(err instanceof ApiError ? err.message : "Could not load receipt types."));
  }

  function loadProperties(search = propertySearch) {
    const qs = new URLSearchParams(search ? { search } : {});
    api.get<PropertyRow[]>(`/masters/properties?${qs.toString()}`).then(setProperties).catch(() => {});
  }

  function loadPermits(search = permitSearch) {
    const qs = new URLSearchParams({ ...(search ? { search } : {}) });
    api.get<Permit[]>(`/masters/feri-parvana/records?${qs.toString()}`).then(setPermits).catch(() => {});
  }

  function resetMarketForm() {
    setMarketForm({ marketCode: "", marketName: "", marketNameMr: "", address: "", ward: "", isActive: true });
    setEditingMarketId(null);
  }

  function resetEmployeeForm() {
    setEmployeeForm({ fullName: "", mobileNumber: "", email: "", roleId: "", isActive: true });
    setEditingEmployeeId(null);
  }

  function resetReceiptTypeForm() {
    setReceiptTypeForm({ typeName: "", isActive: true });
    setEditingReceiptTypeId(null);
  }

  function resetPropertyForm() {
    setPropertyForm({ customerFullName: "", customerMobileNumber: "", customerEmail: "", marketId: "", otaGaleNo: "", unitSevakar: "", closedAt: "" });
    setEditingPropertyId(null);
  }

  function resetPermitForm() {
    setPermitForm({ applicantFullName: "", applicantMobileNumber: "", applicantAddress: "", marketId: "", businessType: "", dateFrom: "" });
    setEditingPermitId(null);
  }

  async function handleMarketSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy("market");
    try {
      const payload = { ...marketForm, marketCode: marketForm.marketCode.toUpperCase() };
      if (editingMarketId) await api.put(`/masters/markets/${editingMarketId}`, payload);
      else await api.post("/masters/markets", payload);
      resetMarketForm();
      loadMarkets();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save market.");
    } finally {
      setBusy(null);
    }
  }

  async function handleEmployeeSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy("employee");
    try {
      const payload = { ...employeeForm, roleId: Number(employeeForm.roleId), email: employeeForm.email.trim() || null };
      if (editingEmployeeId) await api.put(`/masters/employees/${editingEmployeeId}`, payload);
      else await api.post("/masters/employees", payload);
      resetEmployeeForm();
      loadEmployees();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save user.");
    } finally {
      setBusy(null);
    }
  }

  async function handleReceiptTypeSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy("receiptType");
    try {
      if (editingReceiptTypeId) await api.put(`/masters/receipt-types/${editingReceiptTypeId}`, receiptTypeForm);
      else await api.post("/masters/receipt-types", receiptTypeForm);
      resetReceiptTypeForm();
      loadReceiptTypes();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save receipt type.");
    } finally {
      setBusy(null);
    }
  }

  async function handleFixedAmountSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!selectedPheriReceiptType) {
      setError("Select a Pheri Parvana receipt type.");
      return;
    }
    setError(null);
    setFixedAmountSaved(false);
    setBusy("fixedAmounts");
    try {
      await api.put(`/masters/receipt-types/${selectedPheriReceiptType.receiptTypeId}/fixed-amounts`, {
        fixedBaseAmount: Number(fixedAmountForm.baseAmount),
        fixedSGSTAmount: Number(fixedAmountForm.sgstAmount),
        fixedCGSTAmount: Number(fixedAmountForm.cgstAmount)
      });
      setFixedAmountSaved(true);
      loadReceiptTypes();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save Pheri Parvana amounts.");
    } finally {
      setBusy(null);
    }
  }

  async function handlePropertySubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy("property");
    try {
      const payload = {
        customerFullName: propertyForm.customerFullName,
        customerMobileNumber: propertyForm.customerMobileNumber,
        customerEmail: propertyForm.customerEmail || null,
        marketId: Number(propertyForm.marketId),
        otaGaleNo: propertyForm.otaGaleNo,
        unitSevakar: propertyForm.unitSevakar ? Number(propertyForm.unitSevakar) : null,
        businessTypeId: null,
        educationTypeId: null,
        isHigherEducation: false,
        closedAt: propertyForm.closedAt || null
      };
      if (editingPropertyId) await api.put(`/masters/properties/${editingPropertyId}`, payload);
      else await api.post("/masters/properties", payload);
      resetPropertyForm();
      loadProperties();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save OTA/Gale record.");
    } finally {
      setBusy(null);
    }
  }

  async function handlePermitSubmit(e: React.FormEvent) {
    e.preventDefault(); setError(null); setBusy("permit");
    try {
      const payload = { ...permitForm, marketId: Number(permitForm.marketId) };
      if (editingPermitId) await api.put(`/masters/feri-parvana/records/${editingPermitId}`, payload);
      else await api.post("/masters/feri-parvana/records", payload);
      resetPermitForm(); loadPermits();
    } catch (err) { setError(err instanceof ApiError ? err.message : "Could not save Receipt record."); }
    finally { setBusy(null); }
  }

  async function handleDelete(path: string, reload: () => void, message: string) {
    if (!window.confirm(message)) return;
    setError(null);
    try {
      await api.delete(path);
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Delete failed.");
    }
  }

  return (
    <AppShell>
      <h1 className="text-xl font-display font-semibold mb-1">Master Management</h1>
      <p className="text-sm text-slate-500 mb-6">
        Centralized live management for the current SQL-backed master data used by the system. Employee email is not included here because the existing schema does not store an employee email field.
      </p>

      {error && <p className="text-civic-rose text-sm mb-4">{error}</p>}

      <section className="card p-5 mb-6 flex flex-wrap items-end gap-4">
        <div>
          <h2 className="text-lg font-display font-semibold">Master Management</h2>
          <p className="text-xs text-slate-500">Choose the master entity to manage. CRUD actions remain available for each section.</p>
        </div>
        <div className="w-full md:w-80">
          <label className="label-field">Select section</label>
          <select className="input-field w-full" value={section} onChange={(e) => {
            const nextSection = e.target.value as ManagementSection;
            setSection(nextSection);
            window.dispatchEvent(new CustomEvent("mandai:master-section-change", { detail: nextSection }));
          }}>
            <option value="employees">Employees</option>
            <option value="markets">Markets</option>
            <option value="receiptTypes">Receipt Types</option>
            <option value="pheriParvanaAmount">Pheri Parvana Amount</option>
            <option value="ota">Ota</option>
            <option value="gale">Gale</option>
            <option value="marketOfficers">Market Officers</option>
            <option value="pheriParvana">Receipt</option>
          </select>
        </div>
      </section>

      {section === "marketOfficers" && (
      <section className="card p-5 mb-6">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between">
          <div><h2 className="text-lg font-display font-semibold">Market Officers</h2><p className="text-xs text-slate-500">Manage officer accounts, status, and market access.</p></div>
          <div className="flex items-center gap-2"><input className="input-field sm:w-64" placeholder="Search name or mobile" value={employeeSearch} onChange={(e) => setEmployeeSearch(e.target.value)} /><ActionIconButton icon="search" label="Search market officers" onClick={() => loadEmployees()} /></div>
        </div>
        <form onSubmit={handleEmployeeSubmit} className="grid grid-cols-1 md:grid-cols-4 gap-4 items-end mb-4">
          <div><label className="label-field">Full Name</label><input className="input-field" value={employeeForm.fullName} onChange={(e) => setEmployeeForm({ ...employeeForm, fullName: e.target.value })} required /></div>
          <div><label className="label-field">Mobile Number</label><input className="input-field" maxLength={10} value={employeeForm.mobileNumber} onChange={(e) => setEmployeeForm({ ...employeeForm, mobileNumber: e.target.value.replace(/\D/g, "") })} required /></div>
          <div><label className="label-field">Email</label><input className="input-field" type="email" value={employeeForm.email} onChange={(e) => setEmployeeForm({ ...employeeForm, email: e.target.value })} /></div>
          <div><label className="label-field">Role</label><select className="input-field" value={employeeForm.roleId || String(roles.find((r) => r.roleName === "Market Officer")?.roleId ?? "")} onChange={(e) => setEmployeeForm({ ...employeeForm, roleId: e.target.value })} required><option value="">Select role...</option>{roles.filter((r) => r.roleName === "Market Officer").map((r) => <option key={r.roleId} value={r.roleId}>{r.roleName}</option>)}</select></div>
          <label className="flex items-center gap-2 text-sm text-slate-600"><input type="checkbox" checked={employeeForm.isActive} onChange={(e) => setEmployeeForm({ ...employeeForm, isActive: e.target.checked })} />Active</label>
          <div className="md:col-span-4 flex gap-3"><button className="btn-primary" disabled={busy === "employee"}>{busy === "employee" ? "Saving..." : editingEmployeeId ? "Update Officer" : "Add Officer"}</button>{editingEmployeeId && <button type="button" className="btn-secondary" onClick={resetEmployeeForm}>Cancel</button>}</div>
        </form>
        <div className="responsive-table"><table className="w-full text-sm"><thead><tr className="text-left text-xs uppercase text-slate-500 border-b"><th className="py-2 pr-4">S.No.</th><th className="py-2 pr-4">Market</th><th className="py-2 pr-4">Name</th><th className="py-2 pr-4">Mobile</th><th className="py-2 pr-4">Email</th><th className="py-2 pr-4">Status</th><th className="py-2">Actions</th></tr></thead><tbody>
          {employees.filter((e) => e.roleName === "Market Officer").map((employee, index) => <tr key={employee.userId} className="border-b last:border-0"><td className="py-2 pr-4">{index + 1}</td><td className="py-2 pr-4">{employee.marketIds?.map((id) => markets.find((market) => market.marketId === id)?.marketName).filter(Boolean).join(", ") || "Not assigned"}</td><td className="py-2 pr-4">{employee.fullName}</td><td className="py-2 pr-4 font-mono text-xs">{employee.mobileNumber}</td><td className="py-2 pr-4">{employee.email || "-"}</td><td className="py-2 pr-4">{employee.isActive ? "Active" : "Inactive"}</td><td className="py-2"><div className="flex items-center gap-1"><ActionIconButton icon="edit" label={`Edit ${employee.fullName}`} onClick={() => { setEditingEmployeeId(employee.userId); setEmployeeForm({ fullName: employee.fullName, mobileNumber: employee.mobileNumber, email: employee.email ?? "", roleId: String(employee.roleId), isActive: employee.isActive }); }} />{canDelete && <ActionIconButton icon="delete" label={`Delete ${employee.fullName}`} onClick={() => handleDelete(`/masters/employees/${employee.userId}`, () => loadEmployees(), "Delete this officer?")} />}</div></td></tr>)}
          {employees.filter((e) => e.roleName === "Market Officer").length === 0 && <tr><td colSpan={7} className="py-6 text-center text-xs text-slate-400">No market officers found.</td></tr>}
        </tbody></table></div>
      </section>
      )}

      {section === "pheriParvana" && (
      <section className="card p-5 mb-6">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between"><div><h2 className="text-lg font-display font-semibold">Receipt</h2><p className="text-xs text-slate-500">Manage applicant details used for Receipt receipts.</p></div><div className="flex items-center gap-2"><input className="input-field sm:w-56" placeholder="Search applicant, mobile, business" value={permitSearch} onChange={(e) => setPermitSearch(e.target.value)} /><ActionIconButton icon="search" label="Search Receipt records" onClick={() => loadPermits()} /></div></div>
        <form onSubmit={handlePermitSubmit} className="grid grid-cols-1 md:grid-cols-4 gap-4 items-end mb-5">
          <div><label className="label-field">Customer Name</label><input className="input-field" value={permitForm.applicantFullName} onChange={(e) => setPermitForm({ ...permitForm, applicantFullName: e.target.value })} required /></div>
          <div><label className="label-field">Applicant Mobile</label><input className="input-field" maxLength={10} value={permitForm.applicantMobileNumber} onChange={(e) => setPermitForm({ ...permitForm, applicantMobileNumber: e.target.value.replace(/\D/g, "") })} required /></div>
          <div><label className="label-field">Applicant Address</label><input className="input-field" value={permitForm.applicantAddress} onChange={(e) => setPermitForm({ ...permitForm, applicantAddress: e.target.value })} maxLength={500} required /></div>
          <div><label className="label-field">Market</label><select className="input-field" value={permitForm.marketId} onChange={(e) => setPermitForm({ ...permitForm, marketId: e.target.value })} required><option value="">Select market...</option>{markets.filter((m) => m.isActive).map((m) => <option key={m.marketId} value={m.marketId}>{m.marketName}</option>)}</select></div>
          <div><label className="label-field">Business Type</label><input className="input-field" value={permitForm.businessType} onChange={(e) => setPermitForm({ ...permitForm, businessType: e.target.value })} maxLength={150} required /></div>
          <div><label className="label-field">Date From</label><input className="input-field" type="date" min={todayIso()} value={permitForm.dateFrom} onChange={(e) => setPermitForm({ ...permitForm, dateFrom: e.target.value })} required /></div>
          <div><label className="label-field">Valid To</label><input className="input-field bg-slate-100" type="date" value={addYear(permitForm.dateFrom)} readOnly /></div>
          <div className="md:col-span-4 flex gap-3"><button className="btn-primary" disabled={busy === "permit"}>{busy === "permit" ? "Saving..." : editingPermitId ? "Update Permit" : "Add Permit"}</button>{editingPermitId && <button type="button" className="btn-secondary" onClick={resetPermitForm}>Cancel</button>}</div>
        </form>
        <div className="responsive-table"><table className="w-full text-sm"><thead><tr className="text-left text-xs uppercase text-slate-500 border-b"><th className="py-2 pr-4">S.No.</th><th className="py-2 pr-4">Receipt No.</th><th className="py-2 pr-4">Applicant</th><th className="py-2 pr-4">Market</th><th className="py-2 pr-4">Business Type</th><th className="py-2 pr-4">Validity</th><th className="py-2">Actions</th></tr></thead><tbody>
          {permits.map((permit, index) => <tr key={permit.permitId} className="border-b last:border-0"><td className="py-2 pr-4">{index + 1}</td><td className="py-2 pr-4 font-mono text-xs">{permit.receiptNumber ?? "Not issued"}</td><td className="py-2 pr-4">{permit.customer.fullName}<br /><span className="text-xs text-slate-500">{permit.customer.mobileNumber}</span></td><td className="py-2 pr-4">{permit.market.marketName}</td><td className="py-2 pr-4">{permit.businessType}</td><td className="py-2 pr-4 text-xs">{new Date(permit.dateFrom).toLocaleDateString("en-IN")} - {new Date(permit.dateTo).toLocaleDateString("en-IN")}</td><td className="py-2"><div className="flex items-center gap-1"><ActionIconButton icon="edit" label={`Edit ${permit.customer.fullName}`} onClick={() => { setEditingPermitId(permit.permitId); setPermitForm({ applicantFullName: permit.customer.fullName, applicantMobileNumber: permit.customer.mobileNumber, applicantAddress: "", marketId: String(permit.marketId), businessType: permit.businessType, dateFrom: permit.dateFrom.slice(0, 10) }); }} />{canDelete && <ActionIconButton icon="delete" label={`Delete ${permit.customer.fullName}`} onClick={() => handleDelete(`/masters/feri-parvana/records/${permit.permitId}`, () => loadPermits(), "Delete this record?")} />}</div></td></tr>)}
          {permits.length === 0 && <tr><td colSpan={7} className="py-6 text-center text-xs text-slate-400">No Receipt records found.</td></tr>}
        </tbody></table></div>
      </section>
      )}

      {section === "employees" && (
      <section className="card p-5 mb-6">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between">
          <div>
            <h2 className="text-lg font-display font-semibold">Employees</h2>
            <p className="text-xs text-slate-500">Manage employee and auditor user records. The reserved admin account is excluded from editing here.</p>
          </div>
          <div className="flex items-center gap-2">
            <input className="input-field sm:w-64" placeholder="Search name, mobile, role" value={employeeSearch} onChange={(e) => setEmployeeSearch(e.target.value)} />
            <ActionIconButton icon="search" label="Search employees" onClick={() => loadEmployees()} />
          </div>
        </div>
        <form onSubmit={handleEmployeeSubmit} className="grid grid-cols-1 md:grid-cols-4 gap-4 items-end mb-4">
          <div>
            <label className="label-field">Full Name</label>
            <input className="input-field" value={employeeForm.fullName} onChange={(e) => setEmployeeForm({ ...employeeForm, fullName: e.target.value })} required />
          </div>
          <div>
            <label className="label-field">Mobile Number</label>
            <input className="input-field" maxLength={10} value={employeeForm.mobileNumber} onChange={(e) => setEmployeeForm({ ...employeeForm, mobileNumber: e.target.value.replace(/\D/g, "") })} required />
          </div>
          <div>
            <label className="label-field">Role</label>
            <select className="input-field" value={employeeForm.roleId} onChange={(e) => setEmployeeForm({ ...employeeForm, roleId: e.target.value })} required>
              <option value="">Select role…</option>
              {roles.map((role) => <option key={role.roleId} value={role.roleId}>{role.roleName}</option>)}
            </select>
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-600">
            <input type="checkbox" checked={employeeForm.isActive} onChange={(e) => setEmployeeForm({ ...employeeForm, isActive: e.target.checked })} />
            Active
          </label>
          <div className="md:col-span-4 flex gap-3">
            <button className="btn-primary" disabled={busy === "employee"}>{busy === "employee" ? "Saving…" : editingEmployeeId ? "Update User" : "Add User"}</button>
            {editingEmployeeId && <button type="button" className="btn-secondary" onClick={resetEmployeeForm}>Cancel</button>}
          </div>
        </form>
        <div className="responsive-table">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">S.No.</th>
              <th className="py-2 pr-4">Name</th>
              <th className="py-2 pr-4">Mobile</th>
              <th className="py-2 pr-4">Role</th>
              <th className="py-2 pr-4">Active</th>
              <th className="py-2">Actions</th>
            </tr>
          </thead>
          <tbody>
            {employees.map((employee, index) => (
              <tr key={employee.userId} className="border-b last:border-0">
                <td className="py-2 pr-4">{index + 1}</td>
                <td className="py-2 pr-4">{employee.fullName}</td>
                <td className="py-2 pr-4 font-mono text-xs">{employee.mobileNumber}</td>
                <td className="py-2 pr-4">{employee.roleName}</td>
                <td className="py-2 pr-4">{employee.isActive ? "Yes" : "No"}</td>
                <td className="py-2">
                  {(employee.roleName === "Admin" || employee.roleName === "SuperAdmin") ? (
                    <span className="text-xs text-slate-400">Reserved</span>
                  ) : (
                    <div className="flex items-center gap-1">
                      <ActionIconButton icon="edit" label={`Edit ${employee.fullName}`} onClick={() => {
                        setEditingEmployeeId(employee.userId);
                        setEmployeeForm({ fullName: employee.fullName, mobileNumber: employee.mobileNumber, email: employee.email ?? "", roleId: String(employee.roleId), isActive: employee.isActive });
                      }} />
                      {canDelete && <ActionIconButton icon="delete" label={`Delete ${employee.fullName}`} onClick={() => handleDelete(`/masters/employees/${employee.userId}`, () => loadEmployees(), "Delete this user?")} />}
                    </div>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </div>
      </section>
      )}

      {section === "markets" && (
      <section className="card p-5 mb-6">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between">
          <div>
            <h2 className="text-lg font-display font-semibold">Markets</h2>
            <p className="text-xs text-slate-500">Add, edit, search, and remove market master records.</p>
          </div>
          <div className="flex items-center gap-2">
            <input className="input-field sm:w-64" placeholder="Search code, name, ward" value={marketSearch} onChange={(e) => setMarketSearch(e.target.value)} />
            <ActionIconButton icon="search" label="Search markets" onClick={() => loadMarkets()} />
          </div>
        </div>
        <form onSubmit={handleMarketSubmit} className="grid grid-cols-1 md:grid-cols-5 gap-4 items-end mb-4">
          <div>
            <label className="label-field">Market Code</label>
            <input className="input-field" value={marketForm.marketCode} onChange={(e) => setMarketForm({ ...marketForm, marketCode: e.target.value.toUpperCase() })} required />
          </div>
          <div>
            <label className="label-field">Market Name</label>
            <input className="input-field" value={marketForm.marketName} onChange={(e) => setMarketForm({ ...marketForm, marketName: e.target.value })} required />
          </div>
          <div>
            <label className="label-field">Marathi Name</label>
            <input className="input-field" value={marketForm.marketNameMr} onChange={(e) => setMarketForm({ ...marketForm, marketNameMr: e.target.value })} />
          </div>
          <div>
            <label className="label-field">Ward</label>
            <input className="input-field" value={marketForm.ward} onChange={(e) => setMarketForm({ ...marketForm, ward: e.target.value })} />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-600">
            <input type="checkbox" checked={marketForm.isActive} onChange={(e) => setMarketForm({ ...marketForm, isActive: e.target.checked })} />
            Active
          </label>
          <div className="md:col-span-4">
            <label className="label-field">Address</label>
            <input className="input-field" value={marketForm.address} onChange={(e) => setMarketForm({ ...marketForm, address: e.target.value })} />
          </div>
          <div className="flex gap-3">
            <button className="btn-primary" disabled={busy === "market"}>{busy === "market" ? "Saving…" : editingMarketId ? "Update Market" : "Add Market"}</button>
            {editingMarketId && <button type="button" className="btn-secondary" onClick={resetMarketForm}>Cancel</button>}
          </div>
        </form>
        <div className="responsive-table">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs uppercase text-slate-500 border-b">
              <th className="py-2 pr-4">S.No.</th>
              <th className="py-2 pr-4">Code</th>
              <th className="py-2 pr-4">Name</th>
              <th className="py-2 pr-4">Ward</th>
              <th className="py-2 pr-4">Active</th>
              <th className="py-2">Actions</th>
            </tr>
          </thead>
          <tbody>
            {markets.map((market, index) => (
              <tr key={market.marketId} className="border-b last:border-0">
                <td className="py-2 pr-4">{index + 1}</td>
                <td className="py-2 pr-4 font-mono text-xs">{market.marketCode}</td>
                <td className="py-2 pr-4">{market.marketName}</td>
                <td className="py-2 pr-4">{market.ward}</td>
                <td className="py-2 pr-4">{market.isActive ? "Yes" : "No"}</td>
                <td className="py-2">
                  <div className="flex items-center gap-1">
                  <ActionIconButton icon="edit" label={`Edit ${market.marketName}`} onClick={() => {
                    setEditingMarketId(market.marketId);
                    setMarketForm({ marketCode: market.marketCode, marketName: market.marketName, marketNameMr: market.marketNameMr ?? "", address: market.address ?? "", ward: market.ward ?? "", isActive: market.isActive });
                  }} />
                  {canDelete && <ActionIconButton icon="delete" label={`Delete ${market.marketName}`} onClick={() => handleDelete(`/masters/markets/${market.marketId}`, () => loadMarkets(), "Delete this market?")} />}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </div>
      </section>
      )}

      {section === "receiptTypes" && (
      <section className="card p-5 mb-6">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between">
          <div>
            <h2 className="text-lg font-display font-semibold">Receipt Types</h2>
            <p className="text-xs text-slate-500">This list drives the receipt-type dropdown used during receipt creation.</p>
          </div>
          <div className="flex items-center gap-2">
            <input className="input-field sm:w-64" placeholder="Search receipt type" value={receiptTypeSearch} onChange={(e) => setReceiptTypeSearch(e.target.value)} />
            <ActionIconButton icon="search" label="Search receipt types" onClick={() => loadReceiptTypes()} />
          </div>
        </div>
        <form onSubmit={handleReceiptTypeSubmit} className="grid grid-cols-1 md:grid-cols-3 gap-4 items-end mb-4">
          <div>
            <label className="label-field">Type Name</label>
            <input className="input-field" value={receiptTypeForm.typeName} onChange={(e) => setReceiptTypeForm({ ...receiptTypeForm, typeName: e.target.value })} required />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-600">
            <input type="checkbox" checked={receiptTypeForm.isActive} onChange={(e) => setReceiptTypeForm({ ...receiptTypeForm, isActive: e.target.checked })} />
            Active
          </label>
          <div className="flex gap-3">
            <button className="btn-primary" disabled={busy === "receiptType"}>{busy === "receiptType" ? "Saving…" : editingReceiptTypeId ? "Update Type" : "Add Type"}</button>
            {editingReceiptTypeId && <button type="button" className="btn-secondary" onClick={resetReceiptTypeForm}>Cancel</button>}
          </div>
        </form>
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
                  <ActionIconButton icon="edit" label={`Edit ${receiptType.typeName}`} onClick={() => {
                    setEditingReceiptTypeId(receiptType.receiptTypeId);
                    setReceiptTypeForm({ typeName: receiptType.typeName, isActive: receiptType.isActive });
                  }} />
                  {canDelete && <ActionIconButton icon="delete" label={`Delete ${receiptType.typeName}`} onClick={() => handleDelete(`/masters/receipt-types/${receiptType.receiptTypeId}`, () => loadReceiptTypes(), "Delete this receipt type?")} />}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </div>
      </section>
      )}

      {section === "pheriParvanaAmount" && (
        <section className="card mb-6 p-5">
          <div className="mb-5">
            <h2 className="text-lg font-display font-semibold">Pheri Parvana Amount</h2>
            <p className="text-xs text-slate-500">Configure the fixed base amount and GST values used when generating Pheri Parvana receipts.</p>
          </div>
          {pheriReceiptTypes.length === 0 ? (
            <p className="rounded-md bg-amber-50 p-4 text-sm text-amber-800">Add a receipt type named Receipt, Pheri Parvana, or Feri Parvana before configuring its amount.</p>
          ) : (
            <>
              <form onSubmit={handleFixedAmountSubmit} className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-4">
                <div>
                  <label className="label-field">Receipt Type</label>
                  <select
                    className="input-field w-full"
                    value={fixedAmountReceiptTypeId}
                    onChange={(e) => { setFixedAmountReceiptTypeId(e.target.value); setFixedAmountSaved(false); }}
                    required
                  >
                    {pheriReceiptTypes.map((receiptType) => (
                      <option key={receiptType.receiptTypeId} value={receiptType.receiptTypeId}>{receiptType.typeName}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="label-field">Base Amount (₹)</label>
                  <input className="input-field w-full" type="number" min="0.01" step="0.01" value={fixedAmountForm.baseAmount} onChange={(e) => { setFixedAmountForm({ ...fixedAmountForm, baseAmount: e.target.value }); setFixedAmountSaved(false); }} required />
                </div>
                <div>
                  <label className="label-field">SGST (₹)</label>
                  <input className="input-field w-full" type="number" min="0" step="0.01" value={fixedAmountForm.sgstAmount} onChange={(e) => { setFixedAmountForm({ ...fixedAmountForm, sgstAmount: e.target.value }); setFixedAmountSaved(false); }} required />
                </div>
                <div>
                  <label className="label-field">CGST (₹)</label>
                  <input className="input-field w-full" type="number" min="0" step="0.01" value={fixedAmountForm.cgstAmount} onChange={(e) => { setFixedAmountForm({ ...fixedAmountForm, cgstAmount: e.target.value }); setFixedAmountSaved(false); }} required />
                </div>
                <div className="flex items-end">
                  <button className="btn-primary w-full" disabled={busy === "fixedAmounts"}>
                    {busy === "fixedAmounts" ? "Saving…" : "Save Amount"}
                  </button>
                </div>
              </form>
              <p role="status" className="mt-4 rounded-md bg-teal-50 px-3 py-2 text-sm font-medium text-civic-teal">
                {formatRupees(Number(fixedAmountForm.baseAmount) || 0)} + {formatRupees(Number(fixedAmountForm.sgstAmount) || 0)} SGST + {formatRupees(Number(fixedAmountForm.cgstAmount) || 0)} CGST = {formatRupees(fixedAmountTotal)}
              </p>
              {fixedAmountSaved && <p className="mt-3 text-sm text-emerald-700">Pheri Parvana amount saved successfully.</p>}
            </>
          )}
        </section>
      )}

      {(section === "ota" || section === "gale") && (
      <section className="card p-5">
        <div className="mobile-toolbar mb-4 sm:items-center sm:justify-between">
          <div>
            <h2 className="text-lg font-display font-semibold">{section === "ota" ? "OTA Records" : "Gale Records"}</h2>
            <p className="text-xs text-slate-500">Manage the live customer + {section === "ota" ? "OTA" : "Gale"} master records used by receipt creation and history screens.</p>
          </div>
          <div className="flex items-center gap-2">
            <input className="input-field sm:w-64" placeholder={`Search ${section === "ota" ? "OTA" : "Gale"}, customer, market, email`} value={propertySearch} onChange={(e) => setPropertySearch(e.target.value)} />
            <ActionIconButton icon="search" label={`Search ${section === "ota" ? "OTA" : "Gale"} records`} onClick={() => loadProperties()} />
          </div>
        </div>
        <form onSubmit={handlePropertySubmit} className="grid grid-cols-1 md:grid-cols-4 gap-4 items-end mb-4">
          <div>
            <label className="label-field">Customer Name</label>
            <input className="input-field" value={propertyForm.customerFullName} onChange={(e) => setPropertyForm({ ...propertyForm, customerFullName: e.target.value })} required />
          </div>
          <div>
            <label className="label-field">Customer Mobile</label>
            <input className="input-field" maxLength={10} value={propertyForm.customerMobileNumber} onChange={(e) => setPropertyForm({ ...propertyForm, customerMobileNumber: e.target.value.replace(/\D/g, "") })} required />
          </div>
          <div>
            <label className="label-field">Customer Email</label>
            <input className="input-field" type="email" value={propertyForm.customerEmail} onChange={(e) => setPropertyForm({ ...propertyForm, customerEmail: e.target.value })} />
          </div>
          <div>
            <label className="label-field">Market</label>
            <select className="input-field" value={propertyForm.marketId} onChange={(e) => setPropertyForm({ ...propertyForm, marketId: e.target.value })} required>
              <option value="">Select market…</option>
              {markets.map((market) => <option key={market.marketId} value={market.marketId}>{market.marketName}</option>)}
            </select>
          </div>
          <div>
            <label className="label-field">OTA / Gale No.</label>
            <input className="input-field" value={propertyForm.otaGaleNo} onChange={(e) => setPropertyForm({ ...propertyForm, otaGaleNo: e.target.value })} required />
          </div>
          <div>
            <label className="label-field">Unit Sevakar</label>
            <input className="input-field" type="number" step="0.01" value={propertyForm.unitSevakar} onChange={(e) => setPropertyForm({ ...propertyForm, unitSevakar: e.target.value })} />
          </div>
          <div>
            <label className="label-field">Closed At</label>
            <input className="input-field" type="date" value={propertyForm.closedAt} onChange={(e) => setPropertyForm({ ...propertyForm, closedAt: e.target.value })} />
          </div>
          <div className="flex gap-3">
            <button className="btn-primary" disabled={busy === "property"}>{busy === "property" ? "Saving…" : editingPropertyId ? "Update Record" : "Add Record"}</button>
            {editingPropertyId && <button type="button" className="btn-secondary" onClick={resetPropertyForm}>Cancel</button>}
          </div>
        </form>
        <div className="responsive-table">
        <table className="w-full text-sm">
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
                  <ActionIconButton icon="edit" label={`Edit ${property.otaGaleNo}`} onClick={() => {
                    setEditingPropertyId(property.propertyId);
                    setPropertyForm({
                      customerFullName: property.customerFullName,
                      customerMobileNumber: property.customerMobileNumber,
                      customerEmail: property.customerEmail ?? "",
                      marketId: String(property.marketId),
                      otaGaleNo: property.otaGaleNo,
                      unitSevakar: property.unitSevakar != null ? String(property.unitSevakar) : "",
                      closedAt: property.closedAt ? property.closedAt.slice(0, 10) : ""
                    });
                  }} />
                  {canDelete && <ActionIconButton icon="delete" label={`Delete ${property.otaGaleNo}`} onClick={() => handleDelete(`/masters/properties/${property.propertyId}`, () => loadProperties(), "Delete this OTA/Gale record?")} />}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </div>
      </section>
      )}
    </AppShell>
  );
}
