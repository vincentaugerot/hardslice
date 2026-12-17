# Boucle de vérification d'une application réelle, avant et après PB-149 à PB-163, puis PB-172 à PB-176

## Summary in English

This report measures again, on a clone of Brenier Demo Location, a real application built on HardSlice, the three steps of the check loop that arbitrage 34 measured on 11/12/2026: the build after an edit, the check at the end of a turn that changed one module, and the full check. Before: the clone as it is, on `0.3.0-preview.6`. After: the same clone upgraded by `dotnet hardslice upgrade` to the packages of PB-149 to PB-164 (PB-164).

- **Method**: both clones measured alternately, run after run, on a 4-core VPS that other sessions loaded (load average 4 to 43). The CPU time, user and system, of the command and its children is the figure to compare, the wall time stretching with the load.
- **Build after an edit** (`dotnet hardslice check --build`, 5 runs each): median 9.66 s of CPU before, 7.75 s after, wall time 14.50 s to 11.07 s.
- **End of a turn that changed the module `Rentals`** (`dotnet hardslice hook claude Stop`, 2 runs each): the full check before, 518.8 s of CPU and 573.0 s of wall time, the targeted check after, on `Rentals`, `Dashboard` and `Reminders`, 150.2 s of CPU and 178.0 s of wall time: 3.5 times less CPU.
- **Full check** (`dotnet hardslice check`, 2 runs each): 659.0 s of CPU before, 376.6 s after (minus 43 %), wall time 410.4 s to 305.1 s, with 62 more test cases after the upgrade.
- **Verdict**: the series makes no step of the loop longer. The full check of the upgraded clone passes once its upgrade is resolved as described below.

### PB-172 to PB-174: an end of turn that repeats nothing and holds in 60 s

Measured on 17/12/2026 on two clones of the same application, `0.3.0-preview.7` against the packages of PB-172 to PB-174, whose end of turn is limited to 60 s by default (PB-175):

- **End of a turn after a check that passed**: 0.6 to 1.0 s, against 62 to 149 s before, when the hook ran the check again.
- **End of a turn that changed the module `Rentals`**: median 31.0 s against 67.5 s. **That changed `Shared/`**: median 28.4 s against 146.3 s.
- **The gain comes from the integration tests, which no longer run**: in the 26 ends of a turn measured or replayed after a change that builds and passes the other tests, none ran its integration tests to their end. What is left of the 60 s is about 30 s, and the integration tests outside every module, which go with every scope, take most of the 37 to 42 s that `Rentals` needs with them. `Rentals` and its readers alone take 17 to 22 s.
- **Without any check that passed before, as after an upgrade**: the tests start and are stopped at the limit at each end of a turn, 61.0 s in median, never measured, for no verdict.
- **Errors**: a rule, a compilation error, a unit test, an architecture test and a marker left are all refused at the end of the turn. The three integration errors replayed are accepted there, and found by the full check only. The version before refused all three.
- **Verdict**: one decision criterion out of four, a median of 60 s at most after a change of code, is missed by one second without a check that passed before, and met otherwise. On this application, the limit amounts to no integration test at the end of a turn.

### PB-176: the three levels of the end of a turn

Measured on 17/12/2026 on three clones of the same application, one per level, upgraded to the packages of PB-172 to PB-176 (PB-177):

- **End of a turn after a check that passed**: 0.6 to 1.8 s at every level.
- **`light`**: median 8.0 s after a change of `Rentals`, 10.4 s after a change of `Shared/`, 13.8 s at most.
- **`standard`**: median 50.2 s after a change of `Rentals`, whose integration tests and those of its readers reach a verdict again, 5 runs out of 5. Median 32.3 s after a change of `Shared/`, without any integration test. 60.2 s at most over 66 runs, errors included.
- **`standard` without any check that passed before**: median 56.7 s after a change of `Rentals` and 58.2 s after a change of `Shared/`. The first end of a turn reaches no verdict, the second or the third one does after a change of `Rentals`, never after a change of `Shared/`.
- **`strict`**: median 69.8 s after a change of `Rentals`, 137.4 s after a change of `Shared/`.
- **Errors**: a marker, a compilation error and a rule are refused at every level, a unit test and an architecture test at `standard` and `strict`. At `standard`, the integration error of `Rentals` and the one that only its reader `Dashboard` sees were refused 10 times out of 10 after a full check that passed. Without one, the first end of a turn let them through 7 times out of 8. An integration error of `Shared/` is found at `strict` only, and by the full check.
- **Verdict**: every decision criterion is met. One defect is left: tests stopped at the limit start again when a slow run, then a faster one, leave them a different time.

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

## PB-172 à PB-174 : une fin de tour qui ne refait rien et qui tient en 60 s

Mesuré le 17/12/2026 (PB-175), pour décider de la préversion qui les livrera. Les mesures valent pour une application, sur une machine.

### Solutions mesurées

- **Avant** : un clone de Brenier au commit `62196d1`, en `0.3.0-preview.7`, hors de son dépôt.
- **Après** : un second clone au même commit, mis à niveau par `dotnet tool update hardslice.tool` puis `dotnet hardslice upgrade` vers les paquets de `scripts/pack-local.sh` (`0.3.0-preview.7.dev.1797500897`). La mise à niveau réécrit 44 fichiers de HardSlice, met à jour 4 fichiers de l'application, fusionne `AGENTS.md`, ajoute `endOfTurn.maxSeconds: 60` à `hardslice.json` et laisse un conflit, dans `AppFactory.cs`, résolu en gardant les deux côtés. Deux fichiers de consignes sans génération enregistrée, `.github/copilot-instructions.md` et `GEMINI.md`, sont restés tels quels : aucune étape ne les lit.

### Méthode

La méthode est celle des mesures du 11/12/2026, avec quatre différences :

- Le CPU est celui d'un groupe de contrôle (`systemd-run --scope`) qui tient toute la campagne. Il compte aussi les nœuds MSBuild et le serveur de compilation, que `/usr/bin/time` ne voit pas. Le serveur de compilation est resté dans le groupe de la première campagne : dans les suivantes, le CPU du build est sous-estimé d'environ 15 s, et seule la durée murale se compare à la première. Les conteneurs PostgreSQL ne sont jamais comptés.
- La durée de chaque étape vient des processus `dotnet build` et `dotnet test` du groupe, relevés toutes les 100 ms.
- « Après un check passé » : `scripts/check.sh`, puis `dotnet hardslice hook claude Stop` sans rien changer.
- « À froid » : aucune vérification complète passée et aucune durée connue, l'état d'une solution juste après sa mise à niveau.

Chaque changement est un commentaire ajouté à `RentalsModule.cs` ou à `Shared/Http/AppOptions.cs`. La machine, un VPS de 4 cœurs partagés, portait une charge de 3 à 9, le plus souvent celle des mesures elles-mêmes. L'hyperviseur prenait 5 à 20 % du temps, et jusqu'à 34 %. Elle était peu chargée au regard du 11/12/2026, sans être libre.

### Résultats

Durée murale en secondes, médiane puis étendue. Le CPU est la médiane des exécutions de la première campagne.

| Étape | Avant | Après | CPU avant | CPU après |
|---|---:|---:|---:|---:|
| Fin de tour après un check passé, vérification complète refaite avant | 143,5 (138,4 à 148,6), 2 exécutions | 0,7 (0,6 à 1,0), 5 exécutions | 326,0 | 1,0 |
| La même, vérification ciblée refaite avant | 63,3 (61,8 à 64,9), 2 exécutions | 0,7, la même mesure | | |
| Fin de tour qui a changé `Rentals` | 67,5 (66,5 à 73,3), 3 exécutions | 31,0 (27,2 à 32,6), 6 exécutions | 138,3 | 62,6 |
| Fin de tour qui a changé `Shared/` | 146,3 (144,1 à 150,6), 3 exécutions | 28,4 (26,4 à 30,4), 6 exécutions | 353,4 | 56,7 |
| À froid, fin de tour qui a changé `Rentals` | non mesurée | 61,0 (60,9 à 61,4), 8 exécutions | | 121,9 |
| À froid, fin de tour qui a changé `Shared/` | non mesurée | 61,2 (61,0 à 61,2), 3 exécutions | | |
| `check --changed` de l'agent, `Rentals` changé | n'existe pas | 29,8 (29,5 à 30,4), 3 exécutions | | |
| Fin de tour juste après lui | n'existe pas | 0,6 (0,6 à 0,8), 3 exécutions | | |
| Vérification complète | 139,8 (134,5 à 144,5), 5 exécutions | 148,1 (142,6 à 170,4), 3 exécutions | 332,1 | 375,8 |

Une seconde fin de tour « après un check passé » d'avant a pris 0,7 s et n'est pas comptée : le hook lui-même avait déjà passé la vérification sur le même état. La vérification complète n'est pas plus rapide après, et l'écart mesuré, défavorable, reste dans la dispersion des exécutions.

### Ce qui pèse encore

Médiane de chaque étape, en secondes de durée murale, dans une fin de tour qui a changé `Rentals`.

| Étape | Avant | Après |
|---|---:|---:|
| Démarrage de l'outil, empreinte, état de Docker | 1,4 | 1,4 |
| Build avec les règles | 7,7 | 7,5 |
| Tests unitaires | 9,8 | 12,5 |
| Tests d'architecture | 9,3 | 9,5 |
| Tests d'intégration | 38,8 | aucun |

Le gain d'une fin de tour qui a changé du code vient donc tout entier des tests d'intégration qui ne tournent plus. **Sur les 26 fins de tour d'après dont le code compile et passe les autres tests, 12 à chaud, 11 à froid et 3 erreurs d'intégration rejouées, aucune n'a mené un test d'intégration à un verdict.** Sur cette application, l'option C de l'arbitrage 36 se comporte comme son option B.

La cause est dans la portée. Elle emporte toujours les tests hors de tout module, ceux de `Shared/`, de l'hôte et des paquets, et la réduction aux modules changés les garde. Trois exécutions de chaque portée, seules, sur les binaires du dernier build :

| Tests d'intégration | Cas | Durée murale |
|---|---:|---:|
| `Rentals` et hors de tout module, la plus petite portée que le plafond essaie | 207 | 40,4 (37,2 à 41,8) |
| `Rentals` et ses lecteurs `Dashboard` et `Reminders`, sans ceux hors module | 67 | 19,8 (17,5 à 22,4) |
| `Rentals` seul | 47 | 16,5 (15,0 à 18,8) |

Les étapes qui précèdent laissent une trentaine de secondes : la première portée n'y tient pas, les deux autres y tiendraient.

**À froid, la fin de tour prend le plafond entier pour rien.** Les tests démarrent faute de mesure, sont arrêtés, et un passage arrêté ne mesure rien : la fin suivante recommence, 5 fois sur 5. Seule une vérification complète passée en local en fait sortir. Or les consignes générées demandent à l'agent de ne pas la lancer, et Brenier n'a pas activé le hook pre-commit. C'est donc son état ordinaire après une mise à niveau. L'arrêt s'ajoute au plafond : 60,9 à 61,4 s.

### Les erreurs rejouées

Une erreur de chaque sorte de l'arbitrage 36, point 2, plus une violation de règle et deux erreurs de structure. « En fin de tour » : le hook refuse la fin. La limite inotify, une panne de la machine, n'est pas rejouée.

| Erreur | Avant | Après | Durée après (s) |
|---|---|---|---:|
| Marqueur `TODO(hardslice):` laissé | non rejouée | en fin de tour | 33,9 |
| Erreur de compilation | non rejouée | en fin de tour | 7,6 |
| Violation de règle, HS010 | non rejouée | en fin de tour | 6,7 |
| Test unitaire, format du numéro de location | non rejouée | en fin de tour | 17,8 |
| Test d'architecture, slice sans test, HS014 et HS018 | non rejouée | en fin de tour | 33,7 |
| `Shared/` qui dépend d'un module | non rejouée | en fin de tour, par un test unitaire de Brenier avant ceux d'architecture | 23,1 |
| Test d'intégration du module changé, 404 devenu 204 | en fin de tour | **vérification complète seulement** | 30,5 |
| Test d'intégration d'un lecteur, `Fleet` faux vu par `Dashboard` | en fin de tour, en 69,3 s | **vérification complète seulement** | 40,1 |
| Test d'intégration de `Shared/`, en-tête de sécurité faux | en fin de tour | **vérification complète seulement** | 29,3 |

La vérification complète, `scripts/check.sh` ici et la CI dans l'application, refuse les trois dernières. Dans chacun de ces cas, le message du hook dit que les tests d'intégration n'ont pas tourné. Deux essais ont été refaits, parce que le changement n'était pas une erreur : supprimer les seuls tests d'intégration d'une slice laisse ceux de son validateur, qui suffisent à HS014 et HS018, et un premier changement de `Fleet` ne faisait échouer aucun test, même dans la vérification complète.

### Critères de décision

| Critère de PB-175 | Mesure | Verdict |
|---|---|---|
| Fin de tour après un check passé : 5 s au plus | 1,0 s au plus | tenu |
| Fin de tour qui a changé du code : 60 s au plus en médiane | 28,4 et 31,0 s après une vérification complète passée, 61,0 et 61,2 s à froid | **manqué à froid, d'une seconde** |
| La même : 90 s au plus dans tous les cas | 61,4 s au plus | tenu |
| Aucune erreur de règle, de compilation, de test unitaire ou d'architecture n'échappe à la fin de tour | 6 sur 6 refusées, marqueur compris | tenu |

Un critère manque, donc la préversion ne part pas en l'état. La seconde manquée compte moins que ce que les critères ne demandaient pas : l'option C devait garder les tests d'intégration qui tiennent dans le plafond, et sur Brenier aucun n'y tient.

### Suites possibles

1. **Laisser d'abord les tests hors de tout module, recommandée.** Quand la portée dépasse le plafond, garder les modules changés et leurs lecteurs, et reporter à la CI les tests hors module avant de renoncer aux autres. D'après les mesures ci-dessus, une fin de tour qui a changé `Rentals` prendrait environ 50 s et verrait les erreurs du module et du lecteur. Celle de `Shared/` resterait à la CI. C'est une somme de médianes, pas une mesure. La même suite doit aussi sortir de l'état à froid, par exemple en ne relançant pas des tests déjà arrêtés dans le même temps, et retirer du plafond la seconde que prend l'arrêt.
2. **Relever le plafond de Brenier à 90 s**, sans rien changer au code. D'après les fins de tour d'avant, celles qui changent `Rentals` prendraient de 62 à 73 s avec tous les tests de la portée. La médiane dépasserait alors 60 s.
3. **L'option B de l'arbitrage 36**, aucun test d'intégration en fin de tour. C'est déjà ce que Brenier obtient, et `endOfTurn.maxSeconds: 0` le donne sans les 30 s perdues à froid. 8 des 20 refus de l'arbitrage 36 passeraient en CI.

### Mesures brutes

Durées en secondes. La campagne 2 ne tient que les erreurs rejouées, dont la durée est plus haut. « Vol » est la part du temps prise par l'hyperviseur, en pour cent.

| Étape | Clone | Campagne | Durée murale | CPU | Build | Unitaires | Architecture | Intégration | Charge au départ | Vol |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| À froid, `Rentals` changé | après | 1 | 61,4 | 126,6 | 10,7 | 11,5 | 11,1 | 25,7 | 9,0 | 17,1 |
| À froid, `Rentals` changé | après | 1 | 61,3 | 120,8 | 7,5 | 9,4 | 9,2 | 33,2 | 6,0 | 11,7 |
| À froid, `Rentals` changé | après | 1 | 61,0 | 121,9 | 8,0 | 10,1 | 9,7 | 30,9 | 4,8 | 13,7 |
| Vérification complète | avant | 1 | 139,8 | 327,0 | 3,3 | 9,7 | 9,3 | 116,0 | 5,2 | 12,2 |
| Fin de tour après un check passé | avant | 1 | 138,4 | 326,0 | 2,9 | 11,8 | 9,9 | 112,2 | 7,9 | 12,8 |
| Vérification complète | après | 1 | 170,4 | 403,5 | 8,2 | 9,5 | 9,8 | 140,9 | 7,2 | 21,6 |
| Fin de tour après un check passé | après | 1 | 1,0 | 1,5 |  |  |  |  | 6,8 | 34,3 |
| Fin de tour, `Rentals` changé | avant | 1 | 73,3 | 152,4 | 10,5 | 12,0 | 9,1 | 38,8 | 6,8 | 15,8 |
| Fin de tour, `Rentals` changé | après | 1 | 28,4 | 55,1 | 7,8 | 9,9 | 9,3 |  | 5,6 | 6,0 |
| Fin de tour, `Shared/` changé | avant | 1 | 146,3 | 353,4 | 9,2 | 11,6 | 10,3 | 113,7 | 5,2 | 15,2 |
| Fin de tour, `Shared/` changé | après | 1 | 30,4 | 61,3 | 9,9 | 9,5 | 9,5 |  | 6,3 | 6,9 |
| Fin de tour après un check passé | après | 1 | 0,7 | 1,0 |  |  |  |  | 5,7 | 15,2 |
| Fin de tour, `Rentals` changé | avant | 1 | 67,5 | 136,0 | 7,7 | 9,4 | 13,1 | 35,9 | 5,7 | 13,1 |
| Fin de tour, `Rentals` changé | après | 1 | 31,1 | 64,2 | 7,2 | 12,5 | 10,0 |  | 5,1 | 14,2 |
| Fin de tour, `Shared/` changé | avant | 1 | 144,1 | 339,9 | 8,1 | 8,9 | 9,0 | 116,5 | 4,7 | 13,3 |
| Fin de tour, `Shared/` changé | après | 1 | 30,4 | 62,1 | 7,8 | 11,3 | 9,7 |  | 7,2 | 11,5 |
| Fin de tour après un check passé | après | 1 | 0,6 | 0,9 |  |  |  |  | 5,4 | 8,7 |
| Fin de tour, `Rentals` changé | avant | 1 | 66,5 | 138,3 | 6,9 | 9,8 | 9,3 | 39,0 | 5,4 | 11,1 |
| Fin de tour, `Rentals` changé | après | 1 | 27,2 | 55,4 | 7,5 | 9,4 | 8,8 |  | 4,2 | 5,5 |
| Fin de tour, `Shared/` changé | avant | 1 | 150,6 | 363,4 | 6,9 | 11,8 | 9,4 | 121,0 | 3,2 | 18,7 |
| Fin de tour, `Shared/` changé | après | 1 | 29,8 | 59,9 | 8,1 | 10,3 | 9,8 |  | 7,3 | 10,4 |
| Fin de tour après un check passé | après | 1 | 0,7 | 1,0 |  |  |  |  | 5,9 | 12,6 |
| Fin de tour, `Rentals` changé | après | 1 | 32,6 | 65,5 | 7,5 | 13,1 | 10,3 |  | 5,9 | 16,4 |
| Fin de tour, `Shared/` changé | après | 1 | 27,1 | 53,6 | 7,2 | 9,3 | 8,9 |  | 6,0 | 6,4 |
| Fin de tour, `Rentals` changé | après | 1 | 32,3 | 61,3 | 8,8 | 12,5 | 9,4 |  | 5,1 | 13,5 |
| Fin de tour, `Shared/` changé | après | 1 | 26,6 | 52,7 | 7,1 | 9,2 | 9,1 |  | 5,4 | 4,7 |
| Fin de tour, `Rentals` changé | après | 1 | 30,9 | 64,0 | 6,9 | 13,1 | 9,6 |  | 4,2 | 15,2 |
| Fin de tour, `Shared/` changé | après | 1 | 26,4 | 53,4 | 6,7 | 9,2 | 9,3 |  | 3,8 | 5,0 |
| Vérification complète | avant | 1 | 144,5 | 337,2 | 2,8 | 9,2 | 11,2 | 119,8 | 3,3 | 16,4 |
| Fin de tour après un check passé | avant | 1 | 0,7 | 1,0 |  |  |  |  | 7,0 | 15,3 |
| Vérification complète | après | 1 | 142,6 | 348,0 | 8,0 | 9,5 | 9,2 | 113,8 | 7,0 | 13,3 |
| Fin de tour après un check passé | après | 1 | 0,7 | 1,0 |  |  |  |  | 6,1 | 10,7 |
| `check --changed`, `Rentals` changé | après | 3 | 29,5 | 44,1 | 7,4 | 10,6 | 9,6 |  | 5,5 | 7,5 |
| Fin de tour après `check --changed` | après | 3 | 0,6 | 0,9 |  |  |  |  | 4,2 | 9,4 |
| Vérification complète | avant | 3 | 138,3 | 314,0 | 7,7 | 11,8 | 9,7 | 107,7 | 4,2 | 12,4 |
| Fin de tour après un check passé | avant | 3 | 148,6 | 349,3 | 3,1 | 9,8 | 9,4 | 124,8 | 6,1 | 18,8 |
| `check --changed`, `Rentals` changé | après | 3 | 30,4 | 46,7 | 7,9 | 10,0 | 10,6 |  | 5,8 | 11,3 |
| Fin de tour après `check --changed` | après | 3 | 0,8 | 1,3 |  |  |  |  | 4,9 | 21,7 |
| Vérification complète | avant | 3 | 134,5 | 313,5 | 7,2 | 9,0 | 8,7 | 107,9 | 4,9 | 9,2 |
| Fin de tour après un check passé | avant | 3 | 64,9 | 127,8 | 2,9 | 9,5 | 9,0 | 42,0 | 6,0 | 13,6 |
| `check --changed`, `Rentals` changé | après | 3 | 29,8 | 47,2 | 7,5 | 10,5 | 10,1 |  | 4,1 | 10,8 |
| Fin de tour après `check --changed` | après | 3 | 0,6 | 0,9 |  |  |  |  | 3,7 | 8,8 |
| Tests : `Rentals` et hors module | après | 3 | 41,8 | 76,7 |  |  |  | 41,7 | 3,7 | 15,7 |
| Tests : `Rentals` | après | 3 | 16,5 | 20,9 |  |  |  | 16,4 | 4,4 | 13,8 |
| Tests : `Rentals` et lecteurs | après | 3 | 22,4 | 32,2 |  |  |  | 22,4 | 4,4 | 23,6 |
| Tests : `Rentals` et hors module | après | 3 | 37,2 | 70,7 |  |  |  | 37,2 | 4,1 | 10,0 |
| Tests : `Rentals` | après | 3 | 18,8 | 23,7 |  |  |  | 18,8 | 3,9 | 20,3 |
| Tests : `Rentals` et lecteurs | après | 3 | 19,8 | 28,2 |  |  |  | 19,8 | 4,4 | 11,9 |
| Tests : `Rentals` et hors module | après | 3 | 40,4 | 78,0 |  |  |  | 40,4 | 4,2 | 13,3 |
| Tests : `Rentals` | après | 3 | 15,0 | 19,1 |  |  |  | 15,0 | 4,0 | 8,0 |
| Tests : `Rentals` et lecteurs | après | 3 | 17,5 | 24,9 |  |  |  | 17,5 | 3,4 | 5,0 |
| À froid, `Rentals` changé, seconde série | après | 3 | 61,0 | 110,3 | 7,0 | 11,3 | 11,7 | 29,5 | 2,9 | 11,5 |
| À froid, `Rentals` changé, seconde série | après | 3 | 60,9 | 109,6 | 7,4 | 12,4 | 10,1 | 29,4 | 4,4 | 13,5 |
| À froid, `Rentals` changé, seconde série | après | 3 | 60,9 | 109,1 | 7,0 | 11,2 | 9,9 | 31,3 | 4,2 | 8,4 |
| À froid, `Rentals` changé, seconde série | après | 3 | 60,9 | 108,6 | 6,7 | 13,3 | 9,4 | 30,1 | 3,3 | 8,4 |
| À froid, `Rentals` changé, seconde série | après | 3 | 60,9 | 112,0 | 7,6 | 12,6 | 9,3 | 30,0 | 3,6 | 8,6 |
| À froid, `Shared/` changé | après | 3 | 61,2 | 95,5 | 6,9 | 24,0 | 15,2 | 13,3 | 4,2 | 31,6 |
| À froid, `Shared/` changé | après | 3 | 61,2 | 105,2 | 9,4 | 14,3 | 10,2 | 25,4 | 3,8 | 16,5 |
| À froid, `Shared/` changé | après | 3 | 61,0 | 107,0 | 13,6 | 10,4 | 10,0 | 25,1 | 4,3 | 13,2 |
| Vérification complète | après | 4 | 148,1 | 323,6 | 13,5 | 10,5 | 9,8 | 112,6 | 3,2 | 14,9 |
| Vérification complète | avant | 4 | 141,6 | 320,1 | 8,3 | 9,4 | 9,4 | 112,9 | 5,2 | 11,8 |
| Fin de tour après un check passé | avant | 4 | 61,8 | 121,2 | 3,1 | 9,3 | 11,0 | 36,9 | 6,2 | 11,1 |

Tests de la vérification complète : avant, 1 208 unitaires, 120 d'architecture et 758 d'intégration, après, 1 208, 128 et 763.

## PB-176 : les trois niveaux de la fin de tour

Mesuré le 17/12/2026 (PB-177), pour décider de la préversion qui livrera PB-172 à PB-176. Les mesures valent pour une application, sur une machine.

### Solutions mesurées

Un clone neuf de Brenier, au même commit `62196d1` que pour PB-175, hors de son dépôt, mis à niveau vers les paquets de `scripts/pack-local.sh` construits sur le commit `27ba252` (`0.3.0-preview.7.dev.1797525146`). La mise à niveau réécrit 44 fichiers de HardSlice, en met à jour 4 de l'application, fusionne `AGENTS.md`, ajoute `"level": "standard"` à `hardslice.json` et laisse le même conflit que pour PB-175, dans `AppFactory.cs`, résolu de la même façon. Trois clones en sont tirés, un par niveau, qui ne diffèrent que par `endOfTurn.level`.

### Méthode

La méthode est celle de PB-175 : le même changement, un commentaire ajouté à `RentalsModule.cs` ou à `Shared/Http/AppOptions.cs`, le hook `dotnet hardslice hook claude Stop`, le CPU d'un groupe de contrôle et la durée de chaque étape. Ce qui change :

- Les trois niveaux sont mesurés en alternance. Chaque campagne a son propre serveur de compilation, démarré dans son groupe par un build de chauffe qui n'est pas compté : le CPU du build est donc compris partout.
- « À froid » : un dossier d'état vide à chaque série, puis des fins de tour successives, chacune après une nouvelle modification. En `strict`, la première passe la vérification complète, donc seule la première est à froid.
- Chaque erreur est rejouée depuis l'état qui suit une vérification complète passée. Une erreur acceptée en fin de tour est suivie de `scripts/check.sh`, qui dit si la vérification complète la voit.
- Une erreur s'ajoute à celles de PB-175 : un changement de `Rentals` que seul un test de son lecteur `Dashboard` voit. Le lecteur rejoué par PB-175 était celui de `Fleet`, alors que le critère porte sur `Rentals`.

La machine, le même VPS de 4 cœurs partagés, portait une charge de 3 à 9 pendant la première campagne. D'autres sessions l'ont portée jusqu'à 12 de 17 h 20 à 17 h 45, à la fin de la deuxième et au début de la troisième. L'hyperviseur prenait 10 à 14 % du temps en médiane, et jusqu'à 31 % sur une mesure de plus de 2 s.

### Résultats

Durée murale en secondes, médiane puis étendue.

| Étape | `light` | `standard` | `strict` |
|---|---:|---:|---:|
| Fin de tour après un check passé | 0,6 (0,6 à 0,6), 3 exécutions | 0,6 (0,6 à 0,7), 3 exécutions | 0,6 (0,6 à 0,6), 3 exécutions |
| Fin de tour qui a changé `Rentals` | 8,0 (7,7 à 8,9), 5 exécutions | 50,2 (46,2 à 56,4), 5 exécutions | 69,8 (65,9 à 107,5), 5 exécutions |
| Fin de tour qui a changé `Shared/` | 10,4 (8,8 à 12,8), 5 exécutions | 32,3 (28,0 à 39,9), 5 exécutions | 137,4 (137,1 à 140,0), 3 exécutions |
| Fin de tour suivante, sans changement | 0,6 (0,6 à 0,7), 4 exécutions | 0,6 (0,6 à 1,8), 4 exécutions | 0,6 (0,6 à 0,6), 4 exécutions |
| À froid, `Rentals` changé | 9,0 (8,8 à 10,0), 3 exécutions | 56,7 (46,8 à 59,9), 12 exécutions | 194,4 (184,6 à 204,2), 2 exécutions |
| À froid, `Shared/` changé | 11,6 (10,4 à 13,8), 3 exécutions | 58,2 (31,1 à 58,3), 6 exécutions | 182,5 (178,6 à 186,5), 2 exécutions |

En CPU, une fin de tour qui a changé `Rentals` prend 19,6 s en `light`, 88,6 s en `standard` et 151,5 s en `strict`, en médiane. En `standard`, `check --changed` de l'agent prend 52,5 et 55,5 s, et la fin de tour juste après lui 0,6 et 0,7 s. Les exécutions à froid de `strict` datent du moment où la machine était la plus chargée.

Médiane de chaque étape d'une fin de tour qui a changé `Rentals`, en secondes :

| Étape | `light` | `standard` | `strict` |
|---|---:|---:|---:|
| Démarrage de l'outil, empreinte, état de Docker | 0,9 | 1,7 | 1,7 |
| Build avec les règles | 7,2 | 7,7 | 7,4 |
| Tests unitaires | aucun | 10,2 | 9,6 |
| Tests d'architecture | aucun | 10,3 | 10,7 |
| Tests d'intégration | aucun | 19,3 | 42,1 |

### Ce que `standard` mène à un verdict

- **`Rentals` changé, après une vérification complète passée** : les tests d'intégration de `Rentals` et de ses lecteurs `Dashboard` et `Reminders` arrivent au bout 5 fois sur 5, et 2 fois sur 2 par `check --changed`. PB-175 n'en avait mené aucun au bout. Les tests hors de tout module sont laissés à la CI, et le message le dit.
- **`Shared/` changé** : aucun test d'intégration, ni à chaud ni à froid. Tous les modules, même sans les tests hors de tout module, prennent plus que la vingtaine de secondes qui reste.
- **`Rentals` et `Shared/` changés dans le même tour** : un premier passage arrêté au plafond, en 58,3 s, puis un second réduit à `Rentals`, sans ses lecteurs, en 51,4 s.
- **À froid, `Rentals` changé** : sur 12 fins de tour en 3 séries, 5 mènent les tests de `Rentals` et de ses lecteurs au bout, 6 sont arrêtées au plafond et 1 n'en lance aucun. La première fin n'aboutit jamais, comme PB-176 l'annonce. Le premier verdict vient à la deuxième fin dans deux séries, à la troisième dans l'autre. Deux séries ont ensuite perdu ce verdict sur une fin plus lente, l'une d'elles avec une charge de 6 à 12.
- **À froid, `Shared/` changé** : 5 fins de tour sur 6 ont lancé puis arrêté les tests, 17 à 27 s pour rien.

**La marge est mince.** Les tests de `Rentals` et de ses lecteurs prennent 17 à 25 s, et les étapes d'avant en laissent 20 à 30. Sur une machine plus lente ou plus chargée, la même fin de tour n'a plus de verdict. Elle le dit, et la CI garde ces tests.

**Un défaut trouvé, non corrigé ici.** Des tests arrêtés au plafond ne devaient pas repartir dans un temps égal ou plus court. Dans la seconde série à froid de `Shared/`, ils ont été arrêtés après 23 s, puis après 17 s, puis sont repartis pour 22 s. `TestDurations.KeepStopped` remplace le temps retenu par le dernier, même plus court : la fin suivante, qui a un peu plus de temps, repart de zéro. Le coût est d'une vingtaine de secondes par fin concernée, dans le plafond. Garder le plus long des deux temps suffirait.

### Les erreurs rejouées

« Fin de tour » : le hook refuse la fin, avec la durée en secondes. « Vérification complète » : le hook l'accepte en disant ce qui n'a pas tourné, et `scripts/check.sh` la refuse, comme la CI.

| Erreur | `light` | `standard` | `strict` |
|---|---|---|---|
| Marqueur `TODO(hardslice):` laissé | fin de tour, 10,7 | fin de tour, 54,5 | fin de tour, 72,8 |
| Erreur de compilation | fin de tour, 6,2 | fin de tour, 7,0 | fin de tour, 6,7 |
| Violation de règle, HS010 | fin de tour, 6,1 | fin de tour, 6,8 | fin de tour, 9,8 |
| Test unitaire, format du numéro de location | vérification complète | fin de tour, 19,1 | fin de tour, 28,0 |
| Test d'architecture, slice sans test, HS014 et HS018 | vérification complète | fin de tour, 36,0 | fin de tour, 33,8 |
| `Shared/` qui dépend d'un module | vérification complète | fin de tour, 25,0 | fin de tour, 24,0 |
| Test d'intégration de `Rentals`, 404 devenu 204 | vérification complète | fin de tour, 5 sur 5, 46,5 à 58,1 | fin de tour, 77,1 |
| Test d'intégration d'un lecteur de `Rentals`, retards faux vus par `Dashboard` | vérification complète | fin de tour, 5 sur 5, 48,1 à 53,5 | fin de tour, 67,9 |
| Test d'intégration d'un lecteur de `Fleet`, vu par `Dashboard` | vérification complète | fin de tour, 58,0 | fin de tour, 80,8 |
| Test d'intégration de `Shared/`, en-tête de sécurité faux | vérification complète | **vérification complète** | fin de tour, 146,9 |

Deux des 11 refus d'intégration en `standard`, l'un pour `Rentals` et l'autre pour `Fleet`, viennent d'un test échoué juste avant l'arrêt au plafond. `Shared/` qui dépend d'un module est refusé par un test unitaire de Brenier, avant les tests d'architecture.

**À froid, en `standard`**, les deux erreurs de `Rentals` ont été rejouées en 4 séries chacune, jusqu'au refus :

| Erreur | Fin 1 | Fin 2 | Fin 3 |
|---|---|---|---|
| Test d'intégration de `Rentals` | refusée 1 fois sur 4 | refusée 1 fois sur 3 | refusée 1 fois sur 1, une série arrêtée après sa fin 2 |
| Test d'intégration d'un lecteur de `Rentals` | refusée 0 fois sur 4 | refusée 4 fois sur 4 | |

Une erreur d'intégration passe donc le plus souvent la première fin de tour qui suit une mise à niveau, et parfois la deuxième. Une vérification complète passée une fois après la mise à niveau, que `CHANGELOG.md` demande, l'évite.

### Critères de décision

| Critère de PB-177 | Mesure | Verdict |
|---|---|---|
| Fin de tour après un check passé : 5 s au plus, à tous les niveaux | 1,8 s au plus, 23 fins de tour sans changement | tenu |
| `light` : 15 s au plus en médiane | 8,0 et 10,4 s, à froid 9,0 et 11,6 s | tenu |
| `standard` : 60 s au plus en médiane, à froid compris | 50,2 et 32,3 s, à froid 56,7 et 58,2 s | tenu |
| `standard` : 90 s au plus dans tous les cas | 60,2 s au plus sur 66 fins de tour et `check --changed`, erreurs comprises | tenu |
| `standard`, `Rentals` changé : l'erreur du module et celle de son lecteur refusent la fin | 10 sur 10 après une vérification complète passée. À froid, 1 sur 8 à la première fin | tenu, sauf à froid, ce que le critère ne précisait pas |
| Aucune erreur de règle, de compilation ou de marqueur n'échappe à la fin de tour, à chaque niveau | 9 sur 9 refusées | tenu |
| En `standard` et en `strict`, aucune erreur de test unitaire ou d'architecture non plus | 6 sur 6 refusées | tenu |

Aucun critère chiffré ne manque. La première fin de tour à froid reste sans verdict d'intégration par construction (PB-176) : le mainteneur dit si cela lui suffit pour la préversion.

### Mesures brutes

Durées en secondes. Campagnes : 1 à chaud, 2 à froid, 3 erreurs, 4 erreurs d'intégration répétées en `standard`. « Refusé » : le hook refuse la fin, ou la vérification échoue. « Vol » est la part du temps prise par l'hyperviseur, en pour cent.

| Étape | Niveau | Campagne | Durée murale | CPU | Build | Unitaires | Architecture | Intégration | Refusé | Charge au départ | Vol |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|---:|---:|
| Vérification complète | `light` | 1 | 160,4 | 367,6 | 3,8 | 11,6 | 10,3 | 129,3 |  | 8,6 | 14,0 |
| Fin de tour après un check passé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,6 | 5,2 |
| Fin de tour après un check passé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,6 | 8,1 |
| Fin de tour après un check passé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,6 | 5,2 |
| Vérification complète | `standard` | 1 | 133,9 | 309,4 | 3,5 | 11,0 | 13,3 | 103,6 |  | 5,5 | 11,3 |
| Fin de tour après un check passé | `standard` | 1 | 0,6 | 0,8 |  |  |  |  |  | 6,7 | 8,8 |
| Fin de tour après un check passé | `standard` | 1 | 0,6 | 0,8 |  |  |  |  |  | 6,2 | 4,0 |
| Fin de tour après un check passé | `standard` | 1 | 0,7 | 1,1 |  |  |  |  |  | 6,2 | 11,4 |
| Vérification complète | `strict` | 1 | 138,2 | 324,1 | 4,1 | 10,0 | 9,1 | 110,7 |  | 6,2 | 10,9 |
| Fin de tour après un check passé | `strict` | 1 | 0,6 | 0,9 |  |  |  |  |  | 7,2 | 12,0 |
| Fin de tour après un check passé | `strict` | 1 | 0,6 | 0,9 |  |  |  |  |  | 6,8 | 8,7 |
| Fin de tour après un check passé | `strict` | 1 | 0,6 | 0,9 |  |  |  |  |  | 6,8 | 3,3 |
| Fin de tour, `Rentals` changé | `standard` | 1 | 51,1 | 92,0 | 8,3 | 9,7 | 9,4 | 21,8 |  | 6,8 | 12,0 |
| Fin de tour suivante, rien de changé | `standard` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,0 | 9,8 |
| Fin de tour, `Rentals` changé | `light` | 1 | 8,9 | 21,9 | 8,0 |  |  |  |  | 5,0 | 8,4 |
| Fin de tour suivante, rien de changé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 4,5 | 8,8 |
| Fin de tour, `Rentals` changé | `strict` | 1 | 69,8 | 151,5 | 9,1 | 9,3 | 8,8 | 41,0 |  | 4,5 | 11,8 |
| Fin de tour suivante, rien de changé | `strict` | 1 | 0,6 | 0,8 |  |  |  |  |  | 5,0 | 3,3 |
| Fin de tour, `Shared/` changé | `standard` | 1 | 28,0 | 57,5 | 7,5 | 10,1 | 9,1 |  |  | 5,0 | 4,5 |
| Fin de tour suivante, rien de changé | `standard` | 1 | 1,8 | 2,8 |  |  |  |  |  | 5,1 | 46,6 |
| Fin de tour, `Shared/` changé | `light` | 1 | 10,1 | 23,9 | 8,1 |  |  |  |  | 5,1 | 15,6 |
| Fin de tour suivante, rien de changé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,2 | 6,0 |
| Fin de tour, `Shared/` changé | `strict` | 1 | 137,1 | 324,9 | 7,1 | 9,7 | 9,1 | 109,8 |  | 5,2 | 8,8 |
| Fin de tour suivante, rien de changé | `strict` | 1 | 0,6 | 0,8 |  |  |  |  |  | 7,0 | 2,0 |
| Fin de tour, `Rentals` changé | `standard` | 1 | 46,2 | 77,7 | 6,5 | 9,6 | 9,3 | 19,3 |  | 7,0 | 6,2 |
| Fin de tour suivante, rien de changé | `standard` | 1 | 0,6 | 0,9 |  |  |  |  |  | 5,4 | 6,4 |
| Fin de tour, `Rentals` changé | `light` | 1 | 8,0 | 19,6 | 7,2 |  |  |  |  | 5,4 | 5,0 |
| Fin de tour suivante, rien de changé | `light` | 1 | 0,6 | 0,9 |  |  |  |  |  | 4,7 | 5,6 |
| Fin de tour, `Rentals` changé | `strict` | 1 | 69,5 | 136,9 | 7,1 | 9,2 | 9,3 | 42,1 |  | 4,7 | 12,7 |
| Fin de tour suivante, rien de changé | `strict` | 1 | 0,6 | 0,9 |  |  |  |  |  | 4,7 | 10,5 |
| Fin de tour, `Shared/` changé | `standard` | 1 | 30,9 | 62,2 | 7,3 | 9,9 | 12,2 |  |  | 4,7 | 12,4 |
| Fin de tour suivante, rien de changé | `standard` | 1 | 0,6 | 0,9 |  |  |  |  |  | 4,2 | 7,2 |
| Fin de tour, `Shared/` changé | `light` | 1 | 10,5 | 26,0 | 9,7 |  |  |  |  | 4,2 | 9,9 |
| Fin de tour suivante, rien de changé | `light` | 1 | 0,7 | 1,6 |  |  |  |  |  | 4,5 | 9,7 |
| Fin de tour, `Shared/` changé | `strict` | 1 | 140,0 | 336,5 | 7,7 | 9,7 | 9,3 | 111,5 |  | 4,5 | 10,2 |
| Fin de tour suivante, rien de changé | `strict` | 1 | 0,6 | 0,8 |  |  |  |  |  | 6,9 | 4,9 |
| Fin de tour, `Rentals` changé | `standard` | 1 | 48,4 | 87,5 | 7,7 | 10,2 | 11,5 | 17,4 |  | 6,9 | 8,2 |
| Fin de tour, `Rentals` changé | `light` | 1 | 7,7 | 19,0 | 6,8 |  |  |  |  | 5,6 | 3,4 |
| Fin de tour, `Rentals` changé | `strict` | 1 | 65,9 | 136,2 | 7,4 | 9,6 | 12,4 | 34,9 |  | 5,4 | 10,4 |
| Fin de tour, `Shared/` changé | `standard` | 1 | 32,3 | 61,4 | 7,1 | 13,4 | 10,4 |  |  | 4,3 | 18,0 |
| Fin de tour, `Shared/` changé | `light` | 1 | 8,8 | 20,8 | 7,8 |  |  |  |  | 4,1 | 11,0 |
| Fin de tour, `Shared/` changé | `strict` | 1 | 137,4 | 326,7 | 7,0 | 9,9 | 9,3 | 109,7 |  | 4,7 | 10,5 |
| Fin de tour, `Rentals` changé | `standard` | 1 | 50,2 | 88,6 | 7,7 | 10,2 | 11,6 | 18,9 |  | 6,9 | 11,3 |
| Fin de tour, `Rentals` changé | `light` | 1 | 7,7 | 18,6 | 6,8 |  |  |  |  | 4,9 | 4,7 |
| Fin de tour, `Rentals` changé | `strict` | 1 | 107,5 | 211,0 | 7,6 | 12,5 | 21,9 | 63,3 |  | 6,0 | 31,4 |
| Fin de tour, `Shared/` changé | `standard` | 1 | 38,6 | 75,3 | 9,7 | 14,8 | 12,0 |  |  | 5,6 | 29,1 |
| Fin de tour, `Shared/` changé | `light` | 1 | 12,8 | 28,5 | 10,7 |  |  |  |  | 7,1 | 25,9 |
| Fin de tour, `Rentals` changé | `standard` | 1 | 56,4 | 103,0 | 8,7 | 10,7 | 10,3 | 24,7 |  | 6,9 | 20,1 |
| Fin de tour, `Rentals` changé | `light` | 1 | 8,7 | 20,7 | 7,7 |  |  |  |  | 7,4 | 10,4 |
| Fin de tour, `Rentals` changé | `strict` | 1 | 81,2 | 160,7 | 7,0 | 11,6 | 10,7 | 50,2 |  | 6,5 | 21,2 |
| Fin de tour, `Shared/` changé | `standard` | 1 | 39,9 | 83,3 | 9,1 | 16,7 | 12,1 |  |  | 4,5 | 28,5 |
| Fin de tour, `Shared/` changé | `light` | 1 | 10,4 | 23,7 | 9,4 |  |  |  |  | 5,3 | 22,1 |
| Fin de tour, `Rentals` et `Shared/` changés | `standard` | 1 | 58,3 | 103,5 | 11,6 | 15,4 | 11,3 | 17,9 |  | 6,5 | 21,5 |
| Fin de tour, `Rentals` et `Shared/` changés | `standard` | 1 | 51,4 | 91,1 | 8,5 | 11,8 | 12,6 | 16,9 |  | 4,5 | 17,3 |
| `check --changed`, `Rentals` changé | `standard` | 1 | 55,5 | 89,8 | 7,1 | 10,1 | 9,9 | 26,1 |  | 4,2 | 16,3 |
| Fin de tour après `check --changed` | `standard` | 1 | 0,7 | 1,1 |  |  |  |  |  | 4,7 | 19,9 |
| `check --changed`, `Rentals` changé | `standard` | 1 | 52,5 | 88,9 | 8,6 | 11,1 | 10,7 | 20,1 |  | 4,7 | 17,4 |
| Fin de tour après `check --changed` | `standard` | 1 | 0,6 | 0,9 |  |  |  |  |  | 3,2 | 10,2 |
| À froid, `Rentals` changé, série 1, fin 1 | `standard` | 2 | 59,9 | 133,5 | 10,3 | 11,1 | 9,3 | 26,5 |  | 8,1 | 14,3 |
| À froid, `Rentals` changé, série 1, fin 2 | `standard` | 2 | 52,8 | 100,1 | 10,1 | 11,5 | 9,4 | 19,8 |  | 6,7 | 13,7 |
| À froid, `Rentals` changé, série 1, fin 3 | `standard` | 2 | 55,2 | 102,7 | 12,2 | 11,7 | 9,9 | 19,8 |  | 6,0 | 13,7 |
| À froid, `Rentals` changé, série 1, fin 4 | `standard` | 2 | 46,8 | 75,5 | 13,5 | 21,1 | 10,6 |  |  | 5,3 | 17,8 |
| À froid, `Rentals` changé, série 2, fin 1 | `standard` | 2 | 58,1 | 101,7 | 9,3 | 13,7 | 12,9 | 20,3 |  | 5,9 | 20,0 |
| À froid, `Rentals` changé, série 2, fin 2 | `standard` | 2 | 58,1 | 105,7 | 8,1 | 10,6 | 15,0 | 22,5 |  | 5,7 | 17,5 |
| À froid, `Rentals` changé, série 2, fin 3 | `standard` | 2 | 54,2 | 97,2 | 9,0 | 10,9 | 12,4 | 20,1 |  | 6,0 | 15,3 |
| À froid, `Rentals` changé, série 2, fin 4 | `standard` | 2 | 55,4 | 98,8 | 9,0 | 12,0 | 12,8 | 19,7 |  | 4,6 | 16,2 |
| À froid, `Rentals` changé, série 3, fin 1 | `standard` | 2 | 58,1 | 110,8 | 8,0 | 9,8 | 9,7 | 28,9 |  | 3,7 | 10,1 |
| À froid, `Rentals` changé, série 3, fin 2 | `standard` | 2 | 49,6 | 86,8 | 7,0 | 10,6 | 9,2 | 21,2 |  | 6,0 | 9,9 |
| À froid, `Rentals` changé, série 3, fin 3 | `standard` | 2 | 58,3 | 86,3 | 8,3 | 10,7 | 9,8 | 27,8 |  | 5,6 | 12,4 |
| À froid, `Rentals` changé, série 3, fin 4 | `standard` | 2 | 58,1 | 74,4 | 10,7 | 15,0 | 13,8 | 16,4 |  | 8,5 | 9,0 |
| À froid, `Shared/` changé, série 1, fin 1 | `standard` | 2 | 58,3 | 104,6 | 9,2 | 11,5 | 9,8 | 26,2 |  | 12,1 | 13,0 |
| À froid, `Shared/` changé, série 1, fin 2 | `standard` | 2 | 58,2 | 99,9 | 8,9 | 11,0 | 9,7 | 26,5 |  | 10,5 | 8,4 |
| À froid, `Shared/` changé, série 1, fin 3 | `standard` | 2 | 31,1 | 58,3 | 9,1 | 11,0 | 9,6 |  |  | 7,9 | 9,6 |
| À froid, `Shared/` changé, série 2, fin 1 | `standard` | 2 | 58,1 | 91,2 | 8,9 | 10,4 | 13,8 | 23,4 |  | 5,8 | 13,8 |
| À froid, `Shared/` changé, série 2, fin 2 | `standard` | 2 | 58,1 | 77,5 | 9,6 | 14,4 | 14,9 | 17,3 |  | 7,1 | 9,5 |
| À froid, `Shared/` changé, série 2, fin 3 | `standard` | 2 | 58,2 | 97,3 | 9,5 | 11,0 | 13,1 | 22,8 |  | 9,7 | 12,8 |
| À froid, `Rentals` changé, série 1, fin 1 | `light` | 2 | 10,0 | 19,4 | 8,4 |  |  |  |  | 9,0 | 6,6 |
| À froid, `Rentals` changé, série 1, fin 2 | `light` | 2 | 9,0 | 18,9 | 8,1 |  |  |  |  | 9,7 | 4,9 |
| À froid, `Rentals` changé, série 1, fin 3 | `light` | 2 | 8,8 | 20,2 | 7,9 |  |  |  |  | 10,7 | 8,6 |
| À froid, `Shared/` changé, série 1, fin 1 | `light` | 2 | 13,8 | 29,8 | 12,2 |  |  |  |  | 9,9 | 26,0 |
| À froid, `Shared/` changé, série 1, fin 2 | `light` | 2 | 11,6 | 19,7 | 10,7 |  |  |  |  | 9,5 | 7,8 |
| À froid, `Shared/` changé, série 1, fin 3 | `light` | 2 | 10,4 | 18,9 | 9,5 |  |  |  |  | 9,4 | 4,9 |
| À froid, `Rentals` changé, série 1, fin 1 | `strict` | 2 | 184,6 | 354,9 | 10,5 | 16,8 | 15,2 | 140,1 |  | 9,4 | 13,3 |
| À froid, `Shared/` changé, série 1, fin 1 | `strict` | 2 | 186,5 | 348,6 | 9,1 | 14,8 | 11,3 | 149,7 |  | 8,1 | 11,8 |
| À froid, `Rentals` changé, série 2, fin 1 | `strict` | 2 | 204,2 | 368,6 | 8,9 | 17,2 | 10,6 | 165,9 |  | 10,3 | 14,7 |
| À froid, `Shared/` changé, série 2, fin 1 | `strict` | 2 | 178,6 | 365,9 | 10,9 | 11,5 | 10,8 | 143,8 |  | 12,1 | 15,0 |
| Erreur : Marqueur | `light` | 3 | 10,7 | 32,5 | 9,8 |  |  |  | oui | 10,0 | 7,8 |
| Erreur : Marqueur | `standard` | 3 | 54,5 | 109,5 | 8,2 | 10,6 | 9,7 | 24,2 | oui | 11,7 | 15,2 |
| Erreur : Marqueur | `strict` | 3 | 72,8 | 151,7 | 8,3 | 10,6 | 10,3 | 42,1 | oui | 7,0 | 15,4 |
| Erreur : Compilation | `light` | 3 | 6,2 | 16,7 | 5,5 |  |  |  | oui | 5,6 | 8,1 |
| Erreur : Compilation | `standard` | 3 | 7,0 | 19,4 | 5,7 |  |  |  | oui | 5,8 | 8,0 |
| Erreur : Compilation | `strict` | 3 | 6,7 | 18,6 | 5,5 |  |  |  | oui | 5,2 | 7,4 |
| Erreur : Règle | `light` | 3 | 6,1 | 16,7 | 5,4 |  |  |  | oui | 6,0 | 7,1 |
| Erreur : Règle | `standard` | 3 | 6,8 | 18,3 | 5,5 |  |  |  | oui | 7,4 | 8,4 |
| Erreur : Règle | `strict` | 3 | 9,8 | 24,6 | 7,4 |  |  |  | oui | 7,4 | 30,2 |
| Erreur : Test unitaire | `light` | 3 | 9,5 | 24,2 | 8,4 |  |  |  |  | 9,0 | 12,9 |
| Erreur : Test unitaire, vérification complète | `light` | 3 | 15,2 | 30,4 | 3,1 | 10,4 |  |  | oui | 8,4 | 9,6 |
| Erreur : Test unitaire | `standard` | 3 | 19,1 | 40,8 | 7,8 | 10,2 |  |  | oui | 7,0 | 7,0 |
| Erreur : Test unitaire | `strict` | 3 | 28,0 | 58,8 | 14,7 | 11,9 |  |  | oui | 5,9 | 26,9 |
| Erreur : Slice sans test | `light` | 3 | 11,0 | 30,9 | 9,9 |  |  |  |  | 5,9 | 14,8 |
| Erreur : Slice sans test, vérification complète | `light` | 3 | 26,9 | 53,0 | 2,9 | 12,1 | 10,5 |  | oui | 7,0 | 16,9 |
| Erreur : Slice sans test | `standard` | 3 | 36,0 | 76,7 | 11,4 | 11,1 | 10,1 |  | oui | 4,9 | 19,6 |
| Erreur : Slice sans test | `strict` | 3 | 33,8 | 73,8 | 9,0 | 10,6 | 13,0 |  | oui | 4,7 | 16,6 |
| Erreur : `Shared/` dépend d'un module | `light` | 3 | 13,3 | 36,0 | 12,3 |  |  |  |  | 4,7 | 8,5 |
| Erreur : `Shared/` dépend d'un module, vérification complète | `light` | 3 | 14,3 | 28,3 | 2,8 | 9,7 |  |  | oui | 4,1 | 8,0 |
| Erreur : `Shared/` dépend d'un module | `standard` | 3 | 25,0 | 56,2 | 11,7 | 11,9 |  |  | oui | 4,0 | 12,9 |
| Erreur : `Shared/` dépend d'un module | `strict` | 3 | 24,0 | 56,0 | 12,7 | 10,2 |  |  | oui | 4,4 | 9,7 |
| Erreur : Intégration, `Rentals` | `light` | 3 | 11,9 | 32,5 | 11,1 |  |  |  |  | 4,2 | 6,5 |
| Erreur : Intégration, `Rentals`, vérification complète | `light` | 3 | 152,3 | 356,7 | 2,7 | 10,9 | 11,0 | 126,0 | oui | 4,5 | 16,1 |
| Erreur : Intégration, `Rentals` | `standard` | 3 | 58,1 | 110,3 | 12,5 | 9,5 | 9,6 | 25,0 | oui | 6,1 | 16,0 |
| Erreur : Intégration, `Rentals` | `strict` | 3 | 77,1 | 164,8 | 15,5 | 10,5 | 10,3 | 39,1 | oui | 4,5 | 14,3 |
| Erreur : Intégration, lecteur de `Rentals` | `light` | 3 | 8,1 | 19,6 | 7,2 |  |  |  |  | 5,1 | 7,6 |
| Erreur : Intégration, lecteur de `Rentals`, vérification complète | `light` | 3 | 154,4 | 360,7 | 3,2 | 11,5 | 12,1 | 125,8 | oui | 5,4 | 18,0 |
| Erreur : Intégration, lecteur de `Rentals` | `standard` | 3 | 48,1 | 86,2 | 8,3 | 10,2 | 9,2 | 18,5 | oui | 6,5 | 10,5 |
| Erreur : Intégration, lecteur de `Rentals` | `strict` | 3 | 67,9 | 139,6 | 9,2 | 9,9 | 9,7 | 37,3 | oui | 5,2 | 11,6 |
| Erreur : Intégration, lecteur de `Fleet` | `light` | 3 | 8,6 | 19,6 | 7,7 |  |  |  |  | 5,5 | 7,4 |
| Erreur : Intégration, lecteur de `Fleet`, vérification complète | `light` | 3 | 156,9 | 370,9 | 3,0 | 11,0 | 8,7 | 132,6 | oui | 5,7 | 20,0 |
| Erreur : Intégration, lecteur de `Fleet` | `standard` | 3 | 58,0 | 105,6 | 11,8 | 12,2 | 10,5 | 21,8 | oui | 7,6 | 19,6 |
| Erreur : Intégration, lecteur de `Fleet` | `strict` | 3 | 80,8 | 170,9 | 9,7 | 16,0 | 10,9 | 42,3 | oui | 6,3 | 20,3 |
| Erreur : Intégration, `Shared/` | `light` | 3 | 10,4 | 25,2 | 9,6 |  |  |  |  | 5,4 | 23,3 |
| Erreur : Intégration, `Shared/`, vérification complète | `light` | 3 | 170,0 | 400,8 | 3,5 | 11,2 | 10,2 | 143,5 | oui | 5,4 | 22,7 |
| Erreur : Intégration, `Shared/` | `standard` | 3 | 31,7 | 62,0 | 8,7 | 11,3 | 10,3 |  |  | 6,6 | 15,3 |
| Erreur : Intégration, `Shared/`, vérification complète | `standard` | 3 | 157,7 | 368,6 | 3,9 | 14,3 | 12,2 | 125,0 | oui | 5,4 | 21,6 |
| Erreur : Intégration, `Shared/` | `strict` | 3 | 146,9 | 352,1 | 7,7 | 9,9 | 9,7 | 118,2 | oui | 6,1 | 13,6 |
| Erreur : Intégration, `Rentals`, à froid, série 1, fin 1 | `standard` | 3 | 57,9 | 110,8 | 7,6 | 14,3 | 11,1 | 23,5 |  | 7,2 | 14,3 |
| Erreur : Intégration, `Rentals`, à froid, série 1, fin 2 | `standard` | 3 | 57,9 | 111,9 | 7,5 | 12,9 | 10,0 | 26,1 |  | 6,2 | 13,6 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 1, fin 1 | `standard` | 3 | 58,0 | 112,0 | 7,1 | 14,6 | 10,0 | 24,6 |  | 7,3 | 12,0 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 1, fin 2 | `standard` | 3 | 57,9 | 100,6 | 7,5 | 14,4 | 13,8 | 20,2 | oui | 6,0 | 24,8 |
| Erreur : Intégration, `Rentals` | `standard` | 4 | 53,7 | 118,0 | 13,1 | 11,3 | 9,2 | 18,7 | oui | 6,3 | 12,4 |
| Erreur : Intégration, lecteur de `Rentals` | `standard` | 4 | 53,5 | 99,1 | 8,1 | 13,2 | 10,6 | 19,9 | oui | 6,3 | 15,4 |
| Erreur : Intégration, `Rentals` | `standard` | 4 | 51,3 | 93,5 | 8,7 | 12,4 | 10,3 | 18,2 | oui | 5,0 | 13,6 |
| Erreur : Intégration, lecteur de `Rentals` | `standard` | 4 | 52,7 | 97,4 | 8,3 | 10,1 | 12,9 | 19,9 | oui | 4,8 | 15,5 |
| Erreur : Intégration, `Rentals` | `standard` | 4 | 50,1 | 86,5 | 7,4 | 10,3 | 9,6 | 21,4 | oui | 4,7 | 11,8 |
| Erreur : Intégration, lecteur de `Rentals` | `standard` | 4 | 50,0 | 91,2 | 7,4 | 9,8 | 9,2 | 22,1 | oui | 3,7 | 13,0 |
| Erreur : Intégration, `Rentals` | `standard` | 4 | 46,5 | 82,1 | 7,7 | 10,2 | 8,8 | 18,3 | oui | 3,4 | 7,5 |
| Erreur : Intégration, lecteur de `Rentals` | `standard` | 4 | 49,8 | 91,6 | 9,7 | 10,2 | 9,1 | 19,2 | oui | 3,1 | 12,4 |
| Erreur : Intégration, `Rentals`, à froid, série 2, fin 1 | `standard` | 4 | 58,1 | 108,5 | 8,5 | 16,4 | 10,9 | 20,4 |  | 3,7 | 18,0 |
| Erreur : Intégration, `Rentals`, à froid, série 2, fin 2 | `standard` | 4 | 57,9 | 110,7 | 7,3 | 13,1 | 11,1 | 24,7 |  | 4,3 | 13,4 |
| Erreur : Intégration, `Rentals`, à froid, série 2, fin 3 | `standard` | 4 | 57,9 | 113,4 | 7,0 | 10,0 | 11,6 | 27,7 | oui | 4,9 | 9,4 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 2, fin 1 | `standard` | 4 | 58,0 | 113,0 | 8,1 | 10,3 | 12,4 | 25,7 |  | 5,2 | 12,4 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 2, fin 2 | `standard` | 4 | 50,2 | 89,3 | 7,5 | 10,2 | 12,1 | 18,8 | oui | 4,3 | 12,4 |
| Erreur : Intégration, `Rentals`, à froid, série 3, fin 1 | `standard` | 4 | 57,9 | 113,8 | 7,0 | 9,6 | 8,7 | 30,8 | oui | 3,9 | 8,3 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 3, fin 1 | `standard` | 4 | 58,0 | 108,3 | 6,9 | 9,7 | 8,9 | 31,1 |  | 4,2 | 17,1 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 3, fin 2 | `standard` | 4 | 51,1 | 88,2 | 7,7 | 10,6 | 10,5 | 20,9 | oui | 3,8 | 11,7 |
| Erreur : Intégration, `Rentals`, à froid, série 4, fin 1 | `standard` | 4 | 58,0 | 111,8 | 7,5 | 10,9 | 9,8 | 28,0 |  | 3,9 | 13,6 |
| Erreur : Intégration, `Rentals`, à froid, série 4, fin 2 | `standard` | 4 | 48,2 | 84,2 | 7,8 | 10,1 | 8,9 | 19,5 | oui | 4,2 | 9,3 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 4, fin 1 | `standard` | 4 | 60,2 | 119,6 | 7,5 | 10,4 | 10,0 | 29,7 |  | 4,9 | 11,3 |
| Erreur : Intégration, lecteur de `Rentals`, à froid, série 4, fin 2 | `standard` | 4 | 47,2 | 84,5 | 8,1 | 9,9 | 9,4 | 17,9 | oui | 4,8 | 7,4 |

Tests de la vérification complète : 1 208 unitaires, 136 d'architecture et 763 d'intégration.
