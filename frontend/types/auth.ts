/**
 * Authentication-domain type definitions aligned with backend UserModels.cs.
 * Grouped here so auth types stay together and separate from game types.
 */

export interface RegisterRequest {
  username: string
  password: string
}

export interface LoginRequest {
  username: string
  password: string
}

/** Returned by /api/Auth/register and /api/Auth/login on success */
export interface AuthResponse {
  success: boolean
  token: string
  username: string
  message: string
}

/** Client-side auth state held in AuthContext */
export interface AuthState {
  isAuthenticated: boolean
  username: string
  token: string
}
