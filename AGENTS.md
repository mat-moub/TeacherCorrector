# Guide du dépôt

TeacherCorrector aide les enseignants de primaire à corriger leurs copies : ils photographient les copies, l'application
les range par élève, puis (plus tard) les lit et propose une correction. Voir [README.md](README.md) pour le lancement.

**État : POC du parcours utilisateur.** La lecture (OCR) et la correction par IA sont prévues, pas commencées. Ne pas les
ajouter sans demande explicite.

## Où va le code

```
src/TeacherCorrector.Api/
  Program.cs       Assemblage : services, middlewares, démarrage. Aucune règle métier.
  Auth/            Comptes, cookie, ICurrentUser, création du premier administrateur
  Contracts/       Requêtes et réponses de l'API (records), avec la validation des champs
  Controllers/     HTTP seulement : recevoir, appeler un service, répondre
  Services/        Règles métier, droits d'accès, stockage des photos
  Data/            Entités, AppDbContext, migrations EF Core
tests/             Tests xUnit : la vraie application sur SQLite en mémoire
web/src/
  api.ts           Seul endroit qui appelle l'API
  useLoad.ts       Chargement des données d'un écran
  components/      Éléments partagés : ui, fields, dialogs, Layout
  features/        Un écran par fichier ; un dossier quand il en faut plusieurs (sending/)
  test/            Tests Vitest
```

## Commandes

```powershell
dotnet build TeacherCorrector.slnx -warnaserror
dotnet test TeacherCorrector.slnx
dotnet run --project src/TeacherCorrector.Api
dotnet ef migrations add <Nom> --project src/TeacherCorrector.Api --output-dir Data/Migrations
npm run dev --prefix web
npm run lint --prefix web
npm test --prefix web
npm run build --prefix web
```

Une API en cours d'exécution verrouille la compilation Debug : l'arrêter, ou compiler avec `-c Release`.

## Règles à ne jamais casser

1. **Droits d'accès.** `SchoolAccess` décide seul qui voit quoi. Toute lecture ou modification de données scolaires
   demandée par un utilisateur commence par lui. Un élément interdit répond 404, comme un élément inexistant.
2. **Données d'élèves.** Ce sont des données de mineurs. Pas de nom, de photo ni de texte de copie dans les journaux,
   les tests, les messages d'erreur techniques ou Git. Une photo n'est servie qu'après contrôle d'accès.
3. **Fichiers reçus.** Le type se lit dans le contenu (`ImageFormat`), jamais dans le nom ou l'en-tête. Le nom stocké est
   généré.
4. **Suppressions.** Les lignes en base d'abord, les fichiers ensuite (`SubmissionService.SaveDeletionAsync`).
5. **Requêtes de modification.** Elles portent l'en-tête `X-TeacherCorrector`, vérifié par l'API. Ne pas activer CORS.
6. **Secrets.** Aucun secret réel dans Git. `appsettings.Development.json` ne contient que des valeurs locales.
7. **Base.** Tout changement de schéma passe par une migration. Ne pas modifier une migration déjà partagée.

## SOLID, concrètement ici

- **Responsabilité unique.** Un contrôleur traduit du HTTP, un service porte les règles d'un sujet, `IPageStore` range des
  fichiers. Si la description d'une classe demande un « et », la découper. Côté React, la logique va dans un hook
  (`usePhotoPile`) ou une fonction pure (`distribute`), l'affichage dans le composant.
- **Ouvert/fermé.** Un nouveau stockage (Azure Blob, par exemple) est une nouvelle classe `IPageStore` et une ligne dans
  `SchoolServicesSetup`, sans toucher à `SubmissionService`.
- **Substitution de Liskov.** Chaque implémentation garde le contrat : mêmes erreurs, même annulation. Un faux de test doit
  pouvoir remplacer la vraie classe.
- **Interfaces étroites.** `ICurrentUser` n'expose que ce dont les services ont besoin, pas `HttpContext`.
- **Inversion des dépendances.** Les services reçoivent leurs dépendances par constructeur et ignorent HTTP. L'infrastructure
  se choisit seulement dans les classes `*Setup` et `Program.cs`.

**Pas d'abstraction sans besoin.** Créer une interface quand il existe deux implémentations, une frontière technique
(fichiers, IA, horloge) ou un contexte à isoler. Pas d'interface « une par service », ni de couche repository au-dessus
d'EF Core.

## Clean Code

- Des noms du métier : classe, élève, devoir, copie, page. Pas de `Manager`, `Helper` ni `Data`.
- Des méthodes courtes, à un seul niveau d'abstraction. Sortir tôt plutôt qu'imbriquer.
- Pas de valeur magique : une constante nommée, ou une option validée au démarrage.
- Les commentaires disent pourquoi, pas quoi. Supprimer le code mort au lieu de le commenter.
- Les refus destinés à l'utilisateur passent par `SchoolException` ; aucune exception avalée en silence.
- Un remaniement ne change pas le comportement ; le séparer des nouvelles fonctions.

## Style

- **Langue** : code, commentaires et commits en anglais ; textes affichés et documentation en français.
- **C#** : nullable activé, namespaces de fichier, constructeurs primaires, `record` pour les contrats, suffixe `Async`,
  `CancellationToken` transmis partout où l'API appelée l'accepte.
- **TypeScript** : deux espaces, guillemets simples, sans point-virgule, pas de `any`.
- **Interface** : réutiliser `components/` et les couleurs de `index.css`. Tout champ a un libellé, toute action est
  utilisable au clavier, et chaque écran est vérifié à la largeur d'un téléphone.
- Corriger un avertissement plutôt que le masquer. Sinon, le désactiver au plus près, avec la raison.

## Tests

- Toute règle nouvelle et tout bug corrigé ont un test. Pour un bug, écrire d'abord le test qui échoue.
- Toute nouvelle route a un test d'accès : sans session, et avec le compte d'un autre enseignant.
- Les tests C# n'ont besoin ni de SQL Server ni d'un service externe. Noms : `Sujet_Situation_Résultat`, en anglais.
- Les données de test sont fictives.

## Commits

Message court en anglais, à l'impératif. Compilation, lint et tests verts avant chaque commit. Travailler sur une branche,
pas directement sur `main`.
