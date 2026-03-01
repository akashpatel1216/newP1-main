import type { AuthResponse, LoginRequest, RegisterRequest } from "../types";

const AUTH_BASE = "/api/Auth";

async function authRequest<T>(path: string, body: unknown): Promise<T> {
  const res = await fetch(`${AUTH_BASE}${path}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  const data = await res.json() as T;
  return data;
}

export function register(request: RegisterRequest): Promise<AuthResponse> {
  return authRequest<AuthResponse>("/register", request);
}

export function login(request: LoginRequest): Promise<AuthResponse> {
  return authRequest<AuthResponse>("/login", request);
}
