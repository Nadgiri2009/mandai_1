"use client";

import { createContext, useContext, useEffect, useState, ReactNode } from "react";
import { useRouter } from "next/navigation";
import { api } from "./api";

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
  loading: boolean;
  requestOtp: (mobileNumber: string) => Promise<void>;
  verifyOtp: (mobileNumber: string, otp: string) => Promise<void>;
  logout: () => void;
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
  const [loading, setLoading] = useState(true);
  const router = useRouter();

  useEffect(() => {
    const token = window.localStorage.getItem("accessToken");
    if (token) setUser(decodeToken(token));

    const handleTokenUpdate = () => {
      const updatedToken = window.localStorage.getItem("accessToken");
      setUser(updatedToken ? decodeToken(updatedToken) : null);
    };

    window.addEventListener("authTokensUpdated", handleTokenUpdate);
    return () => window.removeEventListener("authTokensUpdated", handleTokenUpdate);
  }, []);

  useEffect(() => {
    setLoading(false);
  }, []);

  function persist(accessToken: string, refreshToken: string) {
    window.localStorage.setItem("accessToken", accessToken);
    window.localStorage.setItem("refreshToken", refreshToken);
    setUser(decodeToken(accessToken));
  }

  async function requestOtp(mobileNumber: string) {
    await api.post("/auth/otp/request", { mobileNumber });
  }

  async function verifyOtp(mobileNumber: string, otp: string) {
    const res = await api.post<{ accessToken: string; refreshToken: string }>(
      "/auth/otp/verify",
      { mobileNumber, otp }
    );
    persist(res.accessToken, res.refreshToken);
  }

  function logout() {
    window.localStorage.removeItem("accessToken");
    window.localStorage.removeItem("refreshToken");
    setUser(null);
    router.push("/login");
  }

  return (
    <AuthContext.Provider
      value={{ user, loading, requestOtp, verifyOtp, logout }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
