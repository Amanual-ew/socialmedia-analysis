import { useRef, useState } from "react";
import type { FormEvent } from "react";
import { api, errorMessage } from "../api/client";
import { PLATFORMS } from "../api/types";
import type { Platform, UploadResult } from "../api/types";
import { useApi } from "../api/useApi";
import { Card, Empty, ErrorBox, Loading, PlatformBadge, inputClass, primaryButtonClass } from "../components/ui";
import { formatDateTime } from "../lib/format";

const NEW_CUSTOMER = "new";

export default function UploadPage() {
  const [reload, setReload] = useState(0);

  const clients = useApi(() => api.clients(), [reload]);
  const uploads = useApi(() => api.uploads(), [reload]);

  const [clientChoice, setClientChoice] = useState<string>("");
  const [newName, setNewName] = useState("");
  const [platform, setPlatform] = useState<Platform>("TikTok");
  const [accountName, setAccountName] = useState("");
  const [file, setFile] = useState<File | null>(null);

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<UploadResult | null>(null);

  const fileInput = useRef<HTMLInputElement>(null);

  const list = clients.data ?? [];
  const creating = clientChoice === NEW_CUSTOMER || (list.length === 0 && !clients.loading);
  const effectiveChoice = creating ? NEW_CUSTOMER : clientChoice || (list[0] ? String(list[0].id) : "");

  async function submit(event: FormEvent) {
    event.preventDefault();

    if (!file) {
      setError("Choose a CSV file first.");
      return;
    }

    setBusy(true);
    setError(null);
    setResult(null);

    try {
      let clientId: number;

      if (effectiveChoice === NEW_CUSTOMER) {
        const created = await api.createClient(newName.trim());
        clientId = created.id;
        setClientChoice(String(created.id));
        setNewName("");
      } else {
        clientId = Number(effectiveChoice);
      }

      const form = new FormData();
      form.append("clientId", String(clientId));
      form.append("platform", platform);
      form.append("file", file);

      if (accountName.trim() !== "") {
        form.append("accountName", accountName.trim());
      }

      const uploaded = await api.upload(form);
      setResult(uploaded);
      setFile(null);

      if (fileInput.current) {
        fileInput.current.value = "";
      }

      setReload((n) => n + 1);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-xl font-semibold text-slate-900">Upload data</h1>
        <p className="text-sm text-slate-500">
          One CSV at a time: pick the customer and the platform the file came from. Uploading the same file twice
          changes nothing.
        </p>
      </div>

      <Card>
        <form onSubmit={submit} className="grid max-w-2xl gap-4">
          <label className="block text-sm font-medium text-slate-700">
            Customer
            <select
              className={`${inputClass} mt-1`}
              value={effectiveChoice}
              onChange={(e) => setClientChoice(e.target.value)}
            >
              {list.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
              <option value={NEW_CUSTOMER}>+ New customer...</option>
            </select>
          </label>

          {creating && (
            <label className="block text-sm font-medium text-slate-700">
              New customer name
              <input
                className={`${inputClass} mt-1`}
                value={newName}
                onChange={(e) => setNewName(e.target.value)}
                placeholder="for example user4"
                required
                minLength={2}
              />
            </label>
          )}

          <label className="block text-sm font-medium text-slate-700">
            Platform
            <select
              className={`${inputClass} mt-1`}
              value={platform}
              onChange={(e) => setPlatform(e.target.value as Platform)}
            >
              {PLATFORMS.map((p) => (
                <option key={p} value={p}>
                  {p}
                </option>
              ))}
            </select>
          </label>

          <label className="block text-sm font-medium text-slate-700">
            Account name <span className="font-normal text-slate-400">(optional)</span>
            <input
              className={`${inputClass} mt-1`}
              value={accountName}
              onChange={(e) => setAccountName(e.target.value)}
              placeholder="Only needed if the customer has several accounts on this platform"
            />
          </label>

          <label className="block text-sm font-medium text-slate-700">
            CSV file
            <input
              ref={fileInput}
              type="file"
              accept=".csv,text/csv"
              onChange={(e) => setFile(e.target.files?.[0] ?? null)}
              className="mt-1 block w-full text-sm text-slate-600 file:mr-3 file:rounded-lg file:border-0 file:bg-slate-100 file:px-3 file:py-2 file:text-sm file:font-medium file:text-slate-700 hover:file:bg-slate-200"
            />
          </label>

          {error && <ErrorBox message={error} />}

          <div>
            <button type="submit" disabled={busy || !file} className={primaryButtonClass}>
              {busy ? "Uploading..." : "Upload"}
            </button>
          </div>
        </form>
      </Card>

      {result && (
        <Card title="Upload finished">
          <div className="space-y-2 text-sm text-slate-700">
            <p>
              <span className="font-medium">{result.accountName}</span>
              {result.accountCreated ? " (new account created)" : ""} · read as a{" "}
              <span className="font-medium">{result.kind}</span> file.
            </p>
            <p>
              {result.rowsRead} rows read, {result.rowsImported} imported ({result.inserted} new, {result.updated}{" "}
              updated), {result.rowsSkipped} skipped.
            </p>
            {result.warnings.length > 0 && (
              <div>
                <div className="font-medium text-amber-700">Warnings</div>
                <ul className="list-disc pl-5 text-amber-700">
                  {result.warnings.map((w) => (
                    <li key={w}>{w}</li>
                  ))}
                </ul>
              </div>
            )}
            {result.ignoredColumns.length > 0 && (
              <p className="text-slate-500">
                Columns not used: {result.ignoredColumns.join(", ")}. If one of these should count, tell the developer
                its name.
              </p>
            )}
          </div>
        </Card>
      )}

      <Card title="Recent uploads">
        {uploads.error ? (
          <ErrorBox message={uploads.error} />
        ) : uploads.loading && !uploads.data ? (
          <Loading />
        ) : (uploads.data ?? []).length === 0 ? (
          <Empty>No uploads yet.</Empty>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[640px] text-left text-sm">
              <thead className="text-xs uppercase tracking-wide text-slate-500">
                <tr>
                  <th className="py-2 pr-4 font-medium">When</th>
                  <th className="py-2 pr-4 font-medium">Customer</th>
                  <th className="py-2 pr-4 font-medium">Platform</th>
                  <th className="py-2 pr-4 font-medium">File</th>
                  <th className="py-2 pr-4 text-right font-medium">Rows</th>
                  <th className="py-2 font-medium">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {(uploads.data ?? []).map((u) => (
                  <tr key={u.id}>
                    <td className="py-2 pr-4 text-slate-500">{formatDateTime(u.uploadedAt)}</td>
                    <td className="py-2 pr-4">{u.clientName ?? "–"}</td>
                    <td className="py-2 pr-4">
                      <PlatformBadge platform={u.platform} />
                    </td>
                    <td className="py-2 pr-4 text-slate-700">{u.fileName}</td>
                    <td className="py-2 pr-4 text-right">{u.rowsImported}</td>
                    <td className="py-2">
                      <span className={u.status === "Failed" ? "text-rose-600" : "text-slate-700"}>{u.status}</span>
                      {u.errorMessage && <span className="ml-2 text-xs text-rose-600">{u.errorMessage}</span>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </div>
  );
}
