import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import type { ReactNode } from "react";
import { api, getToken, setToken, setUnauthorizedHandler } from "../api/client";
import type { AuthResponse, User } from "../api/types";

type Status = "loading" | "anonymous" | "authenticated";

interface AuthValue {
  status: Status;
  user: User | null;
  login: (email: string, password: string) => Promise<void>;
  register: (fullName: string, email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<Status>(getToken() ? "loading" : "anonymous");
  const [user, setUser] = useState<User | null>(null);

  const logout = useCallback(() => {
    setToken(null);
    setUser(null);
    setStatus("anonymous");
  }, []);

  const accept = useCallback((response: AuthResponse) => {
    setToken(response.token);
    setUser(response.user);
    setStatus("authenticated");
  }, []);

  // A saved token is checked once when the app opens.
  useEffect(() => {
    if (!getToken()) {
      return;
    }

    let cancelled = false;

    api
      .me()
      .then((me) => {
        if (!cancelled) {
          setUser(me);
          setStatus("authenticated");
        }
      })
      .catch(() => {
        if (!cancelled) {
          logout();
        }
      });

    return () => {
      cancelled = true;
    };
  }, [logout]);

  // An expired token during use sends the person back to the login screen.
  useEffect(() => {
    setUnauthorizedHandler(logout);
    return () => setUnauthorizedHandler(null);
  }, [logout]);

  const value = useMemo<AuthValue>(
    () => ({
      status,
      user,
      logout,
      login: async (email, password) => accept(await api.login(email, password)),
      register: async (fullName, email, password) => accept(await api.register(fullName, email, password)),
    }),
    [status, user, logout, accept],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthValue {
  const value = useContext(AuthContext);

  if (!value) {
    throw new Error("useAuth must be used inside AuthProvider");
  }

  return value;
}
