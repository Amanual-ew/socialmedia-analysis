import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api } from "../api/client";
import { PLATFORMS } from "../api/types";
import type { CustomerSummary, SeriesMetric } from "../api/types";
import { useApi } from "../api/useApi";
import { TrendChart } from "../components/Charts";
import {
  Card,
  CardSkeleton,
  Empty,
  ErrorBox,
  KpiSkeleton,
  TableSkeleton,
  selectClass,
} from "../components/ui";
import { hasValues, mergeLines } from "../lib/chartData";
import { METRICS, customerColor, formatChange, formatNumber, formatPercent } from "../lib/format";
import { useRange } from "../lib/range";

const TREND_METRICS: SeriesMetric[] = ["views", "interactions", "engagementRate", "viralityRate", "followers"];

type Kind = "count" | "percent" | "change";

interface Row {
  label: string;
  kind: Kind;
  get: (c: CustomerSummary) => number | null;
}

function platformValue(c: CustomerSummary, platform: string, field: "views" | "engagementRate"): number | null {
  const found = c.platforms.find((p) => p.platform === platform);
  return found ? found.metrics[field] : null;
}

const ROWS: Row[] = [
  { label: "Views", kind: "count", get: (c) => c.total.views },
  { label: "Views change", kind: "change", get: (c) => c.total.viewsChangePct },
  { label: "Interactions", kind: "count", get: (c) => c.total.interactions },
  { label: "Shares", kind: "count", get: (c) => c.total.shares },
  { label: "Engagement rate", kind: "percent", get: (c) => c.total.engagementRate },
  { label: "Virality rate", kind: "percent", get: (c) => c.total.viralityRate },
  { label: "Follower growth", kind: "change", get: (c) => c.total.followersGrowthPct },
  ...PLATFORMS.flatMap<Row>((p) => [
    { label: `${p} views`, kind: "count", get: (c) => platformValue(c, p, "views") },
    { label: `${p} engagement`, kind: "percent", get: (c) => platformValue(c, p, "engagementRate") },
  ]),
];

function show(kind: Kind, value: number | null): string {
  if (value === null) return "–";
  if (kind === "count") return formatNumber(value);
  if (kind === "percent") return formatPercent(value);
  return formatChange(value);
}

/** How far ahead the leader is: a percentage for counts, percentage points for rates. */
function gap(kind: Kind, a: number | null, b: number | null): string {
  if (a === null || b === null || a === b) return "";

  const high = Math.max(a, b);
  const low = Math.min(a, b);

  if (kind === "count") {
    return low > 0 ? `+${(((high - low) * 100) / low).toFixed(0)}%` : "";
  }

  return `+${(high - low).toFixed(2)} pts`;
}

export default function ComparePage() {
  const { range } = useRange();
  const [params, setParams] = useSearchParams();
  const [metric, setMetric] = useState<SeriesMetric>("views");

  const compare = useApi(() => api.compareCustomers(range.from, range.to), [range.from, range.to]);

  const customers = compare.data?.customers ?? [];
  const allIds = customers.map((c) => c.clientId);

  const wantedA = Number(params.get("a"));
  const wantedB = Number(params.get("b"));

  const a = customers.find((c) => c.clientId === wantedA) ?? customers[0];
  const b = customers.find((c) => c.clientId === wantedB && c.clientId !== a?.clientId) ??
    customers.find((c) => c.clientId !== a?.clientId);

  const aId = a?.clientId;
  const bId = b?.clientId;

  const trend = useApi(async () => {
    if (aId === undefined || bId === undefined) {
      return null;
    }

    return api.series({ metric, clientIds: `${aId},${bId}`, from: range.from, to: range.to });
  }, [aId, bId, metric, range.from, range.to]);

  function choose(which: "a" | "b", value: number) {
    // Both sides must be different customers: choosing the one already on the other side swaps them.
    let newA: number | undefined = aId;
    let newB: number | undefined = bId;

    if (which === "a") {
      newA = value;
      if (newB === value) newB = aId;
    } else {
      newB = value;
      if (newA === value) newA = bId;
    }

    const next = new URLSearchParams();
    if (newA !== undefined) next.set("a", String(newA));
    if (newB !== undefined) next.set("b", String(newB));

    setParams(next, { replace: true });
  }

  function swap() {
    if (aId === undefined || bId === undefined) return;
    setParams(new URLSearchParams({ a: String(bId), b: String(aId) }), { replace: true });
  }

  if (compare.loading && !compare.data) {
    return (
      <div className="space-y-6">
        <div className="grid gap-4 sm:grid-cols-2">
          <KpiSkeleton />
          <KpiSkeleton />
        </div>
        <CardSkeleton height={300} />
      </div>
    );
  }

  if (compare.error) {
    return <ErrorBox message={compare.error} />;
  }

  if (!a || !b) {
    return (
      <Card>
        <Empty>
          You need at least two customers to compare. <Link className="text-blue-600 underline" to="/upload">Upload data</Link>.
        </Empty>
      </Card>
    );
  }

  const colorA = customerColor(a.clientId, allIds);
  const colorB = customerColor(b.clientId, allIds);

  const series = trend.data?.series ?? [];
  const lines = series.map((s) => ({
    key: `c${s.clientId}`,
    label: s.clientName,
    color: s.clientId === a.clientId ? colorA : colorB,
    points: s.points,
  }));
  const trendInput = lines.map((l) => ({ key: l.key, points: l.points }));

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-xl font-semibold text-slate-900">Compare two customers</h1>
        <p className="text-sm text-slate-500">Pick two customers to see where each one is stronger.</p>
      </div>

      <Card>
        <div className="flex flex-wrap items-center gap-3">
          <span className="h-3 w-3 rounded-full" style={{ backgroundColor: colorA }} />
          <select
            className={selectClass}
            value={a.clientId}
            onChange={(e) => choose("a", Number(e.target.value))}
            aria-label="First customer"
          >
            {customers.map((c) => (
              <option key={c.clientId} value={c.clientId}>
                {c.clientName}
              </option>
            ))}
          </select>

          <button
            type="button"
            onClick={swap}
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
            aria-label="Swap customers"
          >
            ⇄ Swap
          </button>

          <span className="h-3 w-3 rounded-full" style={{ backgroundColor: colorB }} />
          <select
            className={selectClass}
            value={b.clientId}
            onChange={(e) => choose("b", Number(e.target.value))}
            aria-label="Second customer"
          >
            {customers.map((c) => (
              <option key={c.clientId} value={c.clientId}>
                {c.clientName}
              </option>
            ))}
          </select>
        </div>
      </Card>

      <Card title="Side by side">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[560px] text-left text-sm">
            <thead className="text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="py-2 pr-4 font-medium">Measure</th>
                <th className="py-2 pr-4 text-right font-medium">
                  <Link to={`/customers/${a.clientId}`} className="hover:text-blue-700 hover:underline">
                    {a.clientName}
                  </Link>
                </th>
                <th className="py-2 pr-4 text-right font-medium">
                  <Link to={`/customers/${b.clientId}`} className="hover:text-blue-700 hover:underline">
                    {b.clientName}
                  </Link>
                </th>
                <th className="py-2 text-right font-medium">Leader</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {ROWS.map((row) => {
                const va = row.get(a);
                const vb = row.get(b);
                const comparable = va !== null && vb !== null && va !== vb;
                const aWins = comparable && (va as number) > (vb as number);
                const bWins = comparable && (vb as number) > (va as number);

                return (
                  <tr key={row.label}>
                    <td className="py-2.5 pr-4 text-slate-600">{row.label}</td>
                    <td className={`py-2.5 pr-4 text-right ${aWins ? "bg-emerald-50 font-semibold" : ""}`}>
                      {show(row.kind, va)}
                    </td>
                    <td className={`py-2.5 pr-4 text-right ${bWins ? "bg-emerald-50 font-semibold" : ""}`}>
                      {show(row.kind, vb)}
                    </td>
                    <td className="py-2.5 text-right text-xs text-slate-500">
                      {comparable ? `${aWins ? a.clientName : b.clientName} ${gap(row.kind, va, vb)}` : "–"}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <p className="mt-3 text-xs text-slate-500">
          Green marks the higher value. A dash means one of them has no data for that measure (for example no
          follower file, or no posts on that platform).
        </p>
      </Card>

      <Card
        title="Over time"
        action={
          <select
            className={selectClass}
            value={metric}
            onChange={(e) => setMetric(e.target.value as SeriesMetric)}
            aria-label="Metric"
          >
            {TREND_METRICS.map((m) => (
              <option key={m} value={m}>
                {METRICS[m].label}
              </option>
            ))}
          </select>
        }
      >
        <div className={`transition-opacity ${trend.loading ? "opacity-50" : "opacity-100"}`}>
          {trend.error ? (
            <ErrorBox message={trend.error} />
          ) : !trend.data ? (
            <TableSkeleton rows={6} />
          ) : !hasValues(trendInput) ? (
            <Empty>No {METRICS[metric].label.toLowerCase()} data for these two customers.</Empty>
          ) : (
            <TrendChart rows={mergeLines(trendInput)} lines={lines} metric={metric} />
          )}
        </div>
      </Card>
    </div>
  );
}
