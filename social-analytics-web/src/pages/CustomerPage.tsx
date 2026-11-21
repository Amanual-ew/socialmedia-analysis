import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api/client";
import { PLATFORMS } from "../api/types";
import type { SeriesMetric } from "../api/types";
import { useApi } from "../api/useApi";
import { TrendChart } from "../components/Charts";
import {
  Card,
  CardSkeleton,
  Change,
  Empty,
  ErrorBox,
  Insights,
  KpiCard,
  KpiSkeleton,
  PlatformBadge,
  Skeleton,
  TableSkeleton,
  selectClass,
} from "../components/ui";
import { hasValues, mergeLines } from "../lib/chartData";
import { METRICS, PLATFORM_COLORS, formatDay, formatNumber, formatPercent } from "../lib/format";
import { useRange } from "../lib/range";

const PLATFORM_TREND_METRICS: SeriesMetric[] = ["views", "interactions", "engagementRate", "viralityRate"];

export default function CustomerPage() {
  const { clientId } = useParams();
  const id = Number(clientId);
  const { range } = useRange();

  const [metric, setMetric] = useState<SeriesMetric>("views");
  const [hiddenPlatforms, setHiddenPlatforms] = useState<string[]>([]);

  const detail = useApi(() => api.customerDetail(id, range.from, range.to), [id, range.from, range.to]);

  const platformLines = useApi(async () => {
    const results = await Promise.all(
      PLATFORMS.map((platform) =>
        api.series({ metric, platform, clientIds: String(id), from: range.from, to: range.to }),
      ),
    );

    return PLATFORMS.map((platform, index) => ({
      key: platform,
      points: results[index].series[0]?.points ?? [],
    }));
  }, [id, metric, range.from, range.to]);

  const followers = useApi(
    () => api.series({ metric: "followers", clientIds: String(id), from: range.from, to: range.to }),
    [id, range.from, range.to],
  );

  function togglePlatform(key: string) {
    setHiddenPlatforms((current) =>
      current.includes(key) ? current.filter((k) => k !== key) : [...current, key],
    );
  }

  if (!Number.isFinite(id)) {
    return <ErrorBox message="Unknown customer." />;
  }

  if (detail.loading && !detail.data) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-7 w-48" />
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <KpiSkeleton />
          <KpiSkeleton />
          <KpiSkeleton />
          <KpiSkeleton />
        </div>
        <CardSkeleton height={300} />
      </div>
    );
  }

  if (detail.error) {
    return (
      <div className="space-y-4">
        <ErrorBox message={detail.error} />
        <Link to="/" className="text-sm text-blue-600 underline">
          Back to overview
        </Link>
      </div>
    );
  }

  const data = detail.data;

  if (!data) {
    return null;
  }

  const total = data.total;
  const followerPoints = followers.data?.series[0]?.points ?? [];
  const followerLines = [{ key: "followers", points: followerPoints }];
  const lineSpecs = PLATFORMS.map((p) => ({ key: p, label: p, color: PLATFORM_COLORS[p] }));
  const trendInput = platformLines.data ?? [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <Link to="/" className="text-sm text-blue-600 hover:underline">
            ← All customers
          </Link>
          <h1 className="mt-1 text-xl font-semibold text-slate-900">{data.clientName}</h1>
          <p className="text-sm text-slate-500">
            {formatDay(data.period.from)} – {formatDay(data.period.to)}, compared with{" "}
            {formatDay(data.period.previousFrom)} – {formatDay(data.period.previousTo)}
          </p>
        </div>
        <div className="flex gap-2 text-sm">
          <Link
            to={`/compare?a=${data.clientId}`}
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-slate-700 hover:bg-slate-50"
          >
            Compare with another customer
          </Link>
          <Link
            to={`/posts?client=${data.clientId}`}
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-slate-700 hover:bg-slate-50"
          >
            See all posts
          </Link>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <KpiCard label="Views" value={formatNumber(total.views)} hint={<Change value={total.viewsChangePct} />} />
        <KpiCard
          label="Interactions"
          value={formatNumber(total.interactions)}
          hint={`${formatNumber(total.likes)} likes · ${formatNumber(total.shares)} shares`}
        />
        <KpiCard label="Engagement rate" value={formatPercent(total.engagementRate)} />
        <KpiCard
          label="Followers"
          value={total.followersEnd === null ? "–" : formatNumber(total.followersEnd)}
          hint={
            total.followersGrowth === null ? (
              "No follower data uploaded"
            ) : (
              <span>
                {total.followersGrowth >= 0 ? "+" : ""}
                {formatNumber(total.followersGrowth)} in this period
              </span>
            )
          }
        />
      </div>

      <Card title="What stands out">
        <Insights items={data.insights} />
      </Card>

      <div className="grid gap-4 lg:grid-cols-3">
        {data.platforms.length === 0 && (
          <Card className="lg:col-span-3">
            <Empty>
              This customer has no accounts yet. <Link className="text-blue-600 underline" to="/upload">Upload a file</Link>.
            </Empty>
          </Card>
        )}
        {data.platforms.map((p) => (
          <Card key={p.accountId}>
            <div className="flex items-center justify-between">
              <PlatformBadge platform={p.platform} />
              <span className="rounded bg-slate-100 px-2 py-0.5 text-xs text-slate-600">
                {p.source === "daily" ? "daily numbers" : "from posts"}
              </span>
            </div>
            <div className="mt-1 text-xs text-slate-500">{p.accountName}</div>
            <dl className="mt-4 grid grid-cols-2 gap-y-2 text-sm">
              <dt className="text-slate-500">Views</dt>
              <dd className="text-right font-medium">{formatNumber(p.metrics.views)}</dd>
              <dt className="text-slate-500">Change</dt>
              <dd className="text-right">
                <Change value={p.metrics.viewsChangePct} />
              </dd>
              <dt className="text-slate-500">Engagement</dt>
              <dd className="text-right font-medium">{formatPercent(p.metrics.engagementRate)}</dd>
              <dt className="text-slate-500">Virality</dt>
              <dd className="text-right font-medium">{formatPercent(p.metrics.viralityRate)}</dd>
              {p.metrics.followersEnd !== null && (
                <>
                  <dt className="text-slate-500">Followers</dt>
                  <dd className="text-right font-medium">{formatNumber(p.metrics.followersEnd)}</dd>
                </>
              )}
            </dl>
          </Card>
        ))}
      </div>

      <Card
        title="Platforms over time"
        action={
          <select
            className={selectClass}
            value={metric}
            onChange={(e) => setMetric(e.target.value as SeriesMetric)}
            aria-label="Metric"
          >
            {PLATFORM_TREND_METRICS.map((m) => (
              <option key={m} value={m}>
                {METRICS[m].label}
              </option>
            ))}
          </select>
        }
      >
        <div className={`transition-opacity ${platformLines.loading ? "opacity-50" : "opacity-100"}`}>
          {platformLines.error ? (
            <ErrorBox message={platformLines.error} />
          ) : !platformLines.data ? (
            <TableSkeleton rows={6} />
          ) : !hasValues(trendInput) ? (
            <Empty>No data for this selection.</Empty>
          ) : (
            <TrendChart
              rows={mergeLines(trendInput)}
              lines={lineSpecs}
              metric={metric}
              hidden={hiddenPlatforms}
              onToggle={togglePlatform}
            />
          )}
        </div>
        <p className="mt-2 text-xs text-slate-500">
          Hover a platform name to highlight it. Click it to hide or show that platform.
        </p>
      </Card>

      <Card title="Followers">
        {followers.error ? (
          <ErrorBox message={followers.error} />
        ) : !followers.data ? (
          <TableSkeleton rows={4} />
        ) : !hasValues(followerLines) ? (
          <Empty>No follower numbers uploaded for this customer in this period.</Empty>
        ) : (
          <TrendChart
            rows={mergeLines(followerLines)}
            lines={[{ key: "followers", label: "Followers", color: "#2563eb" }]}
            metric="followers"
            height={240}
          />
        )}
      </Card>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card title="Best posts" action={<Link to={`/posts?client=${data.clientId}`} className="text-sm text-blue-600 hover:underline">See all</Link>}>
          {data.topPosts.length === 0 ? (
            <Empty>No posts published in this period.</Empty>
          ) : (
            <ul className="divide-y divide-slate-100">
              {data.topPosts.map((post) => (
                <li key={post.postId} className="py-3 text-sm">
                  <div className="flex items-center justify-between gap-2">
                    <span className="flex items-center gap-2">
                      <PlatformBadge platform={post.platform} />
                      <span className="rounded bg-slate-100 px-2 py-0.5 text-xs text-slate-600">{post.type}</span>
                    </span>
                    <span className="text-xs text-slate-500">{formatDay(post.publishedAt.slice(0, 10))}</span>
                  </div>
                  <div className="mt-1 text-slate-700">
                    {post.url ? (
                      <a href={post.url} target="_blank" rel="noreferrer" className="hover:text-blue-700 hover:underline">
                        {post.caption ?? "(no caption)"}
                      </a>
                    ) : (
                      (post.caption ?? "(no caption)")
                    )}
                  </div>
                  <div className="mt-1 text-xs text-slate-500">
                    {formatNumber(post.views)} views · {formatNumber(post.interactions)} interactions ·{" "}
                    {formatPercent(post.engagementRate)} engagement
                  </div>
                </li>
              ))}
            </ul>
          )}
        </Card>

        <Card title="What kind of post works">
          {data.postTypes.length === 0 ? (
            <Empty>No posts published in this period.</Empty>
          ) : (
            <table className="w-full text-left text-sm">
              <thead className="text-xs uppercase tracking-wide text-slate-500">
                <tr>
                  <th className="py-2 font-medium">Type</th>
                  <th className="py-2 text-right font-medium">Posts</th>
                  <th className="py-2 text-right font-medium">Avg views</th>
                  <th className="py-2 text-right font-medium">Engagement</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.postTypes.map((t) => (
                  <tr key={t.type}>
                    <td className="py-2 font-medium text-slate-800">{t.type}</td>
                    <td className="py-2 text-right">{t.posts}</td>
                    <td className="py-2 text-right">{formatNumber(t.avgViews)}</td>
                    <td className="py-2 text-right">{formatPercent(t.engagementRate)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      </div>
    </div>
  );
}
