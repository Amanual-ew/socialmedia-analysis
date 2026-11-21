import { createContext, useContext, useMemo, useState } from "react";
import type { ReactNode } from "react";

export interface DateRange {
  from: string;
  to: string;
}

export type Preset = 7 | 30 | 90 | "custom";

interface RangeValue {
  preset: Preset;
  range: DateRange;
  choosePreset: (preset: 7 | 30 | 90) => void;
  chooseCustom: (from: string, to: string) => void;
}

const RangeContext = createContext<RangeValue | null>(null);

/** Today in UTC, the same "today" the API uses when no dates are sent. */
function todayUtc(): string {
  return new Date().toISOString().slice(0, 10);
}

function addDays(date: string, days: number): string {
  const d = new Date(`${date}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
}

function presetRange(days: number): DateRange {
  const to = todayUtc();
  return { from: addDays(to, -(days - 1)), to };
}

export function RangeProvider({ children }: { children: ReactNode }) {
  const [preset, setPreset] = useState<Preset>(30);
  const [range, setRange] = useState<DateRange>(() => presetRange(30));

  const value = useMemo<RangeValue>(
    () => ({
      preset,
      range,
      choosePreset: (days) => {
        setPreset(days);
        setRange(presetRange(days));
      },
      chooseCustom: (from, to) => {
        setPreset("custom");
        setRange({ from, to });
      },
    }),
    [preset, range],
  );

  return <RangeContext.Provider value={value}>{children}</RangeContext.Provider>;
}

export function useRange(): RangeValue {
  const value = useContext(RangeContext);

  if (!value) {
    throw new Error("useRange must be used inside RangeProvider");
  }

  return value;
}
