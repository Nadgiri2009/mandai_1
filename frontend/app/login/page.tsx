"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth";
import { ApiError } from "@/lib/api";

export default function LoginPage() {
  const router = useRouter();
  const { requestOtp, verifyOtp } = useAuth();

  const [mobileNumber, setMobileNumber] = useState("");
  const [otp, setOtp] = useState("");
  const [otpSent, setOtpSent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleOtpRequest() {
    setError(null);
    setBusy(true);
    try {
      await requestOtp(mobileNumber);
      setOtpSent(true);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not send OTP.");
    } finally {
      setBusy(false);
    }
  }

  async function handleOtpVerify(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await verifyOtp(mobileNumber, otp);
      router.push("/dashboard");
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Incorrect OTP.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-civic-mist px-3 py-6 sm:px-4">
      <div className="card w-full max-w-sm p-6 sm:p-8">
        <p className="font-display font-semibold text-lg text-civic-navy">Mandai System</p>
        <p className="text-sm text-slate-500 mb-6">Receipt &amp; Audit Management</p>

        <div className="mb-4">
          <label className="label-field">Mobile Number</label>
          <input
            className="input-field"
            maxLength={10}
            value={mobileNumber}
            onChange={(e) => setMobileNumber(e.target.value.replace(/\D/g, ""))}
            placeholder="10-digit mobile number"
          />
        </div>

        {!otpSent ? (
          <>
            {error && <p className="text-civic-rose text-xs mb-3">{error}</p>}
            <button onClick={handleOtpRequest} disabled={busy || mobileNumber.length !== 10} className="btn-primary w-full">
              {busy ? "Sending…" : "Send OTP"}
            </button>
          </>
        ) : (
          <form onSubmit={handleOtpVerify}>
            <div className="mb-4">
              <label className="label-field">Enter OTP</label>
              <input
                className="input-field tracking-widest"
                maxLength={6}
                value={otp}
                onChange={(e) => setOtp(e.target.value.replace(/\D/g, ""))}
                placeholder="6-digit code"
              />
            </div>
            {error && <p className="text-civic-rose text-xs mb-3">{error}</p>}
            <button type="submit" disabled={busy} className="btn-primary w-full">
              {busy ? "Verifying…" : "Login"}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}
