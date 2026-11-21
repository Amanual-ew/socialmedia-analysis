import { useState } from "react";
import type { FormEvent } from "react";
import { api, errorMessage } from "../api/client";
import { useApi } from "../api/useApi";
import { useAuth } from "../auth/AuthContext";
import { ErrorBox, Loading, inputClass, primaryButtonClass } from "../components/ui";

export default function LoginPage() {
  const { login, register } = useAuth();
  const status = useApi(() => api.registrationStatus(), []);

  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const creating = status.data?.registrationOpen === true;

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);

    try {
      if (creating) {
        await register(fullName.trim(), email.trim(), password);
      } else {
        await login(email.trim(), password);
      }
    } catch (e) {
      setError(errorMessage(e));
      setBusy(false);
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center px-4">
      <div className="w-full max-w-sm rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <h1 className="text-xl font-semibold text-slate-900">Social Analytics</h1>

        {status.loading && !status.data && <Loading />}

        {status.error && (
          <div className="mt-4">
            <ErrorBox message={status.error} />
          </div>
        )}

        {status.data && (
          <form onSubmit={submit} className="mt-4 space-y-4">
            <p className="text-sm text-slate-600">
              {creating
                ? "Create the owner account. This only works once; after that the app is login only."
                : "Log in to see your customers' analytics."}
            </p>

            {creating && (
              <label className="block text-sm font-medium text-slate-700">
                Full name
                <input
                  className={`${inputClass} mt-1`}
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  required
                  minLength={2}
                  autoComplete="name"
                />
              </label>
            )}

            <label className="block text-sm font-medium text-slate-700">
              Email
              <input
                className={`${inputClass} mt-1`}
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
                autoComplete="email"
              />
            </label>

            <label className="block text-sm font-medium text-slate-700">
              Password
              <input
                className={`${inputClass} mt-1`}
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                minLength={creating ? 8 : 1}
                autoComplete={creating ? "new-password" : "current-password"}
              />
            </label>

            {error && <ErrorBox message={error} />}

            <button type="submit" disabled={busy} className={`${primaryButtonClass} w-full`}>
              {busy ? "Please wait..." : creating ? "Create account" : "Log in"}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}
