# Social Analytics API

ASP.NET Core (.NET 10) + EF Core + PostgreSQL backend for the social media analytics dashboard.

The system is used by one person, the admin/analyst. Customers (user1, user2, ...) are stored as clients and
do not log in. The admin uploads one CSV per customer and platform, then analyses growth, platforms and customers.

## Data model

```
User (the admin)
 └── Client (a customer, for example "user1")
      └── SocialAccount (Instagram / TikTok / Facebook)
           ├── Post
           │    └── PostMetric   (one snapshot of a post's totals per upload day)
           └── AccountMetric     (one row per account per day: views, likes, comments, shares, followers ...)

Upload (CSV import log, belongs to the User)
```

## Setup

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Have PostgreSQL running on `localhost:5432` with user `postgres` (the password must match
   the connection string in `appsettings.json`). With Docker you can use `docker compose up -d`.
3. Install the EF Core tool (once), matching the project version:

   ```bash
   dotnet tool install --global dotnet-ef --version "10.*"
   ```

4. Create or update the database tables. After pulling a change to the data model, add a migration first:

   ```bash
   dotnet ef migrations add <ShortName>     # for example AddDailyAccountMetrics
   dotnet ef database update
   ```

5. Run the API (uses `Properties/launchSettings.json`: Development mode on http://localhost:5000):

   ```bash
   dotnet run
   ```

6. Open `http://localhost:5000/api/health`. You should see `{"status":"healthy","database":"connected"}`.

Stop the API with Ctrl+C before you rebuild or run it again, otherwise the old copy keeps the port and the files locked.

## Authentication

Passwords are hashed with ASP.NET Core's `PasswordHasher`. Logging in returns a JWT that the React app
sends in the `Authorization: Bearer <token>` header.

| Method | URL | Needs token | What it does |
|--------|-----|-------------|--------------|
| GET | `/api/auth/registration-status` | no | `{ "registrationOpen": true }` until the first account exists |
| POST | `/api/auth/register` | no | Create the owner account (role `Admin`). **Only works while no account exists**, then returns 403 |
| POST | `/api/auth/login` | no | Log in, returns a token |
| GET | `/api/auth/me` | yes | Returns the logged-in user |

## Clients and accounts

All endpoints need a token.

| Method | URL | What it does |
|--------|-----|--------------|
| GET | `/api/clients` | List your clients with their account counts |
| GET | `/api/clients/{id}` | One client with all its accounts |
| POST | `/api/clients` | Create a client: `{ "name": "user1", "industry": "Food" }` |
| PUT | `/api/clients/{id}` | Rename a client or change its industry |
| DELETE | `/api/clients/{id}` | Delete a client **and all its accounts, posts and metrics** |
| GET | `/api/accounts` | List all your accounts. Optional `?clientId=3` |
| GET | `/api/accounts/{id}` | One account |
| POST | `/api/accounts` | Add an account: `{ "clientId": 3, "platform": "Instagram", "accountName": "@user1" }` |
| PUT | `/api/accounts/{id}` | Change the account name |
| DELETE | `/api/accounts/{id}` | Delete an account **and its posts and metrics** |

## CSV upload

| Method | URL | What it does |
|--------|-----|--------------|
| POST | `/api/uploads` | Upload one CSV (`multipart/form-data`: `clientId`, `platform`, `file`, optional `accountName`) |
| GET | `/api/uploads` | The 50 most recent uploads with their status |

The account is found or created automatically: with no `accountName`, the customer's only account on that
platform is used, or a new one named like the customer is created. If the customer has several accounts on the
platform, send `accountName` to choose.

### Two kinds of file

The importer recognises the kind from the column names, so Facebook, Instagram and TikTok exports all use
the same code and it keeps working if a platform renames or reorders columns.

- **Daily file** (for example the TikTok Overview export): one row per day for the whole account. Needs a `Date`
  column and at least one metric column. Stored as one row per account per day.
- **Posts file** (for example the Meta Business Suite content export): one row per post. Needs a publish time (or
  `Date`) and at least one metric column. Posts are matched by Post ID (or link), so uploading again updates
  them. Each upload stores one snapshot of the post's totals for that day.

Column names are compared after removing spaces, punctuation and capitals ("Video Views" = "video_views").

| Field | Recognised column names |
|-------|-------------------------|
| Date (daily) | Date, Day |
| Publish time (posts) | Publish time, Publish date, Post time, Post date, Create time, Date |
| Post ID | Post ID, Video ID, ID |
| Link | Permalink, Video link, Post link, Link, URL |
| Caption | Description, Caption, Video title, Post title, Title, Message |
| Post type | Post type, Media type, Content type, Type |
| Views | Views, Video Views, Total views, Plays, Impressions |
| Profile views | Profile Views, Profile visits, Page visits |
| Likes | Likes, Reactions, Total likes |
| Comments | Comments |
| Shares | Shares, Reposts |
| Saves | Saves, Bookmarks |
| Reach | Reach, Accounts reached |
| Followers | Followers, Total followers |

The upload response lists any `ignoredColumns` (columns the importer did not use). When a real export has a
column that should count, tell me its name and it is a one-line change.

### Combining files

Only the columns present in a daily file are written. So a TikTok Overview file (views, likes, ...) and a separate
Followers file (`Date`, `Followers`) can both be uploaded for the same account and merge into the same days.
Uploading the same file twice changes nothing.

### Dates

- Dates without a year, such as TikTok's "November 13", get the most recent matching year that is not in the future.
- Slash dates are read month first ("11/13/2026"). A date like "13/11/2026" is read day first, since 13 cannot be a month.
  A date like "03/04/2026" is ambiguous and is read as March 4. If your exports use day first, tell me.
- All times are treated as UTC.

### Limits

Only `.csv` files up to 5 MB and 50,000 rows. In Excel, use Save As and choose CSV.

## Sample data

`sample-data/` has fake exports for three customers so you can see the system working before you have real files:

| File | What it is |
|------|------------|
| `facebook-posts-userN.csv` | Facebook posts (Meta Business Suite layout, from memory - not verified against a real export) |
| `instagram-posts-userN.csv` | Instagram posts (same) |
| `tiktok-overview-userN.csv` | TikTok daily overview, 60 days (the real export layout) |
| `tiktok-followers-userN.csv` | TikTok daily followers, 60 days |
| `real-tiktok-overview.csv` | The real TikTok export you shared |

The three customers are built to differ: user1 grows fastest on TikTok, user2 leads on Instagram, user3 is
strongest on Facebook and declining on TikTok.

### Load it

With the API running, from the project folder:

```powershell
.\scripts\seed-sample-data.ps1 -Email "you@example.com" -Password "your-password"
```

Upload one real file:

```powershell
.\scripts\upload-csv.ps1 -Customer user1 -Platform TikTok -File "C:\Downloads\Overview.csv" -Email "you@example.com" -Password "your-password"
```

If PowerShell blocks a script, first run `Set-ExecutionPolicy -Scope Process Bypass`.

## Secrets

- The signing key for development is in `appsettings.Development.json`. It is only for local use.
- `appsettings.json` has an empty `Jwt:Key` on purpose. The app will not start without a key of at least
  32 characters. For anything shared or deployed, set it outside the file:

  ```bash
  dotnet user-secrets init
  dotnet user-secrets set "Jwt:Key" "<a long random string>"
  ```

  or use the environment variable `Jwt__Key`.
- The database password in `appsettings.json` is for local development only.
- `SocialAccount.AccessToken` must be encrypted before real platform tokens are stored (needed in the API phase).
- Dates are stored as UTC.

## Next steps

4. Analytics endpoints: growth over time, platform comparison, customer comparison
5. React dashboard
