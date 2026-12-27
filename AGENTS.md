# Repository Guidelines

TeacherCorrector helps primary school teachers grade their copies: they photograph the copies, the application reads
them, files them by student and suggests a grading. See [README.md](README.md) to run it.

**State: proof of concept of the user workflow.** Copies are read in the background after they are sent
(`Reading/`). Dictations are then checked by the teacher (`features/checking/`) and graded (`Grading/`):
the code finds the mistakes and computes the score, AI only proposes the kind of each mistake, and the teacher
approves the score. Copies of maths have their own readers, and are graded by computing alone: AI never says whether an
answer is right, and what the code is not sure of is left to the teacher. They are graded without being checked first: the
grading shows the doubts of the reading that change an answer.

## Where code belongs

```
src/TeacherCorrector.Api/
  Program.cs       Composition: services, middleware, startup. No business rule.
  Auth/            Accounts, sign-up, forgotten password, limits of attempts, cookie, ICurrentUser, first administrator and their school
  Contracts/       API requests and responses (records), with field validation
  Controllers/     HTTP only: receive, call a service, answer
  Services/        Business rules, access rights, photo storage
  Reading/         OCR of the pages: the zones of a page of maths and their changes by the teacher, the two readers of each kind of assignment, their comparison, the words set aside, the pupil's name, the queue
  Grading/         Dictated text (typed, read or deduced), the frames of what to read on a photo, comparison with it, kinds of mistakes; expected answers of maths (typed, read on a photo or found on the copies), the worksheet of each copy, the answer to each question, exact calculation; scales, results of a class
  Guides/          Guided discovery of the features, example to practice on
  Foundry/         Settings, clients and time limit of the Azure resource shared by the readers and the chat model
  Demo/            Trial without an account: temporary account, quotas, erasure, routes open to it
  Credits/         Weekly AI quota of each teacher: cost of the calls, balance, credits added
  Mail/            Sending of the messages, through Brevo
  Data/            Entities, AppDbContext, EF Core migrations
tests/             xUnit tests: the real application on in-memory SQLite
web/src/
  api.ts           The only place that calls the API
  useLoad.ts       Loads the data of a screen
  components/      Shared elements: ui, fields, dialogs, Layout
  features/        One screen per file; a folder when it needs several (accounts/, home/, guides/, classroom/, sending/, checking/, grading/, teachers/, demo/)
  test/            Vitest tests
.github/workflows/ Checks of the pull requests, deployment of main to production
```

## Commands

```powershell
dotnet build TeacherCorrector.slnx -warnaserror
dotnet test TeacherCorrector.slnx
dotnet run --project src/TeacherCorrector.Api
dotnet tool restore
dotnet ef migrations add <Name> --project src/TeacherCorrector.Api --output-dir Data/Migrations
npm run dev --prefix web
npm run lint --prefix web
npm test --prefix web
npm run build --prefix web
```

A running API locks the Debug build: stop it, or build with `-c Release`. A running Vite server makes `npm ci` fail in
the same way.

## Rules that must never be broken

1. **Access rights.** `SchoolAccess` alone decides who sees what: a teacher reaches their classes, the head of a school
   those of its teachers, and nobody else does, the administrator included. Every read or change of school data requested
   by a user starts with it. A forbidden item answers 404, like a missing one. Only `PageReadingQueue` and
   `DemoCleaner`, which work for no user, do without it. A visitor of the demo is refused every route without `[OpenToDemo]`.
2. **Pupils' data.** They are minors. Whatever changes in what is stored, sent or shown is written on the page `PersonalData`. No name, photo or copy text in logs, tests, technical error messages or Git. A
   photo is only served, or sent to a reader, after an access check.
3. **Received files.** The type is read from the content (`ImageFormat`), never from the name or the header. The stored
   name is generated.
4. **Deletions.** Database rows first, files second (`SubmissionService.SaveDeletionAsync`).
5. **Approved scores.** Whatever changes a text, a page or a scale goes through `GradingLock`: an approved score never moves
   until the teacher reopens it.
6. **Changing requests.** They carry the `X-TeacherCorrector` header, checked by the API. Do not enable CORS.
7. **Secrets.** No real secret in Git. `appsettings.Development.json` holds local secrets: it is ignored by Git and
   never published. Never display its values.
8. **Database.** Every schema change is a migration. Do not edit a migration that was already shared. The application
   applies them when it starts, in production too: point out every new one in the pull request, above all if it deletes
   data.
9. **AI calls.** Every one goes through `CreditService.SpendAsync`, which refuses it without credit and charges the
   teacher. The interface shows credits, never money.
10. **Deployment.** Keep `target-delete: 'false'` in `deploy.yml`, and the photos (`Storage:Path`) outside `wwwroot`: a
   deployment must never erase files on the server.

## SOLID, as applied here

- **Single responsibility.** A controller translates HTTP, a service holds the rules of one subject, `IPageStore` stores
  files. If describing a class takes an "and", split it. In React, logic goes into a hook (`usePhotoPile`) or a pure
  function (`distribute`), display into the component.
- **Open/closed.** A new storage (Azure Blob, for example) is a new `IPageStore` class and one line in
  `SchoolServicesSetup`, without touching `SubmissionService`.
- **Liskov substitution.** Every implementation keeps the contract: same errors, same cancellation. A test fake must be
  able to replace the real class.
- **Interface segregation.** `ICurrentUser` only exposes what services need, not `HttpContext`.
- **Dependency inversion.** Services receive their dependencies through the constructor and know nothing about HTTP.
  Infrastructure is chosen only in the `*Setup` classes and `Program.cs`.

**No abstraction without a need.** Create an interface for two implementations, a technical boundary (files, AI, clock)
or a context to isolate. No "one interface per service", and no repository layer on top of EF Core.

## Clean Code

- Names from the domain: classroom, student, assignment, submission, page. No `Manager`, `Helper` or `Data`.
- Several changes that go together are saved with `db.InTransactionAsync`: the database may ask to start again.
- Short methods, at a single level of abstraction. Return early rather than nest.
- No magic value: a named constant, or an option validated at startup.
- Comments say why, not what. Delete dead code instead of commenting it out.
- Refusals meant for the user go through `SchoolException`; never swallow an exception silently.
- A refactoring does not change behavior; keep it apart from new features.

## Language

- **English for everything technical**: code, identifiers, comments, logs, internal errors, configuration, workflows,
  tests, commits and documentation (including this file and the README).
- **French for everything the user sees**: interface text, `SchoolException` messages, validation messages and the
  addresses of the web pages (`/devoirs`, `/envoi`).

## Style

- **C#**: nullable enabled, file-scoped namespaces, primary constructors, `record` for contracts, `Async` suffix,
  `CancellationToken` passed everywhere the called API accepts it.
- **TypeScript**: two spaces, single quotes, no semicolons, no `any`.
- **Way back**: every action can be undone, changed or deleted from the screen where its result shows, in the demo too. What
  cannot be brought back (a deleted photo) asks first and says what goes with it. A new action comes with its way back.
- **Interface**: reuse `components/` and the colors of `index.css`. Every field has a label, every action works from the
  keyboard, and every screen is checked at phone width.
- Fix a warning rather than silence it. Otherwise disable it as close as possible to the code, with the reason.

## Tests

- Every new rule and every fixed bug has a test. For a bug, write the failing test first.
- Every new route has an access test: without a session, and with another teacher's account.
- An answer given before signing in never tells whether an address has an account.
- C# tests need neither SQL Server nor any external service. Names: `Subject_Situation_Result`.
- Test data is made up.

## End of a task

Every task that changes the repository ends with these steps, without waiting to be asked:

1. **Refactoring, if needed.** Read the changed code again, and the code it touches, against the SOLID and Clean Code
   sections above. Fix what breaks them: a repeated rule, a class with two subjects, a long method, dead code, a color
   outside `index.css`. Behavior stays the same and the tests prove it. If nothing needs it, change nothing.
2. **Checks.** Build, lint and tests are green on both sides, with the commands above.
3. **Pull request.** Push the work branch and open a pull request to `main`, or update the one already open for it. It
   says what changes and why, and points out every new migration.
4. **Follow-up.** Follow the pull request until the build and the tests of `deploy.yml` have ended. When one fails, read
   its log, fix the cause, push again and go on following. Never skip or weaken a test to get green.
5. **Report.** Give the link of the pull request and the real result of the checks.

Never merge without an explicit request: **every push to `main`, a merge included, deploys to production**.

## Commits

Short imperative message. A refactoring has its own commits, apart from the feature. Work happens on a branch, never
directly on `main`. Build, lint and tests are green before every commit, and on the pull request before it is merged:
GitHub may use a more recent SDK, with stricter analyzers.
