import { useEffect, useState } from "react";
import { useRange } from "../lib/range";

const PRESETS: Array<{ days: 7 | 30 | 90; label: string }> = [
  { days: 7, label: "7 days" },
  { days: 30, label: "30 days" },
  { days: 90, label: "90 days" },
];

export default function DateRangePicker() {
  const { preset, range, choosePreset, chooseCustom } = useRange();
  const [from, setFrom] = useState(range.from);
  const [to, setTo] = useState(range.to);

  useEffect(() => {
    setFrom(range.from);
    setTo(range.to);
  }, [range.from, range.to]);

  const valid = from !== "" && to !== "" && from <= to;
  const changed = from !== range.from || to !== range.to;

  return (
    <div className="flex flex-wrap items-center gap-2">
      <div className="inline-flex overflow-hidden rounded-lg border border-slate-300 bg-white">
        {PRESETS.map((p) => (
          <button
            key={p.days}
            type="button"
            onClick={() => choosePreset(p.days)}
            className={`px-3 py-1.5 text-sm ${
              preset === p.days ? "bg-blue-600 text-white" : "text-slate-700 hover:bg-slate-50"
            }`}
          >
            {p.label}
          </button>
        ))}
      </div>

      <input
        type="date"
        value={from}
        onChange={(e) => setFrom(e.target.value)}
        className="rounded-lg border border-slate-300 bg-white px-2 py-1.5 text-sm"
        aria-label="From date"
      />
      <span className="text-slate-400">to</span>
      <input
        type="date"
        value={to}
        onChange={(e) => setTo(e.target.value)}
        className="rounded-lg border border-slate-300 bg-white px-2 py-1.5 text-sm"
        aria-label="To date"
      />
      <button
        type="button"
        disabled={!valid || !changed}
        onClick={() => chooseCustom(from, to)}
        className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
      >
        Apply
      </button>
    </div>
  );
}
