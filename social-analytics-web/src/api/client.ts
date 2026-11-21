import type {
  AuthResponse,
  Client,
  CustomerDetail,
  CustomersComparison,
  Platform,
  PostsResult,
  PostType,
  SeriesMetric,
  SeriesResult,
  UploadRecord,
  UploadResult,
  User,
} from "./types";

export const API_URL: string = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

const TOKEN_KEY = "sa_token";

export function getToken(): string | null {
  try {
    return localStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setToken(token: string | null): void {
  try {
    if (token) {
      localStorage.setItem(TOKEN_KEY, token);
    } else {
      localStorage.removeItem(TOKEN_KEY);
    }
  } catch {
    // Storage can be blocked; the app then simply asks for login again after a reload.
  }
}

export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

let unauthorizedHandler: (() => void) | null = null;

/** Called when a request that had a token comes back 401 (expired or invalid token). */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  unauthorizedHandler = handler;
}

function describeError(status: number, body: unknown): string {
  if (body && typeof body === "object") {
    const problem = body as {
      detail?: string;
      title?: string;
      errors?: Record<string, string[]>;
    };

    if (problem.errors) {
      const messages = Object.values(problem.errors).flat();
      if (messages.length > 0) {
        return messages.join(" ");
      }
    }

    if (problem.detail) {
      return problem.detail;
    }

    if (problem.title) {
      return problem.title;
    }
  }

  return `Request failed (${status}).`;
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  const token = getToken();

  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  if (init.body && !(init.body instanceof FormData)) {
    headers.set("Content-Type", "application/json");
  }

  let response: Response;

  try {
    response = await fetch(`${API_URL}${path}`, { ...init, headers });
  } catch {
    throw new ApiError(0, `Cannot reach the API at ${API_URL}. Is it running?`);
  }

  if (response.status === 401 && token && unauthorizedHandler) {
    unauthorizedHandler();
  }

  if (!response.ok) {
    let body: unknown = null;

    try {
      body = await response.json();
    } catch {
      // The error had no JSON body.
    }

    throw new ApiError(response.status, describeError(response.status, body));
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

function query(params: Record<string, string | number | null | undefined>): string {
  const search = new URLSearchParams();

  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      search.set(key, String(value));
    }
  }

  const text = search.toString();
  return text ? `?${text}` : "";
}

export interface SeriesParams {
  metric: SeriesMetric;
  from: string;
  to: string;
  platform?: Platform;
  granularity?: "day" | "week";
  clientIds?: string;
}

export interface PostsParams {
  from: string;
  to: string;
  clientId?: number;
  platform?: Platform;
  type?: PostType;
  take?: number;
}

export const api = {
  registrationStatus: () => request<{ registrationOpen: boolean }>("/api/auth/registration-status"),

  login: (email: string, password: string) =>
    request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    }),

  register: (fullName: string, email: string, password: string) =>
    request<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ fullName, email, password }),
    }),

  me: () => request<User>("/api/auth/me"),

  clients: () => request<Client[]>("/api/clients"),

  createClient: (name: string) =>
    request<Client>("/api/clients", {
      method: "POST",
      body: JSON.stringify({ name }),
    }),

  compareCustomers: (from: string, to: string) =>
    request<CustomersComparison>(`/api/analytics/customers${query({ from, to })}`),

  customerDetail: (clientId: number, from: string, to: string) =>
    request<CustomerDetail>(`/api/analytics/customers/${clientId}${query({ from, to })}`),

  series: (params: SeriesParams) =>
    request<SeriesResult>(`/api/analytics/series${query({ ...params })}`),

  posts: (params: PostsParams) => request<PostsResult>(`/api/analytics/posts${query({ ...params })}`),

  uploads: () => request<UploadRecord[]>("/api/uploads"),

  upload: (form: FormData) =>
    request<UploadResult>("/api/uploads", {
      method: "POST",
      body: form,
    }),
};

export function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "Something went wrong.";
}
