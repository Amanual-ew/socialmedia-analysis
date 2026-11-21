import { useState } from "react";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import type { SeriesMetric } from "../api/types";
import { formatAxis, formatDay, formatMetric } from "../lib/format";
import type { ChartRow } from "../lib/chartData";
import { useTheme } from "../theme/ThemeContext";

/** Colours that fit the current theme (the charts are drawn by a library that does not read the CSS). */
function useChartColors() {
  const { theme } = useTheme();
  const dark = theme === "dark";

  return {
    grid: dark ? "#2b3649" : "#e2e8f0",
    axis: dark ? "#94a3b8" : "#64748b",
    tooltip: {
      backgroundColor: dark ? "#111827" : "#ffffff",
      border: `1px solid ${dark ? "#2b3649" : "#e2e8f0"}`,
      borderRadius: 8,
      color: dark ? "#e8edf3" : "#0f172a",
    },
    label: { color: dark ? "#e8edf3" : "#0f172a", fontWeight: 600 },
  };
}

export interface LineSpec {
  key: string;
  label: string;
  color: string;
}

/**
 * Several lines over time.
 * - Hover a line or its legend name to highlight it and fade the others.
 * - Click a legend name to hide or show that line (onToggle), click the line itself to open it (onLineClick).
 * - Missing values leave a gap instead of drawing a false zero.
 */
export function TrendChart({
  rows,
  lines,
  metric,
  height = 300,
  hidden = [],
  onToggle,
  onLineClick,
}: {
  rows: ChartRow[];
  lines: LineSpec[];
  metric: SeriesMetric;
  height?: number;
  hidden?: string[];
  onToggle?: (key: string) => void;
  onLineClick?: (key: string) => void;
}) {
  const colors = useChartColors();
  const [active, setActive] = useState<string | null>(null);

  return (
    <div className={onLineClick ? "[&_.recharts-line-curve]:cursor-pointer" : undefined}>
      <ResponsiveContainer width="100%" height={height}>
        <LineChart data={rows} margin={{ top: 8, right: 16, bottom: 0, left: 0 }}>
          <CartesianGrid strokeDasharray="3 3" stroke={colors.grid} />
          <XAxis
            dataKey="date"
            tickFormatter={(d) => formatDay(String(d))}
            tick={{ fontSize: 12, fill: colors.axis }}
            stroke={colors.grid}
            minTickGap={24}
          />
          <YAxis
            tickFormatter={(v) => formatAxis(metric, Number(v))}
            tick={{ fontSize: 12, fill: colors.axis }}
            stroke={colors.grid}
            width={56}
          />
          <Tooltip
            contentStyle={colors.tooltip}
            labelStyle={colors.label}
            labelFormatter={(label) => formatDay(String(label))}
            formatter={(value) => formatMetric(metric, Number(value))}
          />
          <Legend
            wrapperStyle={{ cursor: onToggle ? "pointer" : "default" }}
            onClick={(entry: { dataKey?: unknown }) => onToggle?.(String(entry.dataKey))}
            onMouseEnter={(entry: { dataKey?: unknown }) => setActive(String(entry.dataKey))}
            onMouseLeave={() => setActive(null)}
          />
          {lines.map((line) => {
            const dimmed = active !== null && active !== line.key;

            return (
              <Line
                key={line.key}
                type="monotone"
                dataKey={line.key}
                name={line.label}
                stroke={line.color}
                strokeWidth={active === line.key ? 3.5 : 2}
                strokeOpacity={dimmed ? 0.15 : 1}
                dot={false}
                activeDot={{ r: 5 }}
                connectNulls={false}
                hide={hidden.includes(line.key)}
                animationDuration={600}
                onMouseEnter={() => setActive(line.key)}
                onMouseLeave={() => setActive(null)}
                onClick={() => onLineClick?.(line.key)}
              />
            );
          })}
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}

export interface BarSpec {
  key: string;
  label: string;
  color: string;
}

export type BarRow = Record<string, string | number | null>;

/**
 * Grouped bars: one group per row (for example a customer), one bar per series (for example a platform).
 * Click a bar to open its row (onGroupClick).
 */
export function GroupedBars({
  rows,
  bars,
  metric,
  height = 280,
  onGroupClick,
}: {
  rows: BarRow[];
  bars: BarSpec[];
  metric: SeriesMetric;
  height?: number;
  onGroupClick?: (row: BarRow) => void;
}) {
  const colors = useChartColors();

  function handleClick(data: unknown) {
    const row = (data as { payload?: BarRow }).payload;

    if (row) {
      onGroupClick?.(row);
    }
  }

  return (
    <div className={onGroupClick ? "[&_.recharts-bar-rectangle]:cursor-pointer" : undefined}>
      <ResponsiveContainer width="100%" height={height}>
        <BarChart data={rows} margin={{ top: 8, right: 16, bottom: 0, left: 0 }}>
          <CartesianGrid strokeDasharray="3 3" stroke={colors.grid} vertical={false} />
          <XAxis dataKey="name" tick={{ fontSize: 12, fill: colors.axis }} stroke={colors.grid} />
          <YAxis
            tickFormatter={(v) => formatAxis(metric, Number(v))}
            tick={{ fontSize: 12, fill: colors.axis }}
            stroke={colors.grid}
            width={56}
          />
          <Tooltip
            contentStyle={colors.tooltip}
            labelStyle={colors.label}
            cursor={{ fill: colors.grid, opacity: 0.4 }}
            formatter={(value) => formatMetric(metric, Number(value))}
          />
          <Legend />
          {bars.map((bar) => (
            <Bar
              key={bar.key}
              dataKey={bar.key}
              name={bar.label}
              fill={bar.color}
              radius={[4, 4, 0, 0]}
              animationDuration={600}
              onClick={handleClick}
            />
          ))}
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
