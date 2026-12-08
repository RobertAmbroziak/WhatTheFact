# WhatTheFact

Quiz party game: one shared **host** screen (TV, laptop, tablet) shows the questions; players answer on their **phones** after scanning a QR code.

Stack: **.NET 10** (ASP.NET Core, SignalR, EF Core 10) · **React 19 + TypeScript** (Vite) · **SQL Server** (local dev) or **PostgreSQL** (Docker).

## How a game works

1. On the TV open the app and pick **Host**. A room with a 5-character code and a QR code appears.
2. Players scan the QR code (or open the app, pick **Player**, type the code) and enter a name.
3. **The first player to join is the admin.** There is one shared question pool. On their phone the admin sets the number of questions (10 by default), the categories and optionally tags within a category (all by default), the level range (1–5 by default), the answer time (25 s by default) and whether scores are shown during the game (off by default). The panel shows how many questions match. Every question has 4 answers (A–D).
4. Every question has a time limit; a correct answer scores **1 point**, a wrong answer or no answer in time scores 0. When everyone has answered, the answer is revealed early.
5. The admin can **pause/resume**, reveal early, go to the next question, end the game, **edit scores**, **hand admin to another player** and remove players. If the admin's phone drops out for 30 s, admin passes to the next connected player.

Rules already in the engine:
- every browser gets a **guest account remembered by an httpOnly cookie** (365 days);
- the server stores **which questions each user has already seen** (`UserQuestionHistory`). Among the matching questions, those nobody in the room has seen come first; only when those run out does it fill up with the least-seen ones.

## Running locally (SQL Server LocalDB)

You need the .NET 10 SDK, Node 22+ and SQL Server LocalDB (or any SQL Server; change `ConnectionStrings:WhatTheFact`).

```bash
# 1) API – migrates the database on startup (http://localhost:5180); questions are not in the code, they are imported
cd backend
dotnet run --project src/WhatTheFact.Api

# 2) Frontend – Vite proxies /api and /hubs to the API (http://localhost:5173)
cd frontend
npm install
npm run dev
```

### Playing on a LAN (phones)

Vite listens on every interface (`host: true`). **Open the host screen at the computer's IP address**, e.g. `http://192.168.1.20:5173/host`, not at `localhost`: the QR code uses the address the host screen was opened with. The host screen shows a warning when it is opened at `localhost`. On Windows, allow port 5173 through the firewall.

## Database: choosing the provider

The provider is set in configuration, so it can be switched with environment variables:

| Setting | Env var | Values |
|---|---|---|
| `Database:Provider` | `Database__Provider` | `SqlServer` (default) / `PostgreSql` |
| `ConnectionStrings:WhatTheFact` | `ConnectionStrings__WhatTheFact` | connection string |
| `Database:MigrateOnStartup` | `Database__MigrateOnStartup` | `true` (default) / `false` |

The migrations for each provider live in separate assemblies (the same pattern as AfterTab):
- SQL Server: `backend/src/WhatTheFact.Data/Migrations`
- PostgreSQL: `backend/src/WhatTheFact.Data.Migrations.PostgreSql/Migrations`

After changing the model, **add a migration for both providers**:

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <Name> --project src/WhatTheFact.Data --startup-project src/WhatTheFact.Api --output-dir Migrations
dotnet ef migrations add <Name> --project src/WhatTheFact.Data.Migrations.PostgreSql --startup-project src/WhatTheFact.Api --output-dir Migrations -- --Database:Provider=PostgreSql
```

The `http-postgres` launch profile runs the API against a local PostgreSQL instance.

## Docker (PostgreSQL)

```bash
cp .env.example .env
# Set a long, random POSTGRES_PASSWORD in .env
docker compose up -d --build
# → http://<server-ip>:8080
```

A single image: the React build is served by the API from `wwwroot`. Compose requires `POSTGRES_PASSWORD` in `.env`; `APP_PORT` is optional. Behind a reverse proxy with HTTPS, the `X-Forwarded-*` headers are honoured, so the session cookie gets `Secure`. The proxy has to pass WebSockets through for `/hubs/game`.

## Tests

```bash
cd backend
dotnet test --project tests/WhatTheFact.Tests
```

Unit tests cover the game engine (`GameRoom`: scoring, timer, pause, admin, spectators, reconnects) and question selection (history, answer shuffling) and the game settings.

## Structure

```
backend/
  src/WhatTheFact.Api/            controllers, SignalR GameHub, game engine (Game/), cookie sessions (Auth/)
  src/WhatTheFact.Data/           entities, AppDbContext, provider selection, SQL Server migrations
  src/WhatTheFact.Data.Migrations.PostgreSql/
  tests/WhatTheFact.Tests/
frontend/
  src/pages/                      HomePage (Host/Player switch), HostPage (TV), JoinPage + PlayerGame (phone), Admin
  src/game/                       SignalR connection, countdown, user context
  src/i18n/                       pl.json, en.json
```

Game state lives in the API's memory (`RoomRegistry`); restarting the API ends the rooms in progress. Users, questions and question history are in the database.

## Question pool

There are no questions, categories or pictures in the code (no seed); everything is imported into the database.

- **`Categories`** – the category dictionary (about 10); names and descriptions in `CategoryTranslations` (pl, en).
- **`Tags`** – subcategories; every tag belongs to one category, the name is unique within it.
- **`Questions`** – one shared pool: `Text`, `CorrectAnswer`, `WrongAnswer1..3` (always three wrong), `CategoryId`, `TagId`, `Level` 1–5, `Type`. The `(CategoryId, TagId) → Tags(CategoryId, Id)` foreign key makes the database reject a tag from another category.
- **Question types**: `Text` (0); `ImageAnswers` (1) – four picture answers; `ImageQuestion` (2) – a picture with the question, text answers.

Pictures live in `MediaAssets` (bytes, MIME type, SHA-256, plus source, license and author, shown as a small credit on the picture). About 800×800 px.

## Next steps (outside the first version)

- permanent accounts: email/password, Google, Facebook (the `User.IsGuest` model is ready);
- CSV import and a question editor;
- image uploads for questions and answers (the `ImageUrl` fields and the display in the UI already exist).
