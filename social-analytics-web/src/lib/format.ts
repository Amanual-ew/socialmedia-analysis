import type { Platform, SeriesMetric } from "../api/types";

export function formatNumber(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return "–";
  }

  return Math.round(value).toLocaleString("en-US");
}

export function formatPercent(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return "–";
  }

  return `${value.toFixed(2)}%`;
}

/** A change such as +12.3% or -4.0%. */
export function formatChange(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return "–";
  }

  return `${value > 0 ? "+" : ""}${value.toFixed(1)}%`;
}

/** "2026-11-03" -> "Nov 3". Dates are treated as plain calendar days, never shifted by time zone. */
export function formatDay(date: string): string {
  const parsed = new Date(`${date}T00:00:00Z`);

  if (Number.isNaN(parsed.getTime())) {
    return date;
  }

  return parsed.toLocaleDateString("en-US", { month: "short", day: "numeric", timeZone: "UTC" });
}

export function formatDateTime(iso: string): string {
  const parsed = new Date(iso);

  if (Number.isNaN(parsed.getTime())) {
    return iso;
  }

  return parsed.toLocaleString("en-US", { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
}

export interface MetricInfo {
  label: string;
  kind: "count" | "percent";
}

export const METRICS: Record<SeriesMetric, MetricInfo> = {
  views: { label: "Views", kind: "count" },
  likes: { label: "Likes", kind: "count" },
  comments: { label: "Comments", kind: "count" },
  shares: { label: "Shares", kind: "count" },
  saves: { label: "Saves", kind: "count" },
  interactions: { label: "Interactions", kind: "count" },
  engagementRate: { label: "Engagement rate", kind: "percent" },
  viralityRate: { label: "Virality rate", kind: "percent" },
  followers: { label: "Followers", kind: "count" },
};

export function formatMetric(metric: SeriesMetric, value: number | null | undefined): string {
  return METRICS[metric].kind === "percent" ? formatPercent(value) : formatNumber(value);
}

/** Short axis labels: 12,500 -> 12.5K. */
export function formatAxis(metric: SeriesMetric, value: number): string {
  if (METRICS[metric].kind === "percent") {
    return `${value}%`;
  }

  if (Math.abs(value) >= 1_000_000) {
    return `${(value / 1_000_000).toFixed(1)}M`;
  }

  if (Math.abs(value) >= 1_000) {
    return `${(value / 1_000).toFixed(1)}K`;
  }

  return String(value);
}

export const PLATFORM_COLORS: Record<Platform, string> = {
  Instagram: "#e1306c",
  TikTok: "#14b8a6",
  Facebook: "#1877f2",
};

const CUSTOMER_COLORS = ["#2563eb", "#f97316", "#10b981", "#a855f7", "#e11d48", "#eab308", "#06b6d4", "#64748b"];

/** The same customer keeps the same colour on every chart. */
export function customerColor(clientId: number, allIds: number[]): string {
  const sorted = [...allIds].sort((a, b) => a - b);
  const index = Math.max(0, sorted.indexOf(clientId));
  return CUSTOMER_COLORS[index % CUSTOMER_COLORS.length];
}
