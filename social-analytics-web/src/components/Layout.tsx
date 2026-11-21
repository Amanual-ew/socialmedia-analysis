import { NavLink, Outlet, useLocation } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";
import { RangeProvider } from "../lib/range";
import { useTheme } from "../theme/ThemeContext";
import DateRangePicker from "./DateRangePicker";

const linkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-lg px-3 py-1.5 text-sm font-medium ${
    isActive ? "bg-blue-50 text-blue-700" : "text-slate-600 hover:bg-slate-100"
  }`;

export default function Layout() {
  const { user, logout } = useAuth();
  const { theme, toggle } = useTheme();
  const location = useLocation();
  const showRange = !location.pathname.startsWith("/upload");

  return (
    <RangeProvider>
      <div className="min-h-screen">
        <header className="border-b border-slate-200 bg-white">
          <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-4 py-3">
            <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
              <span className="text-base font-semibold text-slate-900">Social Analytics</span>
              <nav className="flex flex-wrap gap-1">
                <NavLink to="/" end className={linkClass}>
                  Overview
                </NavLink>
                <NavLink to="/compare" className={linkClass}>
                  Compare
                </NavLink>
                <NavLink to="/posts" className={linkClass}>
                  Posts
                </NavLink>
                <NavLink to="/upload" className={linkClass}>
                  Upload data
                </NavLink>
              </nav>
            </div>
            <div className="flex items-center gap-3 text-sm text-slate-600">
              <span className="hidden sm:inline">{user?.email}</span>
              <button
                type="button"
                onClick={toggle}
                aria-label={theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}
                title={theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}
                className="rounded-lg border border-slate-300 px-3 py-1.5 hover:bg-slate-50"
              >
                {theme === "dark" ? "☀️ Light" : "🌙 Dark"}
              </button>
              <button
                type="button"
                onClick={logout}
                className="rounded-lg border border-slate-300 px-3 py-1.5 hover:bg-slate-50"
              >
                Log out
              </button>
            </div>
          </div>
        </header>

        <main className="mx-auto max-w-7xl space-y-6 px-4 py-6">
          {showRange && <DateRangePicker />}
          <div key={location.pathname} className="fade-in">
            <Outlet />
          </div>
        </main>
      </div>
    </RangeProvider>
  );
}
