import type { ReactNode } from "react";
import type { Platform } from "../api/types";
import { PLATFORM_COLORS, formatChange } from "../lib/format";
import type { SortDir } from "../lib/useSort";

export function Card({
  title,
  action,
  children,
  className = "",
}: {
  title?: string;
  action?: ReactNode;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section className={`rounded-xl border border-slate-200 bg-white p-5 shadow-sm ${className}`}>
      {(title || action) && (
        <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
          {title && <h2 className="text-sm font-semibold text-slate-700">{title}</h2>}
          {action}
        </div>
      )}
      {children}
    </section>
  );
}

export function KpiCard({ label, value, hint }: { label: string; value: string; hint?: ReactNode }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</div>
      <div className="mt-2 text-2xl font-semibold text-slate-900">{value}</div>
      {hint && <div className="mt-1 text-xs text-slate-500">{hint}</div>}
    </div>
  );
}

/** A green or red change figure. Green is good (up), red is bad (down). */
export function Change({ value }: { value: number | null | undefined }) {
  if (value === null || value === undefined) {
    return <span className="text-slate-400">–</span>;
  }

  const color = value > 0 ? "text-emerald-600" : value < 0 ? "text-rose-600" : "text-slate-500";
  const arrow = value > 0 ? "▲" : value < 0 ? "▼" : "";

  return (
    <span className={`font-medium ${color}`}>
      {arrow} {formatChange(value)}
    </span>
  );
}

export function PlatformBadge({ platform }: { platform: Platform }) {
  return (
    <span className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-700">
      <span className="h-2.5 w-2.5 rounded-full" style={{ backgroundColor: PLATFORM_COLORS[platform] }} />
      {platform}
    </span>
  );
}

export function Loading({ text = "Loading..." }: { text?: string }) {
  return <div className="py-10 text-center text-sm text-slate-500">{text}</div>;
}

export function ErrorBox({ message }: { message: string }) {
  return (
    <div className="rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{message}</div>
  );
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="py-10 text-center text-sm text-slate-500">{children}</div>;
}

// ---------------------------------------------------------------------------------------------
// Loading placeholders: grey blocks that pulse in the shape of what is about to appear.
// ---------------------------------------------------------------------------------------------

export function Skeleton({ className = "" }: { className?: string }) {
  return <div className={`animate-pulse rounded-md bg-slate-200 ${className}`} />;
}

export function KpiSkeleton() {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
      <Skeleton className="h-3 w-24" />
      <Skeleton className="mt-3 h-7 w-32" />
      <Skeleton className="mt-2 h-3 w-20" />
    </div>
  );
}

export function ChartSkeleton({ height = 300 }: { height?: number }) {
  return (
    <div style={{ height }}>
      <Skeleton className="h-full w-full" />
    </div>
  );
}

export function TableSkeleton({ rows = 5 }: { rows?: number }) {
  return (
    <div className="space-y-3">
      {Array.from({ length: rows }).map((_, index) => (
        <Skeleton key={index} className="h-6 w-full" />
      ))}
    </div>
  );
}

/** A whole card with a title and a chart-shaped placeholder. */
export function CardSkeleton({ height = 300 }: { height?: number }) {
  return (
    <Card>
      <Skeleton className="mb-4 h-4 w-40" />
      <div style={{ height }}>
        <Skeleton className="h-full w-full" />
      </div>
    </Card>
  );
}

// ---------------------------------------------------------------------------------------------
// Form and table helpers
// ---------------------------------------------------------------------------------------------

export const selectClass =
  "rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-700 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500";

export const inputClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500";

export const primaryButtonClass =
  "rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50";

/** A table heading you can click to sort. Shows an arrow on the column that is sorted. */
export function SortHeader({
  label,
  active,
  dir,
  onClick,
  align = "right",
}: {
  label: string;
  active: boolean;
  dir: SortDir;
  onClick: () => void;
  align?: "left" | "right";
}) {
  return (
    <th
      className={`py-2 pr-4 font-medium ${align === "right" ? "text-right" : "text-left"}`}
      aria-sort={active ? (dir === "asc" ? "ascending" : "descending") : "none"}
    >
      <button
        type="button"
        onClick={onClick}
        className={`inline-flex items-center gap-1 uppercase tracking-wide hover:text-slate-900 ${
          active ? "text-slate-900" : ""
        }`}
      >
        {label}
        <span className="w-3 text-[10px]">{active ? (dir === "asc" ? "▲" : "▼") : ""}</span>
      </button>
    </th>
  );
}

/** A pill you click to switch something on or off, for example showing a customer on a chart. */
export function ToggleChip({
  label,
  color,
  active,
  onClick,
}: {
  label: string;
  color: string;
  active: boolean;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={`inline-flex items-center gap-2 rounded-full border px-3 py-1 text-sm transition ${
        active
          ? "border-slate-300 bg-white text-slate-800 hover:bg-slate-50"
          : "border-dashed border-slate-300 bg-transparent text-slate-400 line-through hover:text-slate-600"
      }`}
    >
      <span className="h-2.5 w-2.5 rounded-full" style={{ backgroundColor: active ? color : "#94a3b8" }} />
      {label}
    </button>
  );
}

export function Insights({ items }: { items: string[] }) {
  if (items.length === 0) {
    return <p className="text-sm text-slate-500">Not enough data in this period for insights yet.</p>;
  }

  return (
    <ul className="space-y-2 text-sm text-slate-700">
      {items.map((text) => (
        <li key={text} className="flex gap-2">
          <span className="mt-1.5 h-1.5 w-1.5 shrink-0 rounded-full bg-blue-500" />
          <span>{text}</span>
        </li>
      ))}
    </ul>
  );
}
