# Social Analytics Web

React + TypeScript + Tailwind dashboard for the Social Analytics API.

## What is in it

| Page | What it shows |
|------|---------------|
| Login | Checks `registration-status`: shows "create the owner account" only before the first account exists, otherwise login |
| Overview | KPI cards, plain-language insights, customers over time (line chart with metric / platform / day-week switches), platforms compared per customer (bars), customer comparison table with ranks |
| Customer (click a name) | Totals, one card per platform, platforms over time, followers, best posts, which post type works best |
| Upload data | Pick or create a customer, pick the platform, upload a CSV, see what was imported and which columns were ignored; list of recent uploads |

The date range (7 / 30 / 90 days or custom) at the top applies to Overview and Customer pages.

## Run it

You need Node.js 20.19 or newer (22 is fine). Check with `node --version`.

1. Start PostgreSQL and the API (`dotnet run` in the API folder, it listens on http://localhost:5000).
2. In this folder:

   ```powershell
   npm install
   npm run dev
   ```

3. Open http://localhost:5173 and log in.

The API allows requests from `http://localhost:5173`, so keep that port. If your API is not on
`http://localhost:5000`, copy `.env.example` to `.env` and change `VITE_API_URL`.

`npm run typecheck` checks the TypeScript without starting anything. `npm run build` makes a production build in `dist/`.

## Folder map

```
src/
  api/        types.ts (mirrors the API's JSON), client.ts (fetch + token), useApi.ts (loading hook)
  auth/       AuthContext.tsx (login state, token in localStorage)
  components/ Layout, DateRangePicker, Charts (Recharts), ui (cards, badges, inputs)
  lib/        format.ts (numbers, dates, colours), chartData.ts, range.tsx (selected dates)
  pages/      LoginPage, OverviewPage, CustomerPage, UploadPage
```

## Notes

- The login token is kept in the browser's localStorage. If it expires, you are sent back to the login screen.
- Charts leave a gap where there is no data (for example followers before the file starts) instead of drawing zero.
- Each customer keeps the same colour on every chart; each platform has its own colour.
- Charts and tables repeat the API's definitions: engagement = (likes + comments + shares + saves) / views, virality = shares / views.
