# TeacherCorrector

Helps primary school teachers grade their pupils' copies.

**Current state: proof of concept of the user workflow.** You can sign in, manage teachers, classes, students and
assignments, then send the photographed copies. Reading the photos (OCR) and grading them with AI are not built yet: a
copy that was sent stays in the "Received" status.

## Layout

- `src/TeacherCorrector.Api`: ASP.NET Core API (.NET 10), EF Core on SQL Server, ASP.NET Core Identity.
- `tests/TeacherCorrector.Api.Tests`: xUnit tests, on an in-memory SQLite database.
- `web`: React, TypeScript, Vite and Tailwind CSS front end. The interface is in French.

## Run locally

Requirements: .NET 10 SDK, Node.js 22 and SQL Server.

1. Start SQL Server, from a PowerShell opened as administrator: `Start-Service MSSQLSERVER`.
2. Start the API: `dotnet run --project src/TeacherCorrector.Api`. In Development it creates the `TeacherCorrector`
   database, applies the migrations and creates the administrator account.
3. Start the front end: `cd web`, `npm install`, `npm run dev`.
4. Open <http://127.0.0.1:5200>.

The API listens on port 5100 and the front end on port 5200, so that both can run next to AgentRAG.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server database. Locally: Windows authentication on `localhost`. |
| `Admin:Email`, `Admin:Password` | First administrator, created at startup only while there is none. |
| `Storage:Path` | Folder of the photos, relative to the application: `../private/copies` by default, `App_Data/copies` in Development (both ignored by Git). |
| `Storage:MaxPageMegabytes` | Largest accepted photo, 15 MB by default. |

The local administrator's credentials are in `src/TeacherCorrector.Api/appsettings.Development.json`. They are for
development only and are never delivered to the server. Do not reuse this password anywhere else.

## Deployment

As for AgentRAG, GitHub Actions ([deploy.yml](.github/workflows/deploy.yml)) deploys `main` to the IIS site on every
push, or on demand from the Actions tab. It checks and tests the front end and the API, puts them together, then sends
them with WebDeploy. A build, lint or test error stops everything before anything is sent. The host must support
ASP.NET Core 10, WebDeploy and SQL Server.

### One-time setup

1. In GitHub, under **Settings > Secrets and variables > Actions**, create four secrets from the site's WebDeploy
   credentials (those of TeacherCorrector, not those of AgentRAG):

   | Secret | Value |
   |---|---|
   | `WEBSITE_NAME` | Name of the IIS site |
   | `SERVER_COMPUTER_NAME` | Address of the WebDeploy server, with `https://` and the port |
   | `SERVER_USERNAME` | WebDeploy user name |
   | `SERVER_PASSWORD` | WebDeploy password |

2. On the host, set the site's environment variables:

   | Variable | Value |
   |---|---|
   | `ConnectionStrings__DefaultConnection` | Connection string of the production SQL Server database |
   | `Admin__Email` | Address of the first administrator |
   | `Admin__Password` | Their password, at least 10 characters, to change after the first sign-in |

3. Create the tables (see below) **before** the first deployment: the application does not start without them.

### Update the database

The workflow never changes the production database. When a delivery contains a migration, apply it before pushing to
`main`:

```powershell
dotnet tool restore
dotnet ef migrations script --idempotent --project src/TeacherCorrector.Api --output artifacts/migrations.sql
```

Then run `artifacts/migrations.sql` on the production database, with SQL Server Management Studio or `sqlcmd -I`. The
script can safely be run again: it only applies what is missing. Every workflow run also provides it, as the
`database-migrations` artifact.

### Photos of the copies

They stay on the server, in `private/copies`. MonsterASP.NET gives every site this
[`private` folder](https://help.monsterasp.net/websites/configuration/data-protection-keys) next to `wwwroot`: the
application can write to it, it is not reachable over HTTP and deployments do not touch it. On another host, set
`Storage__Path` to a folder with the same properties. The application does not back the photos up.

## Access rights

A teacher only sees their own classes, with the students, assignments and copies in them. An administrator sees
everything and manages the accounts. This rule is written in a single place, `Services/SchoolAccess.cs`: every new query
must go through it.

## Checks

```powershell
dotnet build TeacherCorrector.slnx -warnaserror
dotnet test TeacherCorrector.slnx
npm run lint --prefix web
npm test --prefix web
npm run build --prefix web
```

The development rules (architecture, Clean Code, SOLID, tests) are in [AGENTS.md](AGENTS.md).
