// Thin fetch wrapper. API base URL comes from environment configuration -
// never hardcoded - so the same build can point at dev/staging/prod.

const API_URL = process.env.NEXT_PUBLIC_API_URL?.replace(/\/$/, "");

if (!API_URL && typeof window !== "undefined") {
  // eslint-disable-next-line no-console
  console.error(
    "NEXT_PUBLIC_API_URL is not set. Copy .env.example to .env.local and set it before running the app."
  );
}

export class ApiError extends Error {
  code?: string;
  status: number;
  constructor(message: string, status: number, code?: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

interface RefreshResponse {
  accessToken?: string;
  refreshToken?: string;
  error?: { code?: string; message?: string };
}

let refreshInProgress: Promise<string | null> | null = null;

function getAccessToken(): string | null {
  if (typeof window === "undefined") return null;
  return window.localStorage.getItem("accessToken");
}

function clearSession() {
  if (typeof window === "undefined") return;
  window.localStorage.removeItem("accessToken");
  window.localStorage.removeItem("refreshToken");
  window.dispatchEvent(new Event("authTokensUpdated"));
}

async function requestNewAccessToken(): Promise<string | null> {
  if (typeof window === "undefined") return null;
  const refreshToken = window.localStorage.getItem("refreshToken");
  if (!refreshToken) return null;

  const response = await fetch(`${API_URL}/auth/refresh`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ refreshToken })
  });

  let result: RefreshResponse = {};
  try {
    result = await response.json();
  } catch {
    // Keep the HTTP status when the server does not return JSON.
  }

  if (!response.ok) {
    clearSession();
    throw new ApiError(
      result.error?.message ?? `Session refresh failed with status ${response.status}`,
      response.status,
      result.error?.code
    );
  }

  if (!result.accessToken || !result.refreshToken) {
    clearSession();
    throw new ApiError("Session refresh returned an invalid token response.", 502);
  }

  window.localStorage.setItem("accessToken", result.accessToken);
  window.localStorage.setItem("refreshToken", result.refreshToken);
  window.dispatchEvent(new Event("authTokensUpdated"));
  return result.accessToken;
}

function refreshAccessToken(): Promise<string | null> {
  if (!refreshInProgress) {
    refreshInProgress = requestNewAccessToken().finally(() => {
      refreshInProgress = null;
    });
  }
  return refreshInProgress;
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  if (!API_URL) {
    throw new ApiError(
      "NEXT_PUBLIC_API_URL is not set. Configure it in frontend/.env.local.",
      500,
      "CONFIG_MISSING"
    );
  }

  const token = getAccessToken();
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string>)
  };
  if (token) headers["Authorization"] = `Bearer ${token}`;

  let res = await fetch(`${API_URL}${path}`, { ...options, headers });

  if (res.status === 401 && !path.startsWith("/auth/")) {
    const refreshedToken = await refreshAccessToken();
    if (refreshedToken) {
      headers["Authorization"] = `Bearer ${refreshedToken}`;
      res = await fetch(`${API_URL}${path}`, { ...options, headers });
    }

    if (res.status === 401) clearSession();
  }

  if (!res.ok) {
    let message = `Request failed with status ${res.status}`;
    let code: string | undefined;
    try {
      const body = await res.json();
      message =
        body?.error?.message ??
        body?.message ??
        (typeof body?.error === "string" ? body.error : message);
      code = body?.error?.code ?? body?.code;
      if (res.status >= 500 && body?.traceId) {
        message = `${message} (Request ID: ${body.traceId})`;
      }
    } catch {
      // response had no JSON body
    }
    throw new ApiError(message, res.status, code);
  }

  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  get: <T>(path: string) => apiFetch<T>(path, { method: "GET" }),
  post: <T>(path: string, body?: unknown) =>
    apiFetch<T>(path, { method: "POST", body: body ? JSON.stringify(body) : undefined }),
  put: <T>(path: string, body?: unknown) =>
    apiFetch<T>(path, { method: "PUT", body: body ? JSON.stringify(body) : undefined }),
  delete: <T>(path: string) => apiFetch<T>(path, { method: "DELETE" })
};
