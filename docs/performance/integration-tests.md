# Durée des tests d'intégration d'une solution générée

## Summary in English

This report measures the integration tests of a generated solution, which took nine tenths of the full check of a real application (PB-149), before and after the change that lends a started host to the tests that change nothing of the application. `scripts/measure-integration-tests.sh` measures them. The rest of the report, in French, is written by hand from its output.

- **Solutions measured**: a solution generated from the local packages with the Bookings sample and grown by the item templates to the size of a real application (25 modules of 10 command slices, 612 cases), and a clone of Brenier Demo Location, a real application built on HardSlice, upgraded to the local packages out of its repository (722 cases).
- **Method**: the solutions before and after are measured alternately, run after run, with `dotnet test --no-build` as `dotnet hardslice check` runs it. The CPU time of the run is the figure to compare: the machine of the measurement, 4 shared cores, ran other work at the same time, which stretches the wall time of both sides.
- **Result**: the CPU time of the run is divided by 9.4 on the generated solution (306.7 s to 32.7 s, wall time 442.6 s to 40.0 s), and by 2.0 on Brenier (610.5 s to 302.2 s, wall time 474.8 s to 219.1 s), by 2.7 with the hash of the password set lower under test (225.9 s). The hosts started per run go from 599 to 77 and from 692 to 293.
- **Decision**: the template lends a started host to `new AppFactory(database)` used as is, one factory at a time, its holds and outbox kept to its own factory, and no host of the tests watches its configuration files. `ValidateOnBuild` stays (no measurable cost once hosts are lent), the container is not reused (2.3 to 2.8 s to gain), the model is already migrated once per run, xUnit keeps one thread per core. A solution sets what production makes slow for its security, such as the hash of a password, lower under test, in `AppFactory`.

Ce rapport mesure les tests d'intégration d'une solution générée, qui prenaient les neuf dixièmes de la vérification complète d'une application réelle, avant et après le prêt d'un hôte démarré aux tests qui ne changent rien de l'application (PB-149, arbitrage 34, point 1).

```bash
scripts/measure-integration-tests.sh
scripts/measure-integration-tests.sh --solution <avant> --solution <après> --runs 2
```

Sans `--solution`, le script génère la solution de mesure ci-dessous et mesure ses tests d'intégration. Avec un ou plusieurs `--solution`, il mesure ces solutions-là, en alternance d'une exécution à l'autre, pour que la charge de la machine pèse autant sur chacune. `--runs` donne le nombre d'exécutions (3 par défaut), `--output <fichier>` écrit la mesure dans un fichier, `--work-dir <dossier vide>` garde la solution générée et les rapports xUnit. Le script exige un runtime de conteneurs compatible Docker. Compter une vingtaine de minutes pour la génération et trois exécutions sur une machine de 4 cœurs.

## Constat

Mesure du 11/12/2026 sur un clone de Brenier Demo Location en `0.3.0-preview.6` (arbitrage 34) : build incrémental de 3 à 12 s après l'édition d'un fichier `.cs`, tests unitaires 6 s, tests d'architecture 9 s, tests d'intégration 240 s. La vérification complète d'une fin de tour qui change du C# dépasse donc 4 min, aux neuf dixièmes dans les tests d'intégration. Environ 590 `new AppFactory(...)` par passage, dont 120 sur une base isolée : chaque test construisait et démarrait un hôte ASP.NET Core complet, conteneur de services validé à la construction et services hébergés retirés un à un, puis le jetait. Plus de la moitié des 722 cas prenaient de 3 à 5 s, même pour un seul appel HTTP.

## Solutions mesurées

- **La solution de mesure**, `MeasureApp`, générée à chaque mesure depuis les paquets locaux avec son exemple Bookings, par `scripts/generate-app.sh` comme `scripts/test-template.sh`. Le script y ajoute le module `Catalog01` avec `dotnet new hardslice-module`, puis dix slices de commande avec `dotnet new hardslice-command`, complétées comme `scripts/test-template.sh` les complète (`complete_command` de `scripts/item-completion.sh`). Il copie ensuite ce module en `Catalog02` à `Catalog25`, chacun enregistré dans `Program.cs` comme `hardslice-module` l'imprime. Ses tests d'intégration sont donc ceux que les templates d'élément génèrent, deux par slice, chacun avec son `new AppFactory(database)`, à côté de ceux du template.
- **Le clone de Brenier**, pris au commit `393e598` (`0.3.0-preview.6`), hors de son dépôt. Avant : le clone tel quel. Après : le même clone mis à niveau vers les paquets locaux par `dotnet tool update hardslice.tool` puis `dotnet hardslice upgrade` depuis un dossier dont le `nuget.config` sert `HardSlice.*` depuis le dossier des paquets de `scripts/pack-local.sh`. La mise à niveau réécrit les fichiers protégés, ajoute `AppFactoryTests.cs`, met à jour `PostgresDatabase.cs` et `OutboxPublisherTests.cs`, fusionne `AGENTS.md` sans conflit, et laisse un conflit dans `AppFactory.cs`, que Brenier a changé : son dossier de fichiers par instance (`_filesRoot`) à côté des champs de l'emprunt, et sa suppression dans `DisposeAsync`. Le conflit est résolu en gardant les deux côtés, la suppression du dossier n'ayant lieu que pour une instance qui avait son propre hôte, puisqu'un hôte prêté garde le dossier de la fabrique qui l'a démarré. Une troisième variante ajoute la consigne du hachage, `services.Configure<PasswordHasherOptions>(options => options.IterationCount = 1)` dans `ConfigureTestServices` d'`AppFactory`.

Pour compter les hôtes démarrés, les solutions mesurées portent une instrumentation de mesure, absente du template : `AppFactory` chronomètre chaque construction et démarrage d'un hôte, et ajoute ses millisecondes à `host-starts.log`, à côté de l'assembly des tests, quand `HARDSLICE_HOST_STARTS` vaut `1`, ce que le script fixe. Le script en donne le nombre et la somme.

## Méthode

- un build de chaque solution avant toute mesure, non mesuré.
- puis, par exécution, les tests d'intégration de chaque solution, l'une après l'autre, avec `dotnet test --project tests/<App>.IntegrationTests --no-build`, comme `dotnet hardslice check` les lance, conteneur PostgreSQL et migration compris.
- par exécution : la durée murale, le temps CPU (utilisateur et système) de `dotnet test` et de ses enfants, puis, depuis le rapport xUnit, le nombre de cas, la somme de leurs durées, leur médiane, leur 90e centile et le nombre de cas de 3 s ou plus.
- le temps CPU est le chiffre à comparer : la machine de la mesure, un VPS de 4 cœurs partagés, faisait tourner d'autres sessions au même moment (charge moyenne entre 20 et 60), ce qui allonge la durée murale des deux côtés, inégalement d'une exécution à l'autre.

## Résultats

Mesure du 11/12/2026, médianes des exécutions de chaque solution, l'avant et l'après mesurés en alternance.

| Solution | Cas | Hôtes démarrés | CPU avant | CPU après | Durée murale avant | Durée murale après |
|---|---|---|---|---|---|---|
| Solution de mesure, 3 exécutions | 612, puis 615 | 599, puis 77 | 306,7 s | 32,7 s | 442,6 s | 40,0 s |
| Clone de Brenier, 2 exécutions | 722 | 692, puis 293 | 610,5 s | 302,2 s | 474,8 s | 219,1 s |
| Clone de Brenier avec la consigne du hachage, 2 exécutions | 722 | 293 | 610,5 s | 225,9 s | 474,8 s | 229,5 s |

- **Solution de mesure** : le temps CPU est divisé par 9,4 et la durée murale par 11 (par 7,7 sur l'exécution la moins chargée, 257,0 s puis 33,2 s). Ses tests sont presque tous de la forme que les templates d'élément génèrent, `new AppFactory(database)` sans rien changer : 77 hôtes démarrent encore, ceux des bases isolées, des instances dérivées, des services hébergés gardés et autant d'hôtes prêtés que de tests en parallèle. La médiane d'un cas passe de 1,5 à 3,1 s à 0,04 s, et les cas de 3 s ou plus de 23 à 335 à 1 à 5.
- **Brenier** : le temps CPU est divisé par 2,0 par le template seul, par 2,7 avec la consigne du hachage, et la durée murale par 2,2. Brenier démarre encore 293 hôtes : ses tests créent 127 bases isolées et 78 instances dérivées avec `WithWebHostBuilder`, en plus de ses 14 `KeepRateLimits` et 7 `KeepHostedService`, et chacune garde son propre hôte, comme le ticket l'exige. Les classes les plus lentes après le changement sont de celles-là : `WebApplicationsTests` (37 s cumulées sur 27 cas) dérive une instance à chaque test pour son dossier de pages, `ChangeCompanyLogoTests` isole 7 bases sur 8 fabriques, `UpdateCompanySettingsTests` 4 sur 5.
- **Hachage** : 379 tests de Brenier ouvrent une session, chacune avec un hachage PBKDF2 d'Identity au coût de production (100 000 itérations). Le régler à une itération dans `ConfigureTestServices` d'`AppFactory` retire encore 76 s de CPU sur 302, un quart. La durée murale ne le montre pas sur cette machine chargée, 207,5 et 251,5 s avec la consigne contre 155,2 et 283,1 s sans elle, des écarts que la charge domine.

Sur une machine de 4 cœurs libres, la durée murale suit le temps CPU : le constat de l'arbitrage, 240 s de durée murale pour ce qui prend ici 610 s de CPU, laisse attendre de l'ordre de 120 s pour Brenier après le changement et de 90 s avec la consigne du hachage, une estimation que la machine de la mesure ne permettait pas de vérifier.

Le changement ne rallonge pas la vérification : il la raccourcit dans les deux solutions mesurées, et une solution qui ne le reprend pas, faute de `dotnet hardslice upgrade`, garde ses durées d'avant.

## Pistes chiffrées

Chaque piste du ticket, dans l'ordre de ce que la mesure montre.

1. **Un hôte prêté aux tests qui ne changent rien de l'application** : la construction et le démarrage d'un hôte prenaient de 0,7 à 1,6 s de durée murale sous la charge dans Brenier, soit 506 à 1 084 s cumulées sur les 692 hôtes d'une exécution, et de 0,1 à 0,2 s dans la solution de mesure, 48 à 109 s sur ses 599 hôtes, sans compter leur arrêt ni leur libération. Les éviter divise le temps CPU de la solution de mesure par 9,4 : c'était l'essentiel du coût, et c'est le changement retenu. `PostgresDatabase` tient une réserve d'hôtes, `AppFactoryHosts`, et prête un hôte à une seule fabrique à la fois, de sa première requête ou de son premier `Services` jusqu'à sa libération, puis le prête à la suivante. Une fabrique qui change son hôte, une base isolée et une instance dérivée démarrent le leur. `HoldBeforeCommit` et `PublishOutboxAsync` lisent l'instance servie, qu'une requête prend de l'en-tête que son client envoie, si bien qu'une requête attardée d'une fabrique libérée ne retient ni ne publie rien pour la suivante, ce que `AppFactoryTests` prouve avec des fabriques en parallèle. Une fixture de classe partagée, la forme que proposait le ticket, laissait chaque test lire les lignes et les messages des autres tests de sa classe, et changeait les tests que les templates d'élément génèrent. Le prêt garde leur forme.
2. **Le coût de construction de l'hôte** (`ValidateOnBuild`) : une fois les hôtes prêtés, il n'en coûte plus rien de mesurable. Sur Brenier, qui démarre encore 293 hôtes, deux exécutions en alternance donnent 308,2 s de CPU en médiane avec `ValidateOnBuild` et 310,7 s sans lui, un écart sous le bruit de la machine. La validation, qui arrête au démarrage un service mal enregistré avec le nom de ce qui lui manque, reste à chaque hôte démarré.
3. **Le hachage du mot de passe** : un quart du temps CPU restant de Brenier, voir ci-dessus. Le template n'a pas de hachage : la consigne est dite dans `AppFactory`, dans le skill `add-module` et dans le CHANGELOG, avec l'exemple de `PasswordHasherOptions`.
4. **Le coût fixe d'une exécution** : un passage réduit à un seul test, `Starts_and_answers_HTTP_requests_on_its_migrated_database`, prend de 11,6 à 16,0 s de durée murale et de 6,3 à 6,9 s de CPU, lancement de `dotnet test`, conteneur PostgreSQL, migration de la base modèle et démarrage d'un hôte compris. Le conteneur seul, `postgres:18-alpine` au digest du template, est prêt en 2,3 à 2,8 s.
5. **Un conteneur réutilisé d'une vérification à l'autre** (`WithReuse` de Testcontainers, en local seulement) : il gagnerait au plus les 2,3 à 2,8 s du démarrage du conteneur, sur les 33 à 43 s de la solution de mesure. Il demanderait d'activer la réutilisation dans la configuration de Testcontainers de chaque poste, laisserait tourner un conteneur après la vérification, et ferait repartir chaque passage d'une base propre à recréer. Non retenu pour ce gain.
6. **La migration du modèle une fois** : elle l'est déjà. `PostgresDatabase` migre une base modèle une fois par passage, et chaque base isolée en est une copie (`CREATE DATABASE ... TEMPLATE`). Rien à gagner de plus sans réutiliser le conteneur.
7. **Le parallélisme de xUnit** : xUnit fait tourner les classes en parallèle, sur autant de fils que de cœurs par défaut. Deux exécutions de la solution de mesure après le changement, en alternance, donnent 34,5 et 33,1 s par défaut, 45,0 et 32,3 s avec `--max-threads 2x`, 52,1 et 48,6 s avec `--max-threads 1`. Le défaut est le bon réglage : plus de fils ne gagne rien quand le CPU est occupé, un seul coûte la moitié en plus. Les hôtes prêtés suivent ce réglage d'eux-mêmes, la réserve n'en démarrant qu'autant que de fabriques simultanées.

## Décisions

- **Hôte prêté** : retenu, dans `AppFactory.cs` et `PostgresDatabase.cs` du template, avec `AppFactoryTests.cs`. Les tests que les templates d'élément génèrent gardent leur forme. Une solution existante le reçoit par `dotnet hardslice upgrade`, qui fusionne ces fichiers en trois voies, comme le CHANGELOG le dit.
- **Rechargement de la configuration** : un hôte prêté vit tout le passage, et l'observateur de ses fichiers de configuration garde l'une des 128 instances inotify par défaut que tous les processus de l'utilisateur partagent sous Linux. Le premier passage des groupes du template sur cette machine, où d'autres sessions en tenaient déjà 95, a échoué sur cette limite. `AppFactory` coupe ce rechargement pour le processus des tests (`DOTNET_hostBuilder__reloadConfigOnChange`), que `Watches_no_configuration_file_of_its_hosts` vérifie : sans lui, un passage de la solution de mesure tenait jusqu'à 13 instances, avec lui aucune.
- **Table des sondes de l'outbox** : `AppFactoryTests` la crée sur la base partagée en même temps que `OutboxPublisherTests`, et deux `CREATE TABLE IF NOT EXISTS` simultanés se heurtent dans le catalogue de PostgreSQL. `OutboxProbeTable` la crée une fois à la fois dans le passage.
- **`ValidateOnBuild`** : gardé à chaque hôte démarré, son coût n'étant plus mesurable.
- **Hachage et autres coûts de sécurité** : une consigne, pas de code, le template n'en ayant pas.
- **Conteneur réutilisé** : non retenu, 2,3 à 2,8 s à gagner par vérification.
- **Migration une fois** : déjà faite.
- **Parallélisme** : le défaut de xUnit, un fil par cœur, gardé.
- **Brenier** : son adoption (PB-166) passe par `dotnet hardslice upgrade`, qui laisse un conflit dans `AppFactory.cs`, son dossier de fichiers par instance, à résoudre comme ci-dessus. Ses 127 bases isolées et 78 instances dérivées gardent chacune leur hôte : celles qui n'isolent que pour compter leurs propres lignes, ou ne dérivent que pour un réglage que la réserve pourrait porter, sont le gisement suivant.

## Build après édition (PB-151)

La solution de mesure de ce rapport a aussi servi à mesurer le build qui suit chaque édition, `check --build`, avec et sans le document OpenAPI écrit au build, et le build des seuls projets touchés : le détail et les décisions sont dans [le rapport des analyseurs](analyzers.md), section « Build après édition ». Ce ticket n'ajoute aux tests d'intégration du template que `ApiDocumentEnvironmentTests`, deux cas sans base de données (moins d'une seconde), et ne change pas les tests des templates d'élément.

## Revalidation sur Brenier (PB-164)

Après PB-149 à PB-163, la vérification complète d'un clone de Brenier mis à niveau prend 376,6 s de CPU au lieu de 659,0 s, et la fin d'un tour qui a changé un module 150,2 s au lieu de 518,8 s : le détail est dans [la boucle de vérification](check-loop.md).

## Mesures brutes

La solution de mesure, avant puis après, en alternance :

| Solution | Exécution | Durée murale (s) | CPU (s) | Cas | Somme des cas (s) | Médiane (s) | 90e centile (s) | Cas de 3 s ou plus | Hôtes démarrés | Leurs démarrages (s) |
|---|---|---|---|---|---|---|---|---|---|---|
| Avant | 1 | 442,6 | 313,1 | 612 | 1660,7 | 2,63 | 4,14 | 198 | 599 | 94,9 |
| Avant | 2 | 524,8 | 306,7 | 612 | 1992,3 | 3,13 | 5,13 | 335 | 599 | 109,1 |
| Avant | 3 | 257,0 | 304,3 | 612 | 976,5 | 1,46 | 2,35 | 23 | 599 | 48,0 |
| Après | 1 | 43,1 | 31,5 | 615 | 111,4 | 0,05 | 0,24 | 5 | 77 | 15,9 |
| Après | 2 | 40,0 | 33,8 | 615 | 92,5 | 0,04 | 0,20 | 4 | 77 | 12,1 |
| Après | 3 | 33,2 | 32,7 | 615 | 83,5 | 0,04 | 0,20 | 1 | 77 | 11,1 |

Le clone de Brenier, avant, après, puis après avec la consigne du hachage, en alternance :

| Solution | Exécution | Durée murale (s) | CPU (s) | Cas | Somme des cas (s) | Médiane (s) | 90e centile (s) | Cas de 3 s ou plus | Hôtes démarrés | Leurs démarrages (s) |
|---|---|---|---|---|---|---|---|---|---|---|
| Avant | 1 | 310,1 | 586,2 | 722 | 1144,5 | 1,44 | 2,87 | 67 | 692 | 505,7 |
| Avant | 2 | 639,6 | 634,9 | 722 | 2439,2 | 3,05 | 5,88 | 371 | 692 | 1083,8 |
| Après | 1 | 155,2 | 292,1 | 722 | 512,1 | 0,41 | 1,67 | 11 | 293 | 165,8 |
| Après | 2 | 283,1 | 312,3 | 722 | 954,6 | 0,63 | 3,46 | 107 | 293 | 334,1 |
| Hachage | 1 | 251,5 | 230,7 | 722 | 876,7 | 0,23 | 4,52 | 104 | 293 | 387,8 |
| Hachage | 2 | 207,5 | 221,1 | 722 | 708,9 | 0,19 | 2,90 | 64 | 292 | 308,5 |

`ValidateOnBuild`, sur le clone de Brenier après le changement, avec puis sans lui, en alternance :

| Solution | Exécution | Durée murale (s) | CPU (s) | Cas | Somme des cas (s) | Médiane (s) | 90e centile (s) | Cas de 3 s ou plus | Hôtes démarrés | Leurs démarrages (s) |
|---|---|---|---|---|---|---|---|---|---|---|
| Avec | 1 | 274,3 | 307,8 | 722 | 935,5 | 0,75 | 3,22 | 91 | 293 | 330,4 |
| Avec | 2 | 276,3 | 308,6 | 722 | 966,3 | 0,74 | 3,38 | 104 | 293 | 330,5 |
| Sans | 1 | 377,8 | 324,2 | 722 | 1358,8 | 1,05 | 4,82 | 169 | 292 | 473,0 |
| Sans | 2 | 239,8 | 297,3 | 722 | 851,5 | 0,62 | 2,94 | 66 | 293 | 304,6 |

La solution de mesure compte 563 `new AppFactory(` avant, 573 après (les tests d'`AppFactoryTests`), Brenier 585 avant, 586 après. La somme des cas dépasse la durée murale : les cas de classes différentes tournent en parallèle, et chacun compte aussi l'attente des autres.
