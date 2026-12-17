# TeacherCorrector

Aide à la correction des copies pour les enseignants de l'école primaire.

**État actuel : POC du parcours utilisateur.** On peut se connecter, gérer les enseignants, les classes, les élèves
et les devoirs, puis envoyer les photos des copies. La lecture des photos (OCR) et la correction par IA ne sont pas
encore développées : une copie envoyée reste au statut « Reçue ».

## Organisation

- `src/TeacherCorrector.Api` : API ASP.NET Core (.NET 10), EF Core sur SQL Server, ASP.NET Core Identity.
- `tests/TeacherCorrector.Api.Tests` : tests xUnit, sur une base SQLite en mémoire.
- `web` : interface React, TypeScript, Vite et Tailwind CSS.

## Lancer en local

Prérequis : SDK .NET 10, Node.js 22 et SQL Server.

1. Démarrer SQL Server, dans un PowerShell ouvert en administrateur : `Start-Service MSSQLSERVER`.
2. Lancer l'API : `dotnet run --project src/TeacherCorrector.Api`. En développement, elle crée la base
   `TeacherCorrector`, applique les migrations et crée le compte administrateur.
3. Lancer l'interface : `cd web`, `npm install`, `npm run dev`.
4. Ouvrir <http://127.0.0.1:5200>.

L'API écoute sur le port 5100 et l'interface sur le 5200, pour cohabiter avec AgentRAG.

## Configuration

| Clé | Rôle |
|---|---|
| `ConnectionStrings:DefaultConnection` | Base SQL Server. En local : authentification Windows sur `localhost`. |
| `Admin:Email`, `Admin:Password` | Premier administrateur, créé au démarrage seulement s'il n'en existe aucun. |
| `Storage:Path` | Dossier des photos (`App_Data/copies` par défaut, ignoré par Git). |
| `Storage:MaxPageMegabytes` | Taille maximale d'une photo, 15 Mo par défaut. |

Les identifiants de l'administrateur local sont dans `src/TeacherCorrector.Api/appsettings.Development.json`. Ils ne
servent qu'au développement : en production, définir ces clés par variables d'environnement (`Admin__Password`…) et
appliquer les migrations avant le déploiement avec `dotnet ef database update --project src/TeacherCorrector.Api`.

## Droits d'accès

Un enseignant ne voit que ses classes, avec leurs élèves, devoirs et copies. Un administrateur voit tout et gère les
comptes. Cette règle est écrite à un seul endroit, `Services/SchoolAccess.cs` : toute nouvelle requête doit passer par lui.

## Vérifier

```powershell
dotnet build TeacherCorrector.slnx -warnaserror
dotnet test TeacherCorrector.slnx
npm run lint --prefix web
npm test --prefix web
npm run build --prefix web
```

Les règles de développement (architecture, Clean Code, SOLID, tests) sont dans [AGENTS.md](AGENTS.md).
