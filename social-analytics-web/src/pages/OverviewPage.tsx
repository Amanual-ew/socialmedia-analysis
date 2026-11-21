import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api/client";
import { PLATFORMS } from "../api/types";
import type { CustomerSummary, Platform, SeriesMetric } from "../api/types";
import { useApi } from "../api/useApi";
import { GroupedBars, TrendChart } from "../components/Charts";
import type { BarRow } from "../components/Charts";
import {
  CardSkeleton,
  Card,
  Change,
  Empty,
  ErrorBox,
  Insights,
  KpiCard,
  KpiSkeleton,
  SortHeader,
  TableSkeleton,
  ToggleChip,
  inputClass,
  selectClass,
} from "../components/ui";
import { hasValues, mergeLines } from "../lib/chartData";
import {
  METRICS,
  PLATFORM_COLORS,
  customerColor,
  formatDay,
  formatNumber,
  formatPercent,
} from "../lib/format";
import { useRange } from "../lib/range";
import { useSort } from "../lib/useSort";

type PlatformMetric = "views" | "engagementRate" | "viralityRate";

const PLATFORM_METRICS: Array<{ value: PlatformMetric; label: string }> = [
  { value: "views", label: "Views" },
  { value: "engagementRate", label: "Engagement rate" },
  { value: "viralityRate", label: "Virality rate" },
];

function rate(numerator: number, denominator: number): number | null {
  return denominator > 0 ? (numerator * 100) / denominator : null;
}

export default function OverviewPage() {
  const { range } = useRange();
  const navigate = useNavigate();

  const [metric, setMetric] = useState<SeriesMetric>("views");
  const [platform, setPlatform] = useState<Platform | "">("");
  const [granularity, setGranularity] = useState<"" | "day" | "week">("");
  const [platformMetric, setPlatformMetric] = useState<PlatformMetric>("views");
  const [hidden, setHidden] = useState<number[]>([]);

  const compare = useApi(() => api.compareCustomers(range.from, range.to), [range.from, range.to]);

  const series = useApi(
    () =>
      api.series({
        metric,
        from: range.from,
        to: range.to,
        platform: platform || undefined,
        granularity: granularity || undefined,
      }),
    [metric, platform, granularity, range.from, range.to],
  );

  function toggleCustomer(clientId: number) {
    setHidden((current) =>
      current.includes(clientId) ? current.filter((id) => id !== clientId) : [...current, clientId],
    );
  }

  function openCustomer(clientId: number) {
    navigate(`/customers/${clientId}`);
  }

  if (compare.loading && !compare.data) {
    return (
      <div className="space-y-6">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <KpiSkeleton />
          <KpiSkeleton />
          <KpiSkeleton />
          <KpiSkeleton />
        </div>
        <CardSkeleton height={300} />
        <CardSkeleton height={260} />
      </div>
    );
  }

  if (compare.error) {
    return <ErrorBox message={compare.error} />;
  }

  const data = compare.data;

  if (!data || data.customers.length === 0) {
    return (
      <Card>
        <Empty>
          No data yet. <Link className="text-blue-600 underline" to="/upload">Upload a CSV file</Link> to get started.
        </Empty>
      </Card>
    );
  }

  const customers = data.customers;
  const allIds = customers.map((c) => c.clientId);

  const totalViews = customers.reduce((sum, c) => sum + c.total.views, 0);
  const totalInteractions = customers.reduce((sum, c) => sum + c.total.interactions, 0);
  const totalShares = customers.reduce((sum, c) => sum + c.total.shares, 0);

  const trendLines = (series.data?.series ?? []).map((s) => ({
    key: `c${s.clientId}`,
    label: s.clientName,
    color: customerColor(s.clientId, allIds),
    points: s.points,
  }));

  const trendRows = mergeLines(trendLines.map((l) => ({ key: l.key, points: l.points })));
  const visibleLines = trendLines.filter((l) => !hidden.includes(Number(l.key.slice(1))));

  const platformRows: BarRow[] = customers
    .filter((c) => !hidden.includes(c.clientId))
    .map((c) => {
      const row: BarRow = { name: c.clientName, clientId: c.clientId };

      for (const p of PLATFORMS) {
        const found = c.platforms.find((x) => x.platform === p);
        row[p] = found ? found.metrics[platformMetric] : null;
      }

      return row;
    });

  return (
    <div className="space-y-6">
      <p className="text-sm text-slate-500">
        {formatDay(data.period.from)} – {formatDay(data.period.to)}, compared with {formatDay(data.period.previousFrom)}{" "}
        – {formatDay(data.period.previousTo)}
      </p>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <KpiCard label="Customers" value={String(customers.length)} />
        <KpiCard label="Total views" value={formatNumber(totalViews)} />
        <KpiCard
          label="Engagement rate"
          value={formatPercent(rate(totalInteractions, totalViews))}
          hint={`${formatNumber(totalInteractions)} interactions`}
        />
        <KpiCard
          label="Virality rate"
          value={formatPercent(rate(totalShares, totalViews))}
          hint={`${formatNumber(totalShares)} shares`}
        />
      </div>

      <Card title="What stands out">
        <Insights items={data.insights} />
      </Card>

      <Card
        title="Customers over time"
        action={
          <div className="flex flex-wrap gap-2">
            <select
              className={selectClass}
              value={metric}
              onChange={(e) => setMetric(e.target.value as SeriesMetric)}
              aria-label="Metric"
            >
              {(Object.keys(METRICS) as SeriesMetric[]).map((m) => (
                <option key={m} value={m}>
                  {METRICS[m].label}
                </option>
              ))}
            </select>
            <select
              className={selectClass}
              value={platform}
              onChange={(e) => setPlatform(e.target.value as Platform | "")}
              aria-label="Platform"
            >
              <option value="">All platforms</option>
              {PLATFORMS.map((p) => (
                <option key={p} value={p}>
                  {p}
                </option>
              ))}
            </select>
            <select
              className={selectClass}
              value={granularity}
              onChange={(e) => setGranularity(e.target.value as "" | "day" | "week")}
              aria-label="Grouping"
            >
              <option value="">Auto</option>
              <option value="day">By day</option>
              <option value="week">By week</option>
            </select>
          </div>
        }
      >
        <div className="mb-3 flex flex-wrap items-center gap-2">
          {customers.map((c) => (
            <ToggleChip
              key={c.clientId}
              label={c.clientName}
              color={customerColor(c.clientId, allIds)}
              active={!hidden.includes(c.clientId)}
              onClick={() => toggleCustomer(c.clientId)}
            />
          ))}
          {hidden.length > 0 && (
            <button
              type="button"
              onClick={() => setHidden([])}
              className="text-sm text-blue-600 hover:underline"
            >
              Show all
            </button>
          )}
        </div>

        <div className={`transition-opacity ${series.loading ? "opacity-50" : "opacity-100"}`}>
          {series.error ? (
            <ErrorBox message={series.error} />
          ) : !series.data ? (
            <TableSkeleton rows={6} />
          ) : visibleLines.length === 0 ? (
            <Empty>All customers are hidden. Click a name above to show it again.</Empty>
          ) : !hasValues(visibleLines.map((l) => ({ key: l.key, points: l.points }))) ? (
            <Empty>No {METRICS[metric].label.toLowerCase()} data for this selection.</Empty>
          ) : (
            <TrendChart
              rows={trendRows}
              lines={trendLines}
              metric={metric}
              hidden={hidden.map((id) => `c${id}`)}
              onToggle={(key) => toggleCustomer(Number(key.slice(1)))}
              onLineClick={(key) => openCustomer(Number(key.slice(1)))}
            />
          )}
        </div>

        <p className="mt-2 text-xs text-slate-500">
          Hover a name to highlight its line. Click a name to hide or show it. Click a line to open that customer.
          {metric === "followers" && " Followers only exist for accounts whose files included them."}
        </p>
      </Card>

      <Card
        title="Platforms compared"
        action={
          <select
            className={selectClass}
            value={platformMetric}
            onChange={(e) => setPlatformMetric(e.target.value as PlatformMetric)}
            aria-label="Platform metric"
          >
            {PLATFORM_METRICS.map((m) => (
              <option key={m.value} value={m.value}>
                {m.label}
              </option>
            ))}
          </select>
        }
      >
        {platformRows.length === 0 ? (
          <Empty>All customers are hidden.</Empty>
        ) : (
          <GroupedBars
            rows={platformRows}
            bars={PLATFORMS.map((p) => ({ key: p, label: p, color: PLATFORM_COLORS[p] }))}
            metric={platformMetric}
            onGroupClick={(row) => openCustomer(Number(row.clientId))}
          />
        )}
        <p className="mt-2 text-xs text-slate-500">Click a bar to open that customer.</p>
      </Card>

      <Card title="Customers compared">
        <CustomerTable customers={customers} allIds={allIds} hidden={hidden} onOpen={openCustomer} />
      </Card>
    </div>
  );
}

// ---------------------------------------------------------------------------------------------
// Customer table: search, click a heading to sort, best and lowest value of each column marked
// ---------------------------------------------------------------------------------------------

interface Column {
  key: string;
  label: string;
  align: "left" | "right";
  get: (c: CustomerSummary) => number | string | null;
}

const COLUMNS: Column[] = [
  { key: "name", label: "Customer", align: "left", get: (c) => c.clientName },
  { key: "views", label: "Views", align: "right", get: (c) => c.total.views },
  { key: "change", label: "Views change", align: "right", get: (c) => c.total.viewsChangePct },
  { key: "interactions", label: "Interactions", align: "right", get: (c) => c.total.interactions },
  { key: "engagement", label: "Engagement", align: "right", get: (c) => c.total.engagementRate },
  { key: "virality", label: "Virality", align: "right", get: (c) => c.total.viralityRate },
  { key: "followers", label: "Follower growth", align: "right", get: (c) => c.total.followersGrowthPct },
];

const ACCESSORS = Object.fromEntries(COLUMNS.map((col) => [col.key, col.get]));

function CustomerTable({
  customers,
  allIds,
  hidden,
  onOpen,
}: {
  customers: CustomerSummary[];
  allIds: number[];
  hidden: number[];
  onOpen: (clientId: number) => void;
}) {
  const [search, setSearch] = useState("");

  const filtered = customers.filter((c) => c.clientName.toLowerCase().includes(search.trim().toLowerCase()));
  const { sorted, sortKey, sortDir, toggle } = useSort(filtered, ACCESSORS, "views", "desc");

  // Highest and lowest value of each number column among the rows shown.
  const extremes: Record<string, { max: number; min: number } | null> = {};

  for (const col of COLUMNS) {
    if (col.key === "name") {
      continue;
    }

    const values = sorted.map((c) => col.get(c)).filter((v): v is number => typeof v === "number");
    const max = Math.max(...values);
    const min = Math.min(...values);

    extremes[col.key] = values.length >= 2 && max !== min ? { max, min } : null;
  }

  function cellTint(key: string, c: CustomerSummary): string {
    const extreme = extremes[key];
    const value = ACCESSORS[key](c);

    if (!extreme || typeof value !== "number") {
      return "";
    }

    if (value === extreme.max) return "bg-emerald-50";
    if (value === extreme.min) return "bg-rose-50";
    return "";
  }

  return (
    <div className="space-y-3">
      <input
        className={`${inputClass} max-w-xs`}
        placeholder="Search customers..."
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        aria-label="Search customers"
      />

      <div className="overflow-x-auto">
        <table className="w-full min-w-[720px] text-left text-sm">
          <thead className="text-xs text-slate-500">
            <tr>
              {COLUMNS.map((col) => (
                <SortHeader
                  key={col.key}
                  label={col.label}
                  align={col.align}
                  active={sortKey === col.key}
                  dir={sortDir}
                  onClick={() => toggle(col.key)}
                />
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {sorted.length === 0 && (
              <tr>
                <td colSpan={COLUMNS.length} className="py-6 text-center text-slate-500">
                  No customer matches "{search}".
                </td>
              </tr>
            )}
            {sorted.map((c) => (
              <tr
                key={c.clientId}
                tabIndex={0}
                onClick={() => onOpen(c.clientId)}
                onKeyDown={(e) => {
                  if (e.key === "Enter") onOpen(c.clientId);
                }}
                className={`cursor-pointer hover:bg-slate-50 ${hidden.includes(c.clientId) ? "opacity-50" : ""}`}
              >
                <td className="py-2.5 pr-4">
                  <span className="inline-flex items-center gap-2 font-medium text-slate-900">
                    <span
                      className="h-2.5 w-2.5 rounded-full"
                      style={{ backgroundColor: customerColor(c.clientId, allIds) }}
                    />
                    {c.clientName}
                  </span>
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("views", c)}`}>
                  {formatNumber(c.total.views)}
                  <span className="ml-1 text-xs text-slate-400">#{c.rankByViews}</span>
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("change", c)}`}>
                  <Change value={c.total.viewsChangePct} />
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("interactions", c)}`}>
                  {formatNumber(c.total.interactions)}
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("engagement", c)}`}>
                  {formatPercent(c.total.engagementRate)}
                  {c.rankByEngagement !== null && (
                    <span className="ml-1 text-xs text-slate-400">#{c.rankByEngagement}</span>
                  )}
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("virality", c)}`}>
                  {formatPercent(c.total.viralityRate)}
                </td>
                <td className={`py-2.5 pr-4 text-right ${cellTint("followers", c)}`}>
                  {c.total.followersGrowthPct === null ? (
                    <span className="text-slate-400">–</span>
                  ) : (
                    <Change value={c.total.followersGrowthPct} />
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <p className="text-xs text-slate-500">
        Click a heading to sort, click a row to open the customer. Green marks the best value in a column, red the
        lowest. Engagement = (likes + comments + shares + saves) / views. Virality = shares / views. Follower growth
        only appears where the uploaded files had followers.
      </p>
    </div>
  );
}
