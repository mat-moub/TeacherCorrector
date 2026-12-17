# TeacherCorrector

Helps primary school teachers grade their pupils' copies.

**Current state: proof of concept of the user workflow.** You can sign in, manage teachers, classes, students and
assignments, then send the photographed copies. They are read in the background, then you check the text next to
the photo, one doubtful word after the other. Dictations are then graded: you adjust the mistakes found, the score
follows, and you approve it. Grading maths is not built yet.

## Layout

- `src/TeacherCorrector.Api`: ASP.NET Core API (.NET 10), EF Core on SQL Server, ASP.NET Core Identity.
- `tests/TeacherCorrector.Api.Tests`: xUnit tests, on an in-memory SQLite database.
- `web`: React, TypeScript, Vite and Tailwind CSS front end. The interface is in French.

## Run locally

Requirements: .NET 10 SDK, Node.js 22 and SQL Server.

1. Start SQL Server, from a PowerShell opened as administrator: `Start-Service MSSQLSERVER`.
2. Create `src/TeacherCorrector.Api/appsettings.Development.json`, which Git ignores:

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=TeacherCorrector;Trusted_Connection=True;TrustServerCertificate=True"
     },
     "Storage": { "Path": "App_Data/copies" },
     "Admin": { "Email": "admin@teachercorrector.test", "Password": "<at least 10 characters>" },
     "OpenAI": { "ApiKey": "<key of the Foundry resource>" }
   }
   ```

3. Start the API: `dotnet run --project src/TeacherCorrector.Api`. It creates the `TeacherCorrector` database, applies
   the migrations and creates the administrator account.
4. Start the front end: `cd web`, `npm install`, `npm run dev`.
5. Open <http://127.0.0.1:5200>.

The API listens on port 5100 and the front end on port 5200, so that both can run next to AgentRAG.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server database. Locally: Windows authentication on `localhost`. |
| `Admin:Email`, `Admin:Password` | First administrator, created at startup only while there is none. |
| `Storage:Path` | Folder of the photos, relative to the application: `../private/copies` by default, `App_Data/copies` in Development (both ignored by Git). |
| `Storage:MaxPageMegabytes` | Largest accepted photo, 15 MB by default. |
| `OpenAI:Endpoint`, `OpenAI:ApiKey` | Microsoft Foundry resource that hosts the models and both readers. Without a key, reading is refused and the rest works. |
| `OpenAI:OcrModel` | Name of the Mistral OCR deployment. |
| `OpenAI:ReadingTimeoutSeconds` | Longest reading of a page, 60 seconds by default. |
| `OpenAI:ChatModel` | Name of the chat deployment that proposes the kind of each mistake. |
| `OpenAI:ChatTimeoutSeconds` | Longest wait for those kinds, 60 seconds by default. |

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
   | `OpenAI__ApiKey` | Key of the Foundry resource, to read the copies |

3. Give the SQL account of the connection string the right to change tables (`db_owner` on this database): the
   application applies the migrations itself.

### Update the database

The application applies the missing migrations when it starts, in production as in development. It does not start if one
fails: the reason is then in the host's logs. Back the database up before delivering a migration that deletes data. The
workflow refuses a delivery whose model has changed without a migration.

To check the rights of the account beforehand, run this with the connection string of the site; it must answer 1:

```sql
SELECT IS_ROLEMEMBER('db_owner')
```

### Photos of the copies

They stay on the server, in `private/copies`. MonsterASP.NET gives every site this
[`private` folder](https://help.monsterasp.net/websites/configuration/data-protection-keys) next to `wwwroot`: the
application can write to it, it is not reachable over HTTP and deployments do not touch it. On another host, set
`Storage__Path` to a folder with the same properties. The application does not back the photos up.

## Reading the copies

Every page received is read in the background, one at a time, then kept in the database. A failed reading is tried again
four times within the hour; after that, the teacher can ask for it again. Pages received before the reading was set up
are read too. A host that puts an idle site to sleep stops the reading with it: it goes on at the next visit, and nothing
is lost. Two readers hosted by Foundry are compared:

- **Azure Document Intelligence** is the main reader: it keeps most of the pupils' mistakes.
- **Mistral OCR** is the second one. Wherever it disagrees, the word is marked as doubtful, for the teacher to check.

Every correction is saved at once. A page is approved only when no doubtful word is left; correcting an approved page
puts it back to be checked.

## Grading dictations

The code compares the checked copy with the dictated text of the assignment; the same copy always gives the same mistakes
and score. The chat model (`OpenAI:ChatModel`) only proposes the kind of each mistake, from the wrong words and the dictated
ones around them. It can be slow: the score never waits for it and does not depend on it.

- Score: (words asked − counted mistakes + 1 for care) ÷ words asked. The whole text is asked by default; the teacher can
  ask a pupil for its beginning only, and mistakes after it do not count.
- Forgotten words, punctuation and anything the teacher unticks are reported without counting.
- Kinds: H homophone, O spelling, A agreement, C conjugation, M capital, P punctuation, I infinitive or past participle,
  N forgotten word.
- Changing the dictated text, a page or its checked text removes the grading, which is prepared again from the new text.
- Approving a score makes it final. Its text, pages, dictated text and scale are then refused any change until the teacher
  reopens it. Deleting the assignment or the pupil stays possible.

Chat models were tried and rejected for this step: they silently correct the mistakes. The result is deleted from
Document Intelligence as soon as it is read. WebP photos cannot be read. Deploy the models as **Data Zone
Standard**, so that pupils' copies are processed in the European Union.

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
