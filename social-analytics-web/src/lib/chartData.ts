import type { SeriesPoint } from "../api/types";

export interface Line {
  key: string;
  points: SeriesPoint[];
}

export type ChartRow = { date: string } & Record<string, string | number | null>;

/** Turns several lines (each a list of dated points) into one row per date, as the line chart expects. */
export function mergeLines(lines: Line[]): ChartRow[] {
  const rows = new Map<string, ChartRow>();

  for (const line of lines) {
    for (const point of line.points) {
      const row = rows.get(point.date) ?? ({ date: point.date } as ChartRow);
      row[line.key] = point.value;
      rows.set(point.date, row);
    }
  }

  return [...rows.values()].sort((a, b) => a.date.localeCompare(b.date));
}

export function hasValues(lines: Line[]): boolean {
  return lines.some((line) => line.points.some((point) => point.value !== null && point.value !== 0));
}
