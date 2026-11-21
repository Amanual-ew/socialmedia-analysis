import { useEffect } from "react";
import type { PostRow } from "../api/types";
import { PLATFORM_COLORS, formatDay, formatNumber, formatPercent } from "../lib/format";
import { PlatformBadge } from "./ui";

function average(values: number[]): number {
  return values.reduce((sum, v) => sum + v, 0) / values.length;
}

/**
 * A panel that slides in from the right with everything about one post, and how it did compared with the
 * other posts of the same customer on the same platform in the list. Close with the X, a click outside, or Escape.
 */
export default function PostDrawer({
  post,
  allPosts,
  onClose,
}: {
  post: PostRow;
  allPosts: PostRow[];
  onClose: () => void;
}) {
  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        onClose();
      }
    }

    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const peers = allPosts.filter(
    (p) => p.clientId === post.clientId && p.platform === post.platform && p.postId !== post.postId,
  );

  const hasPeers = peers.length >= 2;
  const avgViews = hasPeers ? average(peers.map((p) => p.views)) : 0;
  const peerRates = peers.map((p) => p.engagementRate).filter((v): v is number => v !== null);
  const avgRate = peerRates.length >= 2 ? average(peerRates) : null;

  const parts = [
    { label: "Likes", value: post.likes, color: "#e11d48" },
    { label: "Comments", value: post.comments, color: "#2563eb" },
    { label: "Shares", value: post.shares, color: "#10b981" },
    { label: "Saves", value: post.saves, color: "#eab308" },
  ];
  const partsTotal = parts.reduce((sum, p) => sum + p.value, 0);

  return (
    <div className="fixed inset-0 z-40 flex justify-end" role="dialog" aria-modal="true" aria-label="Post details">
      <button
        type="button"
        aria-label="Close"
        onClick={onClose}
        className="absolute inset-0 cursor-default bg-black/40"
      />

      <aside className="fade-in relative flex h-full w-full max-w-md flex-col overflow-y-auto border-l border-slate-200 bg-white p-6 shadow-xl">
        <div className="flex items-start justify-between gap-3">
          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <PlatformBadge platform={post.platform} />
              <span className="rounded bg-slate-100 px-2 py-0.5 text-xs text-slate-600">{post.type}</span>
            </div>
            <div className="text-xs text-slate-500">
              {post.clientName} · published {formatDay(post.publishedAt.slice(0, 10))}
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg border border-slate-300 px-2.5 py-1 text-sm text-slate-600 hover:bg-slate-50"
            aria-label="Close details"
          >
            ✕
          </button>
        </div>

        <p className="mt-4 whitespace-pre-line text-sm text-slate-800">{post.caption ?? "(no caption)"}</p>

        {post.url && (
          <a
            href={post.url}
            target="_blank"
            rel="noreferrer"
            className="mt-3 inline-block text-sm text-blue-600 hover:underline"
          >
            Open the original post ↗
          </a>
        )}

        <dl className="mt-6 grid grid-cols-2 gap-3 text-sm">
          <div className="rounded-lg border border-slate-200 p-3">
            <dt className="text-xs text-slate-500">Views</dt>
            <dd className="mt-1 text-lg font-semibold text-slate-900">{formatNumber(post.views)}</dd>
          </div>
          <div className="rounded-lg border border-slate-200 p-3">
            <dt className="text-xs text-slate-500">Interactions</dt>
            <dd className="mt-1 text-lg font-semibold text-slate-900">{formatNumber(post.interactions)}</dd>
          </div>
          <div className="rounded-lg border border-slate-200 p-3">
            <dt className="text-xs text-slate-500">Engagement rate</dt>
            <dd className="mt-1 text-lg font-semibold text-slate-900">{formatPercent(post.engagementRate)}</dd>
          </div>
          <div className="rounded-lg border border-slate-200 p-3">
            <dt className="text-xs text-slate-500">Virality rate</dt>
            <dd className="mt-1 text-lg font-semibold text-slate-900">{formatPercent(post.viralityRate)}</dd>
          </div>
        </dl>

        <div className="mt-6">
          <div className="mb-2 text-xs font-medium uppercase tracking-wide text-slate-500">
            Where the interactions came from
          </div>
          {partsTotal === 0 ? (
            <p className="text-sm text-slate-500">No interactions recorded.</p>
          ) : (
            <>
              <div className="flex h-3 overflow-hidden rounded-full bg-slate-100">
                {parts.map((p) => (
                  <div
                    key={p.label}
                    title={`${p.label}: ${formatNumber(p.value)}`}
                    style={{ width: `${(p.value * 100) / partsTotal}%`, backgroundColor: p.color }}
                  />
                ))}
              </div>
              <ul className="mt-3 grid grid-cols-2 gap-y-1 text-sm">
                {parts.map((p) => (
                  <li key={p.label} className="flex items-center gap-2 text-slate-700">
                    <span className="h-2.5 w-2.5 rounded-full" style={{ backgroundColor: p.color }} />
                    {p.label}: <span className="font-medium">{formatNumber(p.value)}</span>
                  </li>
                ))}
              </ul>
            </>
          )}
        </div>

        <div className="mt-6 rounded-lg border border-slate-200 p-4 text-sm text-slate-700">
          <div className="mb-2 flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-slate-500">
            <span className="h-2 w-2 rounded-full" style={{ backgroundColor: PLATFORM_COLORS[post.platform] }} />
            Compared with {post.clientName}'s other {post.platform} posts in this list
          </div>

          {!hasPeers ? (
            <p className="text-slate-500">Not enough other posts to compare with.</p>
          ) : (
            <ul className="space-y-1.5">
              <li>
                Views:{" "}
                <span className="font-semibold">
                  {avgViews > 0 ? `${(post.views / avgViews).toFixed(1)}×` : "–"}
                </span>{" "}
                the average ({formatNumber(avgViews)})
              </li>
              {avgRate !== null && post.engagementRate !== null && (
                <li>
                  Engagement:{" "}
                  <span className="font-semibold">
                    {post.engagementRate >= avgRate ? "+" : ""}
                    {(post.engagementRate - avgRate).toFixed(2)} pts
                  </span>{" "}
                  versus the average ({formatPercent(avgRate)})
                </li>
              )}
            </ul>
          )}
        </div>
      </aside>
    </div>
  );
}
