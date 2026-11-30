"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth";
import { api } from "@/lib/api";

const NAV = [
  { href: "/dashboard", label: "Dashboard", roles: ["SuperAdmin", "Admin", "Employee", "Market Officer", "Auditor"] },
  {
    href: "/receipts/new",
    label: "Receipt",
    roles: ["SuperAdmin", "Admin", "Employee", "Market Officer"]
  },
  { href: "/receipts", label: "Receipts", roles: ["SuperAdmin", "Admin", "Employee", "Market Officer", "Auditor"] },
  { href: "/audit-logs", label: "Audit Logs", roles: ["SuperAdmin", "Admin", "Market Officer"] },
  { href: "/customers", label: "Customers", roles: ["SuperAdmin", "Admin", "Employee", "Market Officer", "Auditor"] },
  { href: "/reports", label: "Reports", roles: ["SuperAdmin", "Admin", "Market Officer", "Auditor"] },
  { href: "/reports/employee-collection", label: "Employee Collection", roles: ["SuperAdmin", "Admin", "Auditor"] },
  { href: "/reports/market-collection", label: "Market Collection", roles: ["SuperAdmin", "Admin", "Auditor"] },
  {
    href: "/masters/admin-management",
    label: "Master Management",
    roles: ["SuperAdmin", "Admin"],
    children: [
      { href: "/masters/admin-management?section=employees", label: "Employees", section: "employees" },
      { href: "/masters/admin-management?section=markets", label: "Markets", section: "markets" },
      { href: "/masters/admin-management?section=receiptTypes", label: "Receipt Types", section: "receiptTypes" },
      { href: "/masters/admin-management?section=pheriParvanaAmount", label: "Pheri Parvana Amount", section: "pheriParvanaAmount" },
      { href: "/masters/admin-management?section=ota", label: "OTA", section: "ota" },
      { href: "/masters/admin-management?section=gale", label: "Gale", section: "gale" },
      { href: "/masters/admin-management?section=marketOfficers", label: "Market Officers", section: "marketOfficers" },
      { href: "/masters/admin-management?section=pheriParvana", label: "Receipt", section: "pheriParvana" }
    ]
  },
  { href: "/masters/gst-configuration", label: "GST Configuration", roles: ["SuperAdmin"] }
];

export default function AppShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const [masterOpen, setMasterOpen] = useState(false);
  const [masterSection, setMasterSection] = useState("");
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const { user, isReady } = useAuth();
  const [assignedMarkets, setAssignedMarkets] = useState<{ marketId: number; marketName: string }[]>([]);

  function handleLogout() {
    window.localStorage.removeItem("accessToken");
    window.localStorage.removeItem("refreshToken");
    window.dispatchEvent(new Event("authTokensUpdated"));
    setMobileMenuOpen(false);
    router.replace("/login");
  }

  useEffect(() => {
    if (!user || user.role !== "Market Officer") {
      setAssignedMarkets([]);
      return;
    }
    api.get<{ marketId: number; marketName: string }[]>("/masters/markets?includeInactive=false")
      .then(setAssignedMarkets)
      .catch(() => setAssignedMarkets([]));
  }, [user?.userId, user?.role]);

  useEffect(() => {
    setMasterOpen((pathname?.startsWith("/masters") ?? false) && pathname !== "/masters/gst-configuration");
    setMobileMenuOpen(false);
    const syncMasterSection = () => {
      setMasterSection(new URLSearchParams(window.location.search).get("section") ?? "employees");
    };
    const handleMasterSectionChange = (event: Event) => {
      const requestedSection = (event as CustomEvent<string>).detail;
      if (requestedSection) setMasterSection(requestedSection);
    };
    if (pathname === "/masters/admin-management") {
      setMasterSection(new URLSearchParams(window.location.search).get("section") ?? "employees");
    }
    window.addEventListener("popstate", syncMasterSection);
    window.addEventListener("mandai:master-section-change", handleMasterSectionChange);
    return () => {
      window.removeEventListener("popstate", syncMasterSection);
      window.removeEventListener("mandai:master-section-change", handleMasterSectionChange);
    };
  }, [pathname]);

  useEffect(() => {
    if (isReady && !user) router.replace("/login");
  }, [isReady, user, router]);

  useEffect(() => {
    document.body.style.overflow = mobileMenuOpen ? "hidden" : "";
    return () => {
      document.body.style.overflow = "";
    };
  }, [mobileMenuOpen]);

  const shell = (
    <div className="min-h-screen bg-civic-mist text-ink">
      <div className="flex min-h-screen flex-col md:flex-row">
        <button
          type="button"
          aria-label="Open navigation"
          className="fixed left-3 top-3 z-50 inline-flex h-11 w-11 items-center justify-center rounded-full border border-slate-300 bg-white shadow-sm text-xl text-civic-navy md:hidden"
          onClick={() => setMobileMenuOpen(true)}
        >
          ☰
        </button>

        {mobileMenuOpen && (
          <button
            type="button"
            aria-label="Close navigation"
            className="fixed inset-0 z-40 bg-slate-950/40 md:hidden"
            onClick={() => setMobileMenuOpen(false)}
          />
        )}

        <aside className={`brand-gradient fixed inset-y-0 left-0 z-50 flex w-72 max-w-[85vw] flex-col text-white transition-transform duration-200 md:static md:w-60 md:translate-x-0 ${mobileMenuOpen ? "translate-x-0" : "-translate-x-full"}`}>
          <div className="border-b border-white/10 px-5 py-5">
            <p className="font-display text-sm font-semibold tracking-wide">MANDAI SYSTEM</p>
            <p className="mt-0.5 text-[11px] text-white/60">Receipt &amp; Audit Management</p>
          </div>
          <nav className="flex-1 overflow-y-auto py-3">
            {NAV.filter((item) => !user || item.roles.includes(user.role)).map((item) => {
              if (!item.children) {
                const active = pathname === item.href;
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    onClick={() => setMobileMenuOpen(false)}
                    className={`block border-l-2 px-5 py-2.5 text-sm transition-colors ${
                      active
                        ? "border-civic-teal bg-white/5 text-white"
                        : "border-transparent text-white/70 hover:bg-white/5 hover:text-white"
                    }`}
                  >
                    {item.label}
                  </Link>
                );
              }

              const isMasterSection = pathname?.startsWith("/masters/") && pathname !== "/masters/gst-configuration";
              const parentActive = pathname === item.href || isMasterSection;
              return (
                <div key={item.href} className="space-y-1">
                  <div className={`flex items-center border-l-2 transition-colors ${
                    parentActive
                      ? "border-civic-teal bg-white/5 text-white"
                      : "border-transparent text-white/70 hover:bg-white/5 hover:text-white"
                  }`}>
                    <Link
                      href={item.href}
                      onClick={() => {
                        setMobileMenuOpen(false);
                        setMasterOpen(true);
                      }}
                      className="min-w-0 flex-1 px-5 py-2.5 text-sm"
                    >
                      {item.label}
                    </Link>
                    <button
                      type="button"
                      aria-label={masterOpen ? "Collapse Master Management menu" : "Expand Master Management menu"}
                      aria-expanded={masterOpen}
                      aria-controls="master-management-submenu"
                      onClick={() => setMasterOpen((open) => !open)}
                      className="mr-3 inline-flex h-8 w-8 shrink-0 items-center justify-center rounded text-white/75 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white"
                    >
                      <svg aria-hidden="true" className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round">
                        <path d="M5 12h14" />
                        <path d="M12 5v14" className={`origin-center transition-transform duration-300 ease-in-out ${masterOpen ? "scale-y-0" : "scale-y-100"}`} />
                      </svg>
                    </button>
                  </div>
                  <div
                    id="master-management-submenu"
                    aria-hidden={!masterOpen}
                    className={`overflow-hidden transition-[max-height,opacity] duration-300 ease-in-out ${masterOpen ? "max-h-96 opacity-100" : "max-h-0 opacity-0"}`}
                  >
                    <div className="space-y-1 py-0.5">
                      {item.children.map((child) => {
                        const activeChild = pathname === child.href || (
                          pathname === "/masters/admin-management" && masterSection === child.section
                        );
                        return (
                          <Link
                            key={child.href}
                            href={child.href}
                            tabIndex={masterOpen ? 0 : -1}
                            onClick={() => {
                              setMobileMenuOpen(false);
                              if (child.section) {
                                setMasterSection(child.section);
                                window.dispatchEvent(new CustomEvent("mandai:master-section-change", { detail: child.section }));
                              }
                            }}
                            className={`block border-l-2 px-8 py-2 text-sm transition-colors ${
                              activeChild
                                ? "border-civic-teal bg-white/5 text-white"
                                : "border-transparent text-white/60 hover:bg-white/5 hover:text-white"
                            }`}
                          >
                            {child.label}
                          </Link>
                        );
                      })}
                    </div>
                  </div>
                </div>
              );
            })}
          </nav>
          <div className="border-t border-white/10 px-5 py-4 text-xs text-white/60">
            {user && (
              <>
                <p className="font-medium text-white">{user.fullName || user.mobileNumber}</p>
                <p>{user.role}</p>
                {user.role === "Market Officer" && (
                  <div className="mt-2 border-t border-white/10 pt-2">
                    <p className="text-[10px] uppercase tracking-wide text-white/40">Assigned markets</p>
                    <p className="mt-0.5 leading-5 text-white/80">
                      {assignedMarkets.length > 0 ? assignedMarkets.map((market) => market.marketName).join(", ") : "Loading markets..."}
                    </p>
                  </div>
                )}
                <button
                  type="button"
                  onClick={handleLogout}
                  className="mt-3 flex min-h-11 w-full items-center justify-center gap-2 rounded-md border border-white/20 px-3 text-sm font-medium text-white transition-colors hover:bg-white/10 focus-visible:outline-white"
                >
                  <svg
                    aria-hidden="true"
                    className="h-4 w-4"
                    viewBox="0 0 24 24"
                    fill="none"
                    stroke="currentColor"
                    strokeWidth="2"
                    strokeLinecap="round"
                    strokeLinejoin="round"
                  >
                    <path d="M10 17l5-5-5-5" />
                    <path d="M15 12H3" />
                    <path d="M12 3h6a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-6" />
                  </svg>
                  Sign out
                </button>
              </>
            )}
          </div>
        </aside>

        <main className="min-w-0 flex-1 overflow-x-hidden overflow-y-auto p-3 pt-16 sm:p-5 md:p-6 md:pt-8">
          <div className="mx-auto w-full max-w-[1600px]">{children}</div>
        </main>
      </div>
    </div>
  );

  if (!isReady || !user) {
    return <main className="p-6 text-sm text-slate-500">Checking session…</main>;
  }

  return shell;
}
