import { useMemo, useState } from "react";

export type SortDir = "asc" | "desc";

type Accessor<T> = (row: T) => number | string | null;

export interface SortState<T> {
  sorted: T[];
  sortKey: string;
  sortDir: SortDir;
  /** Click on a column: same column flips the direction, a new column starts with the most useful direction. */
  toggle: (key: string) => void;
}

/**
 * Sorts rows by one of the named columns. Empty values (null) always go last.
 * Text columns start A to Z, number columns start with the biggest first.
 */
export function useSort<T>(
  rows: T[],
  accessors: Record<string, Accessor<T>>,
  initialKey: string,
  initialDir: SortDir = "desc",
): SortState<T> {
  const [sortKey, setSortKey] = useState(initialKey);
  const [sortDir, setSortDir] = useState<SortDir>(initialDir);

  const sorted = useMemo(() => {
    const get = accessors[sortKey];

    if (!get) {
      return rows;
    }

    const factor = sortDir === "asc" ? 1 : -1;

    return [...rows].sort((a, b) => {
      const x = get(a);
      const y = get(b);

      if (x === null && y === null) return 0;
      if (x === null) return 1;
      if (y === null) return -1;

      if (typeof x === "string" && typeof y === "string") {
        return x.localeCompare(y) * factor;
      }

      return ((x as number) - (y as number)) * factor;
    });
    // The accessors are plain getters that do not change between renders.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [rows, sortKey, sortDir]);

  function toggle(key: string) {
    if (key === sortKey) {
      setSortDir((current) => (current === "asc" ? "desc" : "asc"));
      return;
    }

    const sample = rows.map((row) => accessors[key]?.(row)).find((v) => v !== null && v !== undefined);

    setSortKey(key);
    setSortDir(typeof sample === "string" ? "asc" : "desc");
  }

  return { sorted, sortKey, sortDir, toggle };
}
