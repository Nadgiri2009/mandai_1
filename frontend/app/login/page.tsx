"use client";

import { FormEvent, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { ApiError, api } from "@/lib/api";
import { useAuth } from "@/lib/auth";

interface TokenResponse {
  accessToken: string;
  refreshToken: string;
}

export default function LoginPage() {
  const router = useRouter();
  const { user, isReady } = useAuth();
  const [mobileNumber, setMobileNumber] = useState("");
  const [otp, setOtp] = useState("");
  const [otpRequested, setOtpRequested] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!isReady) return;
    if (new URLSearchParams(window.location.search).get("clearSession") === "1") {
      window.localStorage.removeItem("accessToken");
      window.localStorage.removeItem("refreshToken");
      window.dispatchEvent(new Event("authTokensUpdated"));
      return;
    }
    if (user) router.replace("/dashboard");
  }, [isReady, user, router]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError(null);

    try {
      if (!otpRequested) {
        await api.post("/auth/otp/request", { mobileNumber });
        setOtpRequested(true);
      } else {
        const tokens = await api.post<TokenResponse>("/auth/otp/verify", {
          mobileNumber,
          otp
        });
        window.localStorage.setItem("accessToken", tokens.accessToken);
        window.localStorage.setItem("refreshToken", tokens.refreshToken);
        window.dispatchEvent(new Event("authTokensUpdated"));
        router.replace("/dashboard");
      }
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError.message
          : "Could not complete sign-in. Please try again."
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="flex min-h-screen items-center justify-center bg-civic-mist px-4 py-10">
      <section className="card w-full max-w-md p-6 sm:p-8">
        <p className="text-xs font-semibold uppercase tracking-[0.16em] text-civic-teal">
          Mandai System
        </p>
        <h1 className="mt-2 text-2xl font-display font-semibold text-civic-navy">
          Sign in
        </h1>
        <p className="mt-2 text-sm text-slate-500">
          {otpRequested
            ? `Enter the verification code sent to ${mobileNumber}.`
            : "Enter your registered mobile number to receive a one-time code."}
        </p>

        <form className="mt-6 space-y-4" onSubmit={handleSubmit}>
          <div>
            <label className="label-field" htmlFor="mobileNumber">Mobile number</label>
            <input
              className="input-field"
              id="mobileNumber"
              type="tel"
              inputMode="numeric"
              autoComplete="tel"
              maxLength={10}
              required
              disabled={otpRequested || busy}
              value={mobileNumber}
              onChange={(event) => setMobileNumber(event.target.value.replace(/\D/g, ""))}
              placeholder="10-digit mobile number"
            />
          </div>

          {otpRequested && (
            <div>
              <label className="label-field" htmlFor="otp">One-time code</label>
              <input
                className="input-field"
                id="otp"
                type="text"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                required
                value={otp}
                onChange={(event) => setOtp(event.target.value.replace(/\D/g, ""))}
                placeholder="6-digit code"
              />
            </div>
          )}

          {error && <p className="text-sm text-civic-rose" role="alert">{error}</p>}

          <button className="btn-primary w-full" type="submit" disabled={busy}>
            {busy
              ? "Please wait…"
              : otpRequested
                ? "Verify and sign in"
                : "Send verification code"}
          </button>

          {otpRequested && (
            <button
              className="btn-secondary w-full"
              type="button"
              disabled={busy}
              onClick={() => {
                setOtpRequested(false);
                setOtp("");
                setError(null);
              }}
            >
              Change mobile number
            </button>
          )}
        </form>
      </section>
    </main>
  );
}
