# Boucle de vérification d'une application réelle, avant et après PB-149 à PB-163, puis PB-172 à PB-174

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
