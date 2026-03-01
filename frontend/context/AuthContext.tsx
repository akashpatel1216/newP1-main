import { createContext, useContext, useState, useEffect, type ReactNode } from "react";
import type { AuthState } from "../types";

interface AuthContextValue extends AuthState {
  login: (token: string, username: string) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

const TOKEN_KEY = "nlg_token";
const USERNAME_KEY = "nlg_username";

export function AuthProvider({ children }: { children: ReactNode }) {
  const [auth, setAuth] = useState<AuthState>(() => {
    const token = localStorage.getItem(TOKEN_KEY) ?? "";
    const username = localStorage.getItem(USERNAME_KEY) ?? "";
    return { isAuthenticated: !!token, token, username };
  });

  useEffect(() => {
    if (auth.token) {
      localStorage.setItem(TOKEN_KEY, auth.token);
      localStorage.setItem(USERNAME_KEY, auth.username);
    } else {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USERNAME_KEY);
    }
  }, [auth.token, auth.username]);

  const login = (token: string, username: string) =>
    setAuth({ isAuthenticated: true, token, username });

  const logout = () => setAuth({ isAuthenticated: false, token: "", username: "" });

  return (
    <AuthContext.Provider value={{ ...auth, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used inside AuthProvider");
  return ctx;
}
