import { useEffect, useState } from "react";
import { NavLink, Outlet, useLocation } from "react-router-dom";
import { api } from "../api/client";
import { useApi } from "../api/useApi";
import { useAuth } from "../auth/AuthContext";
import { customerColor } from "../lib/format";
import { RangeProvider } from "../lib/range";
import { useTheme } from "../theme/ThemeContext";
import DateRangePicker from "./DateRangePicker";

const mainLinks = [
  { to: "/", label: "Overview", icon: "▦", end: true },
  { to: "/compare", label: "Compare", icon: "⇄", end: false },
  { to: "/posts", label: "Posts", icon: "☰", end: false },
  { to: "/upload", label: "Upload data", icon: "⬆", end: false },
];

const itemClass = ({ isActive }: { isActive: boolean }) =>
  `flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium ${
    isActive ? "bg-blue-50 text-blue-700" : "text-slate-600 hover:bg-slate-100"
  }`;

export default function Layout() {
  const { user, logout } = useAuth();
  const { theme, toggle } = useTheme();
  const location = useLocation();

  const [open, setOpen] = useState(false);

  // The customer list in the sidebar is reloaded when you move between pages, so a new customer appears at once.
  const clients = useApi(() => api.clients(), [location.pathname]);
  const list = clients.data ?? [];
  const allIds = list.map((c) => c.id);

  const showRange = !location.pathname.startsWith("/upload");

  // On a phone the sidebar slides over the page; it closes after you pick something.
  useEffect(() => {
    setOpen(false);
  }, [location.pathname]);

  return (
    <RangeProvider>
      <div className="min-h-screen">
        {open && (
          <button
            type="button"
            aria-label="Close menu"
            onClick={() => setOpen(false)}
            className="fixed inset-0 z-20 cursor-default bg-black/40 lg:hidden"
          />
        )}

        <aside
          className={`fixed inset-y-0 left-0 z-30 flex w-64 transform flex-col border-r border-slate-200 bg-white transition-transform duration-200 lg:translate-x-0 ${
            open ? "translate-x-0" : "-translate-x-full"
          }`}
        >
          <div className="flex items-center gap-2 px-5 py-5">
            <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-blue-600 text-sm font-bold text-white">
              SA
            </span>
            <span className="text-base font-semibold text-slate-900">Social Analytics</span>
          </div>

          <nav className="flex-1 space-y-6 overflow-y-auto px-3 pb-4">
            <div className="space-y-1">
              <div className="px-3 pb-1 text-xs font-medium uppercase tracking-wide text-slate-400">Menu</div>
              {mainLinks.map((link) => (
                <NavLink key={link.to} to={link.to} end={link.end} className={itemClass}>
                  <span className="w-5 text-center">{link.icon}</span>
                  {link.label}
                </NavLink>
              ))}
            </div>

            <div className="space-y-1">
              <div className="px-3 pb-1 text-xs font-medium uppercase tracking-wide text-slate-400">Customers</div>
              {list.length === 0 && !clients.loading && (
                <div className="px-3 text-sm text-slate-400">No customers yet</div>
              )}
              {list.map((c) => (
                <NavLink key={c.id} to={`/customers/${c.id}`} className={itemClass}>
                  <span
                    className="ml-1.5 h-2.5 w-2.5 shrink-0 rounded-full"
                    style={{ backgroundColor: customerColor(c.id, allIds) }}
                  />
                  <span className="truncate">{c.name}</span>
                </NavLink>
              ))}
            </div>
          </nav>

          <div className="border-t border-slate-200 p-4">
            <div className="truncate text-sm font-medium text-slate-800">{user?.fullName}</div>
            <div className="truncate text-xs text-slate-500">{user?.email}</div>
            <button
              type="button"
              onClick={logout}
              className="mt-3 w-full rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
            >
              Log out
            </button>
          </div>
        </aside>

        <div className="lg:pl-64">
          <header className="sticky top-0 z-10 border-b border-slate-200 bg-white">
            <div className="flex flex-wrap items-center gap-3 px-4 py-3 sm:px-6">
              <button
                type="button"
                onClick={() => setOpen(true)}
                aria-label="Open menu"
                className="rounded-lg border border-slate-300 px-3 py-1.5 text-slate-700 hover:bg-slate-50 lg:hidden"
              >
                ☰
              </button>

              <div className="flex-1">{showRange && <DateRangePicker />}</div>

              <button
                type="button"
                onClick={toggle}
                aria-label={theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}
                title={theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}
                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
              >
                {theme === "dark" ? "☀️ Light" : "🌙 Dark"}
              </button>
            </div>
          </header>

          <main className="space-y-6 px-4 py-6 sm:px-6">
            <div key={location.pathname} className="fade-in">
              <Outlet />
            </div>
          </main>
        </div>
      </div>
    </RangeProvider>
  );
}
