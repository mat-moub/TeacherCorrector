# TeacherCorrector

Helps primary school teachers grade their pupils' copies.

**Current state: proof of concept of the user workflow.** You can create an account, join a school, manage teachers, classes,
students and assignments, then send the photographed copies. They are read in the background and filed under the pupil
whose name they carry. You check what was read of a dictation next to the photo, one doubtful word after the other. Dictations are then
graded: you adjust the mistakes found, the score follows, and you approve it. The pages of a dictation and of a class
show what the scores approved so far say about it. A dictation can also be tried without an account. Copies of maths
are graded question by question against the expected answers, as soon as they are read: only the doubts that can change an answer are shown.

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
| `Admin:Email`, `Admin:Password` | First administrator, created at startup only while there is none, at the head of a first school. |
| `Storage:Path` | Folder of the photos, relative to the application: `../private/copies` by default, `App_Data/copies` in Development (both ignored by Git). |
| `Storage:MaxPageMegabytes` | Largest accepted photo, 15 MB by default. |
| `OpenAI:Endpoint`, `OpenAI:ApiKey` | Microsoft Foundry resource that hosts the models and both readers. Without a key, reading is refused and the rest works. |
| `OpenAI:OcrModel` | Name of the Mistral OCR deployment. |
| `OpenAI:ReadingTimeoutSeconds` | Longest reading of a page, 60 seconds by default. |
| `OpenAI:ChatModel` | Name of the chat deployment that sorts the words of a page, proposes the kind of each mistake, finds a dictated text and reads an answer key. It must accept images. |
| `OpenAI:ChatTimeoutSeconds` | Longest wait for each of its answers, 60 seconds by default. |
| `Mail:ApiKey` | Key of the Brevo account that sends the messages. |
| `Mail:SenderAddress` | Who the messages come from, on a domain authenticated in Brevo. |
| `Mail:ContactAddress` | Who answers the teachers. Receives the replies, and is shown on the page about personal data. |
| `Mail:SiteAddress` | The https address of the site, for the links of the messages. |
| `Registration:IsOpen` | `true` to let teachers create their account themselves, `false` by default. Needs the four settings above. |
| `Credits:WeeklyBudgetInEuros` | What each teacher in a school may spend on AI every week, 5 by default. |
| `Credits:WeeklyBudgetWithoutSchoolInEuros` | The same for a teacher without a school, 1 by default. |
| `Credits:CommonBudgetWithoutSchoolInEuros` | What all the teachers without a school may spend together every week, 20 by default. |
| `Demo:IsOpen` | `true` to let anyone try a dictation without an account, `false` by default. Needs the `OpenAI` section. |
| `Demo:CopiesPerTrial` | How many copies a trial can hold, of one photo each, 3 by default. |
| `Demo:MinutesBetweenTrials` | How long the same device waits before another trial, 30 by default. |
| `Demo:TrialsPerAddress` | How many trials the same network can start in that time, 5 by default. |
| `Demo:HoursKept` | How long a trial is kept, 2 by default. |
| `Demo:MaxOpenTrials` | How many trials can exist at once, 20 by default. |
| `Credits:DemoBudgetInEuros` | What one trial may spend on AI, 0.05 by default. |
| `Credits:CommonDemoBudgetInEuros` | What all the trials may spend together every week, 5 by default. |
| `Credits:EurosPerCredit` | Value of one credit, 0.005 by default: a teacher has 1000 credits a week, or 200 without a school. |
| `Credits:DocumentIntelligenceEurosPerThousandPages`, `Credits:MistralEurosPerThousandPages` | Price of the two readers, 1.5 and 4 by default. |
| `Credits:ChatEurosPerMillionInputTokens`, `Credits:ChatEurosPerMillionOutputTokens` | Price of the chat model, 0.10 and 0.50 by default. |

The local administrator's credentials are in `src/TeacherCorrector.Api/appsettings.Development.json`. They are for
development only and are never delivered to the server. Do not reuse this password anywhere else.

## Deployment

As for AgentRAG, GitHub Actions ([deploy.yml](.github/workflows/deploy.yml)) deploys `main` to the IIS site on every
push, or on demand from the Actions tab. It checks and tests the front end and the API, puts them
together, then sends them with WebDeploy. A build, lint or test error stops everything before anything is sent. A pull
request goes through the same steps, without the delivery: merge it once they pass. The host must support ASP.NET Core
10, WebDeploy and SQL Server.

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

### Open the sign-up

It stays closed, and forgotten passwords are renewed by the administrator, until these steps are done:

1. The data protection officer has given a favorable opinion on the application receiving pupils' data. Before opening,
   check that the page `/donnees` (`web/src/features/accounts/PersonalData.tsx`) says what is really done with it, and
   ask the officer again if that changes.
2. In [Brevo](https://www.brevo.com), authenticate a domain you own with the DNS records it gives (DKIM and DMARC), add
   the sender address and create an API key. A free address (Gmail, Outlook) cannot be authenticated: the messages would
   be refused or end up in the spam folder.
3. On the host, set `Mail__ApiKey`, `Mail__SenderAddress`, `Mail__ContactAddress` and `Mail__SiteAddress`. Forgotten
   passwords work from then on: try with your own account.
4. Set `Registration__IsOpen` to `true`.

### Open the demo

The favorable opinion above lets the demo receive real copies. It stays closed until these steps are done:

1. Set `Mail__ContactAddress`: the page `/donnees` must tell whom to write to.
2. Set `Demo__IsOpen` to `true`.
3. Start a trial from two different networks, a computer and a phone without Wi-Fi for example, then look at the column
   `Address` of the table `DemoTrials`. The two addresses must differ: if they are the same, the host hides the address of
   the visitors, who would all share one quota. Close the demo until this is solved.

## Demo without an account

At `/demo`, anyone can grade a dictation with up to three of their own copies. A trial is a temporary account, without a
password, holding a class of numbered pupils and one dictation: the screens, the access rules and the reading are those of
the teachers. The visitor only reaches the routes marked `[OpenToDemo]`; a new route is closed to them by default.

- A device can start one trial every 30 minutes, and a network five: a whole school can share one address. The device is
  known by a random number in a cookie.
- A photo deleted from a trial can be sent again: only the photos kept count.
- A trial has its own AI budget, and the trials share another one, apart from that of the teachers.
- Everything in a trial is erased when the visitor asks for it, or after two hours. The application checks every ten
  minutes and when it starts: on a host that puts an idle site to sleep, the photos wait for the next visit.
- The network and the device are forgotten with the trial, two hours after it started.

## Accounts

A teacher signs up with their address and a password, then opens the link received and types the password again: the link
alone would let someone open an account in the name of another person. No answer tells whether an address has an account;
only a message to that address does. An address not confirmed is forgotten after seven days. The number of attempts and of
messages is limited, by place and by address (`Auth/RequestLimits.cs`, `Auth/AccountMails.cs`).

A teacher deletes their account from their page, with their classes, pupils, copies and photos. The head of a school must
first be replaced, and the administrator's account stays.

## Reading the copies

Every page received is read in the background, one at a time, then kept in the database. A failed reading is tried again
four times within the hour; after that, the teacher can ask for it again. The teacher can also cancel a reading that takes
too long: a call already sent is still billed, but its answer is thrown away. Pages received before the reading was set up
are read too. A host that puts an idle site to sleep stops the reading with it: it goes on at the next visit, and nothing
is lost.

The host gives the application 512 MB and stops it beyond (error 503). A photo therefore goes from the disk to Azure piece
by piece (`Foundry/PhotoJsonContent.cs`), and the runtime keeps its own data under 200 MB (`System.GC.HeapHardLimit`, in the
project file). Only the zones of a page of maths need its pixels: they take 64 MB at most, for a moment
(`Reading/PhotoPixels.cs`, with SkiaSharp), and one photo at a time is open.

Two readers hosted by Foundry are compared. For a dictation:

- **Azure Document Intelligence** is the main reader: it keeps most of the pupils' mistakes.
- **Mistral OCR** is the second one. Wherever it disagrees, the word is marked as doubtful, for the teacher to check.
  It does not tell where a word is: a word that it alone saw goes to the line where it found it, or where a line starts
  with a hole. The teacher's marks between two lines do not count. The photo shows an estimated place, in a dashed frame.

The chat model (`OpenAI:ChatModel`) then receives the photo and the numbered words of a dictation. It says which lines and words are not
the pupil's text (name, date, title, teacher's marks) and what name is written on the copy. It answers with numbers, so it
cannot correct a mistake. The words it sets aside are neither checked nor graded; the teacher can show them and put them
back. Without an answer, the whole page is kept.

A page of maths is first cut into zones (`Reading/MathsZoning.cs`), because a printed calculation beside the pupil's answer
makes the chat model read the right answer instead of the one written. It gives the frames of the answers, exercise by
exercise, of the worksheets and of what is around them:

- the answers and the filled worksheets are each read alone, enlarged;
- a blank worksheet is read alone too, and set aside: if the pupil did write on it, the teacher can put it back;
- the drawings, the title and the pieces of other sheets are not read by the main reader.

The second reader receives the whole page, with the blank worksheets and the other sheets hidden: it finds the answers that
no zone holds. A page whose zones are not found, or show no answer, is read whole. A line of answers is followed to the zone
beside it, or to the edge of the photo, because its end is often cut.

The zones are kept with the text. The teacher sees them on the photo ("Cadres"), while checking or grading, and can move,
change, add or delete one, or go back to those that were found (`Reading/PageZoneService.cs`). Only the zones that change are
read again, by both readers, and charged; the corrections made in the others stay. The grading of the copy is removed. A page
read before its zones were kept counts as a single one: its first change replaces its whole text.

Maths have their own readers, because Document Intelligence loses the fractions and the signs:

- the **chat model** is the main reader: it gives the questions of a zone one by one, with their number, the name written on the copy,
  and what is not a question (date, instructions, example), which is set aside;
- **Mistral OCR** is the second one, without the first one's answer. Each question is looked for anywhere in what it read,
  since it does not follow the same order;
- **Document Intelligence** only helps to tell where each number is. Mistral OCR gives the place of a line, or at times of the
  whole page: the line (`Reading/MathsLinePlaces.cs`), then each number and fraction in it (`Reading/MathsPartPlaces.cs`),
  are followed on the digits that Document Intelligence placed. When it does not answer, the numbers share their line by their
  length. A line that is hardly seen is framed at its height in its block; on a whole page, where nothing tells its height, it
  has no frame. Neither the chat model nor Azure AI Vision is asked for the place of a number: on real copies, they gave worse
  ones. The chat model only places whole exercises.

A chat model may silently correct a calculation, and Mistral OCR reads some 1 as 7. So only the numbers and the signs are
compared (`Reading/MathsComparison.cs`): any that differ, or that a single reader saw, are doubtful. The words around them are
not. The teacher does not have to check them first: the grading shows those that matter. No reader ever receives the expected answers: it would then read them on the copy.

An assignment whose kind changes has its copies read again by the other readers. What was read or corrected before is lost,
and the form says so.

A copy sent without its pupil is filed by code, from the name read on it, among the pupils of the class:

- a single pupil has this name: the copy is theirs;
- nobody has a name like it: the pupil is added to the class;
- the name is only close ("Léo" for "Léa"), several pupils have it, or the pupil already has a copy: the teacher chooses.

The copies can also be sent in the order of the class, as a pile. Pages read before this sorting existed keep all their
words: delete the page and send it again to have it sorted.

While a word is checked, the photo comes closer to it and highlights it, at the place given by Document Intelligence. In a
dictation, a word that only Mistral OCR saw has no place; in maths, a number that it did not see has none: a dashed frame then goes from the word before it to the one after. Pages read
before places were kept show the photo alone; to have them, delete the page and send it again; the same goes for the pages of
maths read when a number was framed with its whole line. The mistake chosen while
grading is shown in the same way, on the photo of its page; a forgotten word is framed between its neighbours.

A wrong photo is changed or deleted from the photo itself, while checking or grading, or from the page of the assignment. The
new photo is a new page, at the same place, read from the start; the grading of the copy is removed.

Every correction is saved at once, and the text first read is kept beside it (`PageReading.OriginalLines`): the teacher can
go back to it at any time. Pages read before it was kept do not offer it. A page is approved only when no doubtful word is left; correcting an approved page
puts it back to be checked. The words that were doubtful stay marked once settled, with what else was read there. Pages
settled before this was kept have none.

## Grading dictations

The code compares the checked copy with the dictated text of the assignment; the same copy always gives the same mistakes
and score. The chat model (`OpenAI:ChatModel`) only proposes the kind of each mistake, from the wrong words and the dictated
ones around them. It can be slow: the score never waits for it and does not depend on it.

The dictated text can be typed, read on a photo (Mistral OCR alone; the photo is not kept) or deduced from the copies
already read: the chat model receives the words of ten copies at most, without the names. Both only fill the form in: the
teacher reads the text over before saving it, because every score rests on it.

What to read on a photo is framed by the application (`Grading/SourceFrameService.cs`), for a dictated text and for an answer
key. The browser sends the whole photo, reduced; the teacher sees the frames, changes them if needed, and only what is in them
is then sent to be read, on a single photo whose remainder is hidden. When nothing is found, the teacher frames it by hand.

- A dictated text (`Grading/BlockTextFinder.cs`): Mistral OCR tells where each paragraph is, and the chat model which ones make
  the text, without its title, its signature or the articles around it. Each column gets a frame. Asked for the places too,
  the chat model lost a column of a newspaper.
- An answer key: the zones of a page of maths (`Reading/MathsZoning.cs`), questions and answers.

Each photo is therefore charged twice, once to find the frames and once to read them.

- Score: (words asked − counted mistakes + 1 for care) ÷ words asked. The whole text is asked by default; the teacher can
  ask a pupil for its beginning only, and mistakes after it do not count.
- Forgotten words, punctuation and anything the teacher unticks are reported without counting.
- Kinds: H homophone, O spelling, A agreement, C conjugation, M capital, P punctuation, I infinitive or past participle,
  N forgotten word.
- The words that were doubtful are marked in the grading, right ones included. The teacher goes through them, or corrects
  the reading of any mistake, without leaving it: the copy is compared again, the page stays approved, and what they chose
  for the other words is kept. Gradings prepared before this existed do not offer it.
- The teacher can start a grading again: their choices are forgotten, the checked text stays.
- Any other change to the dictated text, a page or its checked text removes the grading, which is prepared again from the
  new text.
- Approving a score makes it final. Its text, pages, dictated text and scale are then refused any change until the teacher
  reopens it. Deleting the assignment or the pupil stays possible.

The page of a class shows the average of its last five dictations, the kinds of mistakes found in them and the results of
each pupil. Everything there is out of 20, whatever the scale of the dictation, and rests on approved scores only: a proposed
score, and a mistake that does not count, say nothing yet.

Chat models were tried and rejected for reading the dictations: they silently correct the mistakes. The result is deleted from
Document Intelligence as soon as it is read. WebP copies cannot be read. Deploy the models as **Data Zone
Standard**, so that pupils' copies are processed in the European Union.

## Grading maths

The teacher types the expected answers in the assignment, one question per line; the other lines are the wording:

```
2a) 18/3 = 6
2d) 17/5 = 3 u + 2/5
3c*) 3 + 1/4 = 13/4
```

A star marks a question that the teacher can make optional for the whole assignment: it then counts neither for nor
against the pupil. The page of the assignment lists the questions it understood, and points out an answer that is not worth
its own calculation.

Pupils of different levels can have different worksheets in the same assignment: a line `Fiche B` starts another one
(`Grading/Worksheet.cs`). Each copy is graded with the worksheet whose calculations stand on it, those of a worksheet glued
there included (`Grading/WorksheetSearch.cs`). When the copy does not tell, the teacher chooses before the score can be
approved, and can change it at any time.

The answers can also be read on a photo of the blank worksheet, of its answers or of a copy the teacher has marked, framed as said above for a dictated text; the photo
is not kept. The chat model only copies what is written (`Grading/ChatExerciseReader.cs`), and the code settles the answers
(`Grading/AnswerKeyDraft.cs`): the one on the photo when it is worth its calculation, otherwise the result it computes, written
the way the exercise asks. What it cannot compute is left to the teacher, who is told where each answer comes from and reads
them over before saving. A calculation misread on the photo is the one mistake that nothing else finds. A photo whose numbers are already used for
other calculations is added as another worksheet.

They can be found without any photo too, on the copies already sent (`Grading/CopiedWorksheetService.cs`). The text already
read tells which copies show the same worksheet (`Grading/WorksheetCopies.cs`): one of each is cut into zones again, and its
worksheet, blank if possible, is read as above.

No AI takes part in the grading itself, so it spends no credit. Each answer is found by the calculation the pupil copied, then by its label,
then by the order of the questions (`Grading/AnswerSearch.cs`), and compared with exact fractions (`Grading/MathsAnswer.cs`):

- the expected answer, with every step right: right;
- another result, no answer, or nothing on the copy: wrong;
- the right value written otherwise, a wrong step beside the right answer, or a line that cannot be computed: the teacher
  decides, and the score cannot be approved before that;
- a wrong answer that only its order gives to the question, or that is the one expected for another question, and a missing
  answer while a part of the copy answers no question: the teacher decides too.

A copy is graded as soon as it is read, with its doubts. Each answer is judged in all the ways it can be read
(`Grading/PossibleReadings.cs`, `Grading/DoubtfulAnswer.cs`): when they all give the same verdict, the doubt is not even
shown; otherwise the teacher sees the other reading, and decides. On real copies, some ninety doubtful numbers came down to four
questions. Three things raise no doubt: the calculation copied from the worksheet, which is known, a sign that one reader
missed, and a 1 that Mistral OCR reads as 7. What Mistral OCR alone saw does not spoil a right answer, but can neither make one
right nor wrong without the teacher. The text can still be corrected, from the grading: the copy is then graded again.

One point of the score is for the care, given by the teacher; the questions share the others equally. The results of a class
over several assignments still come from the dictations alone.

## Guides and example

The first days, the home page presents each feature with a guide: a few steps on the teacher's own work, on the real
screens. How far they are comes from what they have done; only the guides they hide are remembered. A new feature gets its
guide in `web/src/features/guides/guides.ts` and `Guides/GuideService.cs`.

The dictation guide can be followed on an example: a class of three invented pupils whose copies were drawn and are already
read, in `Guides/Example`. It spends no credit, appears in no result, stays hidden from the head of the school and receives
no real copy. Deleting it removes everything in it.

## AI credits

Every teacher has an AI allowance each week, shown in credits and never in money: 1000 in a school, 200 without one. The
teachers without a school also share a common budget: once it is spent, they all wait for the next week. The allowance comes back on Monday at
midnight, French time; what is left is lost. An administrator can add credits to the current week of an account, from the
list of teachers.

Each call to a reader or to the chat model is charged what it costs at the configured prices, to the teacher of the class
it concerns, even when the head of the school asked for it. A dictated text or an answer key read on a photo has no class:
the person asking pays. A call that was billed counts, even if its result could not be used. With the default prices, reading a page costs
about one credit, and up to one and a half in maths.

Without credit, the pages sent wait to be read, the dictated text and the answer keys can no longer be proposed and the kinds of mistakes are
not looked for. Checking, grading and scores go on. A call started with a little credit left is completed.

The prices are estimates from public price lists: compare them with the Azure invoice.

## Schools and access rights

Teachers work alone or in a school. Alone, nobody else sees their classes, nor the students, assignments and copies in
them. To join a school, they type the code given by its head, under **Compte**: the head then sees and changes their
classes, until they leave or are removed. The classes always go with their teacher.

| | Sees and changes | Manages |
|---|---|---|
| Teacher | Their classes | Whether they are in a school |
| Head of a school | Their classes and those of its teachers | The code of the school, its teachers, and which of them has a class |
| Administrator | Their classes only, unless they also head a school | The accounts, the credits, the schools and who heads them |

A school has one head, named by the administrator, and a person heads one school. The first administrator heads a first
school, to rename or to hand over. A new account starts in the school chosen by the administrator; afterwards, only the
teacher joins one.

This rule is written in a single place, `Services/SchoolAccess.cs`: every new query must go through it.

## Checks

```powershell
dotnet build TeacherCorrector.slnx -warnaserror
dotnet test TeacherCorrector.slnx
npm run lint --prefix web
npm test --prefix web
npm run build --prefix web
```

The development rules (architecture, Clean Code, SOLID, tests) are in [AGENTS.md](AGENTS.md).
