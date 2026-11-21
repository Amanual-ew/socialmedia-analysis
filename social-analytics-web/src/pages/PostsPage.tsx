import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api } from "../api/client";
import { PLATFORMS, POST_TYPES } from "../api/types";
import type { Platform, PostRow, PostType } from "../api/types";
import { useApi } from "../api/useApi";
import PostDrawer from "../components/PostDrawer";
import {
  Card,
  Empty,
  ErrorBox,
  KpiCard,
  KpiSkeleton,
  PlatformBadge,
  SortHeader,
  TableSkeleton,
  inputClass,
  selectClass,
} from "../components/ui";
import { formatDay, formatNumber, formatPercent } from "../lib/format";
import { useRange } from "../lib/range";
import { useSort } from "../lib/useSort";

interface Column {
  key: string;
  label: string;
  align: "left" | "right";
  get: (p: PostRow) => number | string | null;
}

const COLUMNS: Column[] = [
  { key: "date", label: "Published", align: "left", get: (p) => p.publishedAt },
  { key: "client", label: "Customer", align: "left", get: (p) => p.clientName },
  { key: "platform", label: "Platform", align: "left", get: (p) => p.platform },
  { key: "type", label: "Type", align: "left", get: (p) => p.type },
  { key: "views", label: "Views", align: "right", get: (p) => p.views },
  { key: "interactions", label: "Interactions", align: "right", get: (p) => p.interactions },
  { key: "engagement", label: "Engagement", align: "right", get: (p) => p.engagementRate },
  { key: "virality", label: "Virality", align: "right", get: (p) => p.viralityRate },
];

const ACCESSORS = Object.fromEntries(COLUMNS.map((c) => [c.key, c.get]));

function shorten(text: string | null, length: number): string {
  if (!text) return "(no caption)";
  const single = text.replace(/\s+/g, " ").trim();
  return single.length > length ? `${single.slice(0, length)}...` : single;
}

export default function PostsPage() {
  const { range } = useRange();
  const [params] = useSearchParams();

  const [clientId, setClientId] = useState<string>(params.get("client") ?? "");
  const [platform, setPlatform] = useState<Platform | "">("");
  const [type, setType] = useState<PostType | "">("");
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PostRow | null>(null);

  const clients = useApi(() => api.clients(), []);

  const posts = useApi(
    () =>
      api.posts({
        from: range.from,
        to: range.to,
        clientId: clientId ? Number(clientId) : undefined,
        platform: platform || undefined,
        type: type || undefined,
        take: 500,
      }),
    [range.from, range.to, clientId, platform, type],
  );

  const all = posts.data?.posts ?? [];
  const needle = search.trim().toLowerCase();
  const filtered = needle ? all.filter((p) => (p.caption ?? "").toLowerCase().includes(needle)) : all;

  const { sorted, sortKey, sortDir, toggle } = useSort(filtered, ACCESSORS, "views", "desc");

  const totalViews = filtered.reduce((sum, p) => sum + p.views, 0);
  const totalInteractions = filtered.reduce((sum, p) => sum + p.interactions, 0);
  const best = filtered.reduce<PostRow | null>((top, p) => (top === null || p.views > top.views ? p : top), null);

  const anyFilter = clientId !== "" || platform !== "" || type !== "" || search !== "";

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-xl font-semibold text-slate-900">Posts</h1>
        <p className="text-sm text-slate-500">
          Every post published in the selected dates. Click a heading to sort, click a post for details. Only
          accounts uploaded as post files (Facebook and Instagram exports) have posts; TikTok daily files do not.
        </p>
      </div>

      <Card>
        <div className="flex flex-wrap items-center gap-2">
          <select
            className={selectClass}
            value={clientId}
            onChange={(e) => setClientId(e.target.value)}
            aria-label="Customer"
          >
            <option value="">All customers</option>
            {(clients.data ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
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
            value={type}
            onChange={(e) => setType(e.target.value as PostType | "")}
            aria-label="Post type"
          >
            <option value="">All types</option>
            {POST_TYPES.map((t) => (
              <option key={t} value={t}>
                {t}
              </option>
            ))}
          </select>

          <input
            className={`${inputClass} max-w-xs`}
            placeholder="Search captions..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            aria-label="Search captions"
          />

          {anyFilter && (
            <button
              type="button"
              onClick={() => {
                setClientId("");
                setPlatform("");
                setType("");
                setSearch("");
              }}
              className="text-sm text-blue-600 hover:underline"
            >
              Clear filters
            </button>
          )}
        </div>
      </Card>

      {posts.error ? (
        <ErrorBox message={posts.error} />
      ) : !posts.data ? (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <KpiSkeleton />
            <KpiSkeleton />
            <KpiSkeleton />
            <KpiSkeleton />
          </div>
          <Card>
            <TableSkeleton rows={8} />
          </Card>
        </div>
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <KpiCard
              label="Posts"
              value={String(filtered.length)}
              hint={
                posts.data.total > all.length
                  ? `Showing the newest ${all.length} of ${posts.data.total}`
                  : search
                    ? `${all.length} before the caption search`
                    : undefined
              }
            />
            <KpiCard
              label="Average views"
              value={filtered.length > 0 ? formatNumber(totalViews / filtered.length) : "–"}
            />
            <KpiCard
              label="Engagement rate"
              value={totalViews > 0 ? formatPercent((totalInteractions * 100) / totalViews) : "–"}
              hint={`${formatNumber(totalInteractions)} interactions`}
            />
            <KpiCard
              label="Best post"
              value={best ? formatNumber(best.views) : "–"}
              hint={best ? `views · ${best.clientName}, ${best.platform}` : undefined}
            />
          </div>

          <Card>
            <div className={`transition-opacity ${posts.loading ? "opacity-50" : "opacity-100"}`}>
              {sorted.length === 0 ? (
                <Empty>
                  {anyFilter ? (
                    "No post matches these filters."
                  ) : (
                    <>
                      No posts in this period. <Link className="text-blue-600 underline" to="/upload">Upload a posts file</Link> or
                      choose other dates.
                    </>
                  )}
                </Empty>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[860px] text-left text-sm">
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
                        <th className="py-2 text-left font-medium uppercase tracking-wide">Caption</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {sorted.map((p) => (
                        <tr
                          key={p.postId}
                          tabIndex={0}
                          onClick={() => setSelected(p)}
                          onKeyDown={(e) => {
                            if (e.key === "Enter") setSelected(p);
                          }}
                          className="cursor-pointer hover:bg-slate-50"
                        >
                          <td className="whitespace-nowrap py-2.5 pr-4 text-slate-500">
                            {formatDay(p.publishedAt.slice(0, 10))}
                          </td>
                          <td className="py-2.5 pr-4 font-medium text-slate-800">{p.clientName}</td>
                          <td className="py-2.5 pr-4">
                            <PlatformBadge platform={p.platform} />
                          </td>
                          <td className="py-2.5 pr-4">
                            <span className="rounded bg-slate-100 px-2 py-0.5 text-xs text-slate-600">{p.type}</span>
                          </td>
                          <td className="py-2.5 pr-4 text-right">{formatNumber(p.views)}</td>
                          <td className="py-2.5 pr-4 text-right">{formatNumber(p.interactions)}</td>
                          <td className="py-2.5 pr-4 text-right">{formatPercent(p.engagementRate)}</td>
                          <td className="py-2.5 pr-4 text-right">{formatPercent(p.viralityRate)}</td>
                          <td className="max-w-xs truncate py-2.5 text-slate-600">{shorten(p.caption, 80)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </Card>
        </>
      )}

      {selected && <PostDrawer post={selected} allPosts={all} onClose={() => setSelected(null)} />}
    </div>
  );
}
