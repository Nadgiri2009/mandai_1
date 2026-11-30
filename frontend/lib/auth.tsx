"use client";

import { createContext, useContext, useEffect, useState, ReactNode } from "react";

// JWT payload shape is decoded client-side purely for UI role-gating.
// The server independently re-validates the token and role on every
// request - this decoding is a convenience for showing/hiding menu
// items, never a security boundary by itself.
interface DecodedUser {
  userId: string;
  mobileNumber: string;
  fullName: string;
  role: string;
  markets: number[];
}

interface AuthContextValue {
  user: DecodedUser | null;
  isReady: boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function decodeToken(token: string): DecodedUser | null {
  try {
    const payloadBase64 = token.split(".")[1];
    const normalized = payloadBase64
      .replace(/-/g, "+")
      .replace(/_/g, "/")
      .padEnd(Math.ceil(payloadBase64.length / 4) * 4, "=");
    const payload = JSON.parse(atob(normalized));
    return {
      userId: payload.sub,
      mobileNumber: payload[
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/mobilephone"
      ] ?? payload.mobileNumber ?? "",
      fullName: payload[
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"
      ] ?? payload.name ?? "",
      role: payload[
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
      ] ?? payload.role ?? "",
      markets: (payload.markets ?? "")
        .toString()
        .split(",")
        .filter(Boolean)
        .map((m: string) => Number(m))
    };
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<DecodedUser | null>(null);
  const [isReady, setIsReady] = useState(false);

  useEffect(() => {
    const handleTokenUpdate = () => {
      const updatedToken = window.localStorage.getItem("accessToken");
      setUser(updatedToken ? decodeToken(updatedToken) : null);
      setIsReady(true);
    };

    handleTokenUpdate();
    window.addEventListener("authTokensUpdated", handleTokenUpdate);
    return () => window.removeEventListener("authTokensUpdated", handleTokenUpdate);
  }, []);

  return (
    <AuthContext.Provider value={{ user, isReady }}>{children}</AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
