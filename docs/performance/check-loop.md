# Boucle de vérification d'une application réelle, avant et après PB-149 à PB-163

## Summary in English

This report measures again, on a clone of Brenier Demo Location, a real application built on HardSlice, the three steps of the check loop that arbitrage 34 measured on 11/12/2026: the build after an edit, the check at the end of a turn that changed one module, and the full check. Before: the clone as it is, on `0.3.0-preview.6`. After: the same clone upgraded by `dotnet hardslice upgrade` to the packages of PB-149 to PB-164 (PB-164).

- **Method**: both clones measured alternately, run after run, on a 4-core VPS that other sessions loaded (load average 4 to 43). The CPU time, user and system, of the command and its children is the figure to compare, the wall time stretching with the load.
- **Build after an edit** (`dotnet hardslice check --build`, 5 runs each): median 9.66 s of CPU before, 7.75 s after, wall time 14.50 s to 11.07 s.
- **End of a turn that changed the module `Rentals`** (`dotnet hardslice hook claude Stop`, 2 runs each): the full check before, 518.8 s of CPU and 573.0 s of wall time, the targeted check after, on `Rentals`, `Dashboard` and `Reminders`, 150.2 s of CPU and 178.0 s of wall time: 3.5 times less CPU.
- **Full check** (`dotnet hardslice check`, 2 runs each): 659.0 s of CPU before, 376.6 s after (minus 43 %), wall time 410.4 s to 305.1 s, with 62 more test cases after the upgrade.
- **Verdict**: the series makes no step of the loop longer. The full check of the upgraded clone passes once its upgrade is resolved as described below.

Ce rapport mesure de nouveau, sur un clone de Brenier Demo Location, les trois étapes de la boucle de vérification que l'arbitrage 34 a mesurées le 11/12/2026 : le build après une édition, la vérification de fin d'un tour qui a changé un module, et la vérification complète. Avant : le clone tel quel, en `0.3.0-preview.6`. Après : le même clone mis à niveau vers les paquets de PB-149 à PB-164 (PB-164).

## Constat de départ

Mesure du 11/12/2026 (arbitrage 34), sur un clone de Brenier en `0.3.0-preview.6`, machine peu chargée, durée murale : build incrémental de 3 à 12 s après l'édition d'un fichier `.cs`, dont environ 5 s pour le document OpenAPI écrit au build, tests unitaires 6 s, tests d'architecture 9 s, tests d'intégration 240 s. La vérification de fin d'un tour qui change du C# était la vérification complète, plus de 4 min.

## Solutions mesurées

- **Avant** : un clone de Brenier au commit `e6980d9` (`0.3.0-preview.6`, 17 modules), hors de son dossier, construit une fois avant la mesure.
- **Après** : un second clone au même commit, mis à niveau vers les paquets de `scripts/pack-local.sh` (`0.3.0-preview.6.dev.1797018051`) par `dotnet tool update hardslice.tool --version <version>` puis `dotnet hardslice upgrade`, depuis un dossier dont le `nuget.config` sert `HardSlice.*` depuis le dossier des paquets et depuis NuGet.org. La mise à niveau réécrit 23 fichiers protégés, ajoute 10 fichiers, en met à jour 17, fusionne `hardslice.json`, laisse 10 conflits et 2 fichiers à fusionner sans génération enregistrée (`.github/copilot-instructions.md` et `.github/dependabot.yml`). La résolution, faite pour la mesure et non pour Brenier, que sa propre mise à niveau (PB-166) refera :
  - `Dockerfile`, `.dockerignore` et `docs/deploying.md` gardent ce que Brenier a écrit pour Railway, et `AGENTS.md` ses lignes, plus celle du template sur `hardslice.json`.
  - `Program.cs` prend les deux lignes de l'environnement `ApiDocument` et garde `builder.AddMonitoring()` après elles. `ApiDocumentServiceCollectionExtensions.cs` et `ApiDocumentTests.cs` prennent le côté du template, qui livre `TypeDatesAsStrings` et son test (entrée 13).
  - `AppFactory.cs` prend les deux côtés : le dossier de fichiers par instance de Brenier à côté des champs de l'hôte prêté, et sa suppression dans `DisposeAsync` pour une instance qui avait son propre hôte, puisqu'un hôte prêté garde le dossier de la fabrique qui l'a démarré, comme PB-149 l'a décrit.
  - `RecurringCommand.cs` et `RecurringCommandTests.cs` prennent le fichier du template entier : ce que Brenier y avait ajouté, le journal des cycles et `RecurringTask`, est ce que PB-161 livre (entrées 14 et 42). Les quatre classes du module `Scheduling` qui lisaient `IEnumerable<RecurringTask>` lisent `IRecurringTaskStatus.Tasks`, et `GetTasksTests` ajoute sa tâche de test par un `IRecurringTaskStatus` qui l'ajoute aux tâches enregistrées.
  - `ApiDocumentEnvironmentTests.cs`, ajouté par la mise à niveau, a échoué deux fois sur le clone, ce que PB-164 corrige dans le template (section suivante). Reste une adaptation propre à Brenier : son application journalise un avertissement de `StaticFileMiddleware` quand `src/Brenier/wwwroot`, que construit `web/`, manque, et sa copie du test l'écarte.

## Ce que la mise à niveau a montré

`ApiDocumentEnvironmentTests`, que PB-151 a ajouté au template, demandait le document OpenAPI par une requête HTTP anonyme et comptait toutes les routes sauf celles de la santé et du document. Sur le clone, il échouait d'abord avec 401 : la `FallbackPolicy` de Brenier, que `docs/rules/HS015.md` propose, refuse un appel sans session. Puis, le document lu, sur 74 routes pour 67 chemins : les pages, les replis et le tunnel du suivi des erreurs de Brenier disent `ExcludeFromDescription()`. Le build ne passe pas par HTTP : il lit le document dans les services de l'application. Le test fait de même, par `IOpenApiDocumentProvider`, et compte les routes qui ne disent pas `ExcludeFromDescription()`. Un cas sous une `FallbackPolicy` qui refuse tout appel, ajouté au test du template, échouait avant le correctif.

## Méthode

Les deux clones sont mesurés en alternance, exécution après exécution, pour que la charge pèse autant sur chacun. Le temps CPU, utilisateur et système, de la commande et de ses enfants (`/usr/bin/time -f '%e %U %S'`) est le chiffre à comparer : la machine, un VPS de 4 cœurs partagés, faisait tourner d'autres sessions (charge moyenne de 8 à 11 pendant les builds, de 16 à 43 pendant les vérifications), ce qui allonge la durée murale des deux côtés, inégalement d'une exécution à l'autre.

1. **Build après édition** : un commentaire ajouté à `src/Brenier/Features/Rentals/RentalsModule.cs`, puis `dotnet hardslice check --build`, comme le hook après l'édition d'un fichier `.cs`. Une chauffe, puis cinq builds par clone.
2. **Fin d'un tour qui a changé `Rentals`** : une première vérification complète par `dotnet hardslice hook claude Stop`, qui enregistre la vérification passée, puis, deux fois, un commentaire ajouté au même fichier et le même hook. Avant, `0.3.0-preview.6` lance la vérification complète. Après, la vérification ciblée de PB-150 : build, tests unitaires et d'architecture en entier, puis les tests d'intégration de `Rentals`, de ses lecteurs directs `Dashboard` et `Reminders`, et hors des modules.
3. **Vérification complète** : `dotnet hardslice check`, deux fois par clone.

## Résultats

Médianes des exécutions de chaque clone, en secondes.

| Étape | CPU avant | CPU après | Durée murale avant | Durée murale après |
|---|---:|---:|---:|---:|
| Build après édition, 5 exécutions | 9,66 | 7,75 | 14,50 | 11,07 |
| Fin d'un tour qui a changé `Rentals`, 2 exécutions | 518,8 | 150,2 | 573,0 | 178,0 |
| Vérification complète, 2 exécutions | 659,0 | 376,6 | 410,4 | 305,1 |

- **Build après édition** : 20 % de CPU en moins. Le build de `check --build` n'écrit plus le document OpenAPI (PB-151). Sous cette charge, les écarts entre exécutions d'un même clone dépassent l'écart entre les clones : PB-151 a mesuré sur une machine plus calme 7,08 s puis 4,58 s de durée murale pour le même changement.
- **Fin d'un tour** : 3,5 fois moins de CPU et 3,2 fois moins de durée murale. Les deux exécutions d'avant ont chacune vu échouer des cas sur la limite de 128 instances inotify de la machine, que des hôtes de `0.3.0-preview.6` atteignent avec le rechargement de leur configuration et que PB-149 a retiré : un cas qui échoue à son démarrage finit vite, donc ces durées sont un minimum.
- **Vérification complète** : 43 % de CPU en moins, avec 22 tests unitaires, 27 tests d'architecture et 13 tests d'intégration de plus après la mise à niveau. Les tests d'intégration en restent la plus grande part : de 5 min 31 s à 6 min 58 s avant, de 3 min 37 s à 5 min 17 s après, en durée murale sous la charge. PB-149 avait mesuré leur CPU seul sur Brenier, 610,5 s puis 302,2 s.

Aucune étape de la boucle ne s'allonge. Sur une machine de 4 cœurs libres, la durée murale suit le temps CPU : la vérification complète, 4 min le 11/12/2026, devrait passer vers 2 min 20 s, et la fin d'un tour qui change `Rentals` vers 1 min, une estimation que cette machine chargée ne permettait pas de vérifier.

## Mesures brutes

| Étape | Clone | Exécution | Durée murale (s) | CPU utilisateur (s) | CPU système (s) | Issue |
|---|---|---|---:|---:|---:|---|
| Build après édition | avant | 1 | 12,77 | 14,06 | 2,00 | passé |
| Build après édition | après | 1 | 15,22 | 6,71 | 1,04 | passé |
| Build après édition | avant | 2 | 18,85 | 8,40 | 1,26 | passé |
| Build après édition | après | 2 | 14,29 | 5,53 | 1,00 | passé |
| Build après édition | avant | 3 | 21,09 | 12,78 | 1,77 | passé |
| Build après édition | après | 3 | 11,07 | 5,85 | 0,91 | passé |
| Build après édition | avant | 4 | 12,78 | 4,60 | 0,86 | passé |
| Build après édition | après | 4 | 9,28 | 8,70 | 1,57 | passé |
| Build après édition | avant | 5 | 14,50 | 5,34 | 1,13 | passé |
| Build après édition | après | 5 | 10,69 | 11,12 | 1,77 | passé |
| Première fin de tour, vérification complète | avant | 1 | 411,84 | 587,67 | 46,76 | passé |
| Première fin de tour, vérification complète | après | 1 | 391,93 | 370,66 | 22,12 | passé |
| Fin d'un tour qui a changé `Rentals` | avant | 1 | 610,67 | 463,61 | 29,45 | échec, limite inotify |
| Fin d'un tour qui a changé `Rentals` | après | 1 | 224,18 | 146,09 | 12,44 | passé, ciblé |
| Fin d'un tour qui a changé `Rentals` | avant | 2 | 535,42 | 508,22 | 36,22 | échec, limite inotify |
| Fin d'un tour qui a changé `Rentals` | après | 2 | 131,91 | 131,27 | 10,67 | passé, ciblé |
| Vérification complète | avant | 1 | 449,15 | 584,05 | 43,87 | passé |
| Vérification complète | après | 1 | 368,72 | 377,47 | 20,36 | passé |
| Vérification complète | avant | 2 | 371,59 | 630,99 | 58,99 | passé |
| Vérification complète | après | 2 | 241,51 | 334,65 | 20,74 | passé |

Tests de la vérification complète : avant, 1 153 unitaires, 93 d'architecture et 734 d'intégration, après, 1 175, 120 et 747.
