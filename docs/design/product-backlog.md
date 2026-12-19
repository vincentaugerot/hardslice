> **Document de conception, en français.** Document de travail du projet, public pour rendre la méthode transparente : chaque ticket, ses arbitrages datés et son acceptation. La documentation d'utilisation est en anglais, dans le [README](../../README.md) et [docs/](../README.md).

# HardSlice : backlog produit

Statut : backlog actif, 04/11/2026.

Source de vérité produit : [specifications.md](specifications.md).

Roadmap : [plan.md](plan.md).

Ce document décrit les incréments qui construisent HardSlice. Aucun autre document ne peut réduire le périmètre produit ni ajouter une porte au premier incrément sans décision explicite du mainteneur.

## 1. Règles du backlog

- Chaque ticket produit un artefact utilisé par le produit : code, configuration, test ou documentation livrée avec ce code.
- Chaque ticket technique possède une commande ou un test d'acceptation exécutable.
- Le premier objectif est une boucle verticale utilisable, pas la complétude du catalogue.
- Un livrable peut être différé, mais il n'est retiré de la roadmap que par une décision explicite du mainteneur.
- Le code produit n'est pas du code jetable.
- HardSlice n'ajoute aucune dépendance au runtime de l'application générée.
- Les identifiants actifs sont `HardSlice`, `HSxxx` et `dotnet hardslice`.

## 2. Incrément 1 terminé : première boucle verticale, pré-v0.1

Statut : terminé le 29/10/2026. PB-001 à PB-008 sont validés et poussés. La CI est verte. Cette section est conservée comme historique.

### Résultat attendu

> Depuis un checkout neuf, `dotnet new hardslice-api` génère une application Bookings minimale qui compile et dont les tests passent. Une référence interdite entre deux slices produit un diagnostic HS016 exploitable par un agent. Un agent corrige la violation sans contourner la règle, puis le build et les tests repassent au vert.

Le travail commence par PB-001. PB-002 ne débute qu'une fois les commandes d'acceptation de PB-001 vertes. Les tickets suivants sont abordés dans l'ordre, sauf dépendance technique explicitement constatée.

### PB-001 : Créer la solution HardSlice compilable

**Livrables**

- Solution et configuration .NET 10.
- `HardSlice.Analyzers` cible `netstandard2.0`. Les tests et l'outillage ciblent `net10.0` lorsque pertinent.
- Projets `HardSlice.Analyzers`, `HardSlice.Analyzers.Tests` et `HardSlice.Templates`.
- Propriétés et versions centralisées.
- CI minimale exécutant restore, build et tests.

**Acceptation**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

Les trois commandes réussissent depuis un checkout propre.

### PB-002 : Créer l'application Bookings minimale

**Livrables**

- Projet Domain séparé, sans dépendance runtime vers ASP.NET Core, EF Core ou HardSlice. `HardSlice.Analyzers` peut y être consommé uniquement comme asset d'analyse au build.
- Application ASP.NET Core organisée en vertical slices.
- Au moins deux slices du module Bookings.
- Agrégat `Booking` avec un invariant minimal réel, par exemple une période dont la fin doit être postérieure au début. L'invariant complet de chevauchement arrive en v0.1.
- Tests unitaires et projet de tests d'architecture.
- Aucun package HardSlice chargé au runtime.

**Acceptation**

`dotnet build` et `dotnet test` réussissent. Les tests vérifient au minimum l'invariant du domaine et l'indépendance du projet Domain.

### PB-003 : Implémenter HS016

**Livrables**

- Analyseur Roslyn faisant partie du produit.
- Détection entre slices d'un même assembly, forme nécessaire au premier scénario.
- Identification déterministe des modules et des slices selon la convention du template.
- Tests positifs, négatifs et cas limites couvrant au minimum : déclarations et signatures, génériques, héritage, attributs, construction, membres statiques, `typeof`, `nameof`, casts, méthodes d'extension et types imbriqués.
- Alias, global usings et classes partielles sans diagnostic en double.
- Cas autorisés : même slice, Domain et contrat public du module.
- Aucun faux positif connu dans la référence Bookings.

**Acceptation**

Une référence d'un type de `Bookings/CancelBooking` vers un type de `Bookings/ConfirmBooking` produit HS016. Les références autorisées vers le domaine ou le contrat public du module restent valides.

### PB-004 : Rendre le diagnostic HS016 réparable

**Livrables**

- Message sur une ligne.
- Symbole fautif, slice source et slice cible.
- Règle en une phrase et correction attendue.
- Référence vers une fiche HS016 locale ou embarquée.
- Fiche indiquant également les contournements interdits.

**Acceptation**

Le diagnostic contient assez d'informations pour corriger la fixture sans consulter le code de l'analyseur. Forme attendue :

```text
HS016: 'CancelBookingHandler' in slice 'Bookings/CancelBooking' uses 'ConfirmBookingHandler' from slice 'Bookings/ConfirmBooking'. Slices never reference each other. Fix: move the shared rule into the Booking aggregate, raise a domain event, or use the module public contract. Doc: ...
```

Dans le premier incrément, le chemin documentaire local est garanti par le template `hardslice-api`. L'installation directe du seul paquet `HardSlice.Analyzers`, hors d'une solution générée, n'est pas encore un parcours supporté. Elle recevra une référence documentaire publique stable avec le kit d'adoption.

### PB-005 : Packager le template local

**Livrables**

- Paquet local `HardSlice.Templates`.
- Commande `dotnet new hardslice-api`.
- Application Bookings minimale incluse.
- Analyseur HS016 installé et actif dans le projet généré.
- Fiche `docs/rules/HS016.md` présente au chemin annoncé par le diagnostic.
- `scripts/test-template.sh`, qui construit et installe le paquet, génère une application dans un répertoire temporaire puis lance ses tests.

**Acceptation**

```text
scripts/test-template.sh
```

La solution générée compile et ses tests passent sans modification manuelle. Le script vérifie également que le chemin `Doc:` annoncé par HS016 existe depuis la racine de la solution générée.

### PB-006 : Ajouter la vérification et le guidage agent

**Livrables**

- `AGENTS.md` court dans le template.
- `scripts/check.sh` et `scripts/check.ps1`.
- Consigne qu'un agent n'a pas terminé tant que la vérification échoue.
- Instructions pour corriger HS016 sans suppression, baisse de sévérité ni modification de l'analyseur.

**Acceptation**

Les deux scripts appliquent le même contrat logique (restore si nécessaire, build, tests unitaires et tests d'architecture) et retournent un code non nul en cas d'échec.

### PB-007 : Vérifier l'installation depuis un checkout propre

**Livrables**

- Exécution de `scripts/test-template.sh` dans un environnement propre de CI.
- Checkout neuf, caches non requis et aucun fichier non versionné.
- Conservation du même scénario que PB-005, sans second harness concurrent.

**Acceptation**

Le job de CI exécute `scripts/test-template.sh` depuis un checkout propre et réussit sans état implicite de la machine du développeur.

### PB-008 : Démontrer la correction par un agent

**Livrables**

- Fixture contenant une violation HS016 volontaire.
- Prompt de développement simple.
- Trace concise de la correction.
- Vérification qu'aucune règle, configuration ou test n'a été contourné.

**Acceptation**

Au moins un run de développement suit la boucle :

```text
violation HS016
→ diagnostic lu par l'agent
→ correction architecturale
→ scripts/check.sh vert
```

Cette démonstration n'est pas un benchmark statistique et ne prétend pas prouver une amélioration générale.

### Définition de fini

L'incrément est terminé lorsque PB-001 à PB-008 sont satisfaits depuis un checkout propre. Aucune porte documentaire supplémentaire ne s'applique.

## 3. Incrément 2 terminé : Fondation v0.1

Statut : terminé le 30/10/2026. PB-009 à PB-017 sont validés et poussés. La CI est verte. Cette section est conservée comme historique.

### Résultat attendu

> Depuis un checkout neuf, `dotnet new hardslice-api` génère une application Bookings représentative : un domaine riche dont l'invariant de chevauchement tient sous concurrence, des commandes validées qui passent par un médiateur maison, une requête lue par projection, une persistance PostgreSQL par EF Core et ses migrations, des tests unitaires, des tests d'intégration Testcontainers et les tests d'architecture HS001, HS012 à HS014 et HS016 à HS018. `dotnet new hardslice-api --no-sample` génère la même fondation sans exemple. Dans les deux cas, `scripts/check.sh` et `scripts/check.ps1` sont verts, et un agent peut modifier l'application par les chemins documentés.

### Choix de périmètre

- PostgreSQL est le seul fournisseur de l'incrément. SQL Server en option et l'orchestration Aspire (`--aspire`) sont différés à l'incrément 8.
- `hardslice.json` et `.editorconfig` sont générés sous une forme minimale (PB-014). La configurabilité générale des conventions reste en v0.5, les niveaux d'analyse en v0.2.
- L'emplacement de la persistance et des configurations EF Core, issu de la question n° 7 de la spécification, est tranché par PB-009.
- Le choix entre ArchUnitNET et NetArchTest est réalisé dans PB-014.
- Les tests d'intégration font partie de `scripts/check.sh` et `scripts/check.ps1`, qui détectent clairement l'absence de Docker.
- `BookingConfirmed` est levé et enregistré par l'agrégat. Sa publication et ses handlers ne font pas partie de l'acceptation v0.1.
- Chaque règle d'architecture livrée dans cet incrément est livrée avec sa fiche `docs/rules/HSxxx.md`.

### Critères communs à tous les tickets de l'incrément

Ces critères s'ajoutent à l'acceptation propre de chaque ticket :

- Tout ticket qui modifie le template met à jour `scripts/test-template.sh` pour couvrir sa capacité dans la solution générée depuis le paquet local, et l'exécute : tester les sources de `content/hardslice-api` depuis la solution du dépôt ne suffit pas.
- À partir de PB-009, la CI exécute `scripts/demo-hs016-agent-fix.sh prepare`. Tout ticket qui modifie la structure du template ou des slices adapte la fixture PB-008 dans le même changement et garde ce job vert. Depuis PB-049, ce job exécute `scripts/demo-agent-fix.sh verify-reference` sur les fixtures de toutes les règles bloquantes, dans `demos/agent-fix/`.
- `BookingsReferenceTests` reste vert : la référence Bookings compile avec ses dépendances réelles et ne produit aucun HS016.
- `AGENTS.md` et les fiches de règles sont mis à jour dans le ticket qui change la carte, la consigne ou l'exemple qu'ils décrivent.
- Aucun assembly HardSlice n'est chargé au runtime de l'application générée.
- La licence de toute nouvelle dépendance est vérifiée au moment de son introduction.

### Graphe des dépendances

Les tickets sont numérotés dans un ordre d'exécution possible. Le graphe réel autorise le parallélisme suivant :

| Ticket | Dépend de | Peut avancer en parallèle de |
|---|---|---|
| PB-009 | incrément 1 | PB-014 |
| PB-010 | PB-009 | PB-011, PB-012, PB-013, PB-014, PB-015 |
| PB-011 | PB-009 | PB-010, PB-012, PB-013, PB-014, PB-015 |
| PB-012 | PB-009 | PB-010, PB-011, PB-014 |
| PB-013 | PB-009, PB-012 | PB-010, PB-011, PB-014, PB-015 |
| PB-014 | incrément 1 | PB-009 à PB-013 |
| PB-015 | PB-012, PB-014 | PB-010, PB-011, PB-013 |
| PB-016 | PB-010, PB-011, PB-013, PB-015 | aucun |
| PB-017 | PB-016 | aucun |

PB-010, PB-011 et PB-012 modifient tous `Booking` ou `ConfirmBooking` : ce sont des points de fusion, pas des dépendances. Le ticket intégré en second se rebase sur le premier.

### PB-009 : Persister les réservations dans PostgreSQL

**Résultat visible**

L'application générée confirme et annule réellement des réservations dans PostgreSQL, avec le comportement HTTP existant : `POST /bookings`, `POST /bookings/{id}/cancel`. Ses tests d'intégration Testcontainers passent dans la solution générée depuis le paquet local.

**Décision : emplacement de la persistance (résolution de la question n° 7 de la spécification)**

- `Shared/Persistence/` contient l'infrastructure transverse : `AppDbContext`, son enregistrement, la configuration de la connexion et les migrations. `AppDbContext` ne déclare aucun type de module : il applique les configurations découvertes dans l'assembly, et les slices accèdent aux agrégats par `Set<T>()`.
- La configuration EF Core d'un agrégat vit au niveau du module qui l'utilise (`Features/<Module>/<Aggregate>Configuration.cs`, `internal`), hors de toute slice. Ajouter un module ne modifie donc pas `Shared`.
- Compatibilité HS001 : le mapping est entièrement en API fluente hors du Domain. `MyApp.Domain` ne reçoit ni attribut ni référence EF Core.
- Compatibilité HS017 : `Shared` ne référence aucun type de `Features`. Il dépend uniquement du domaine et du framework, dans le dossier autorisé `Persistence`.
- Compatibilité HS016 : la configuration appartient au module, pas à une slice, et aucune slice ne la référence.

**Livrables**

- `AppDbContext`, EF Core et Npgsql dans `src/MyApp`, versions centralisées dans `Directory.Packages.props` du template.
- Configuration EF Core de `Booking` conforme à la décision ci-dessus, sans constructeur public ni setter ajoutés au domaine.
- Migration initiale versionnée, valide après le renommage `MyApp` → nom choisi par `dotnet new`.
- Connexion lue dans `ConnectionStrings`, sans secret de production versionné.
- Outil `dotnet-ef` épinglé dans `.config/dotnet-tools.json`. Les migrations s'appliquent par `dotnet ef database update` ou par la fixture de tests, et l'application ne migre pas la base à son démarrage.
- `ConfirmBooking` et `CancelBooking` utilisent `AppDbContext`. `IBookingStore` et `InMemoryBookingStore` sont supprimés.
- Projet `tests/MyApp.IntegrationTests` (Testcontainers PostgreSQL, hôte web de test, migrations appliquées sur le conteneur), ajouté à `MyApp.slnx` et à `HardSlice.slnx`.
- Tests d'intégration au même chemin que leur slice. Les tests de handlers qui dépendaient du stockage en mémoire deviennent des tests d'intégration, sans fournisseur EF InMemory ni SQLite.
- `scripts/check.sh` et `scripts/check.ps1` exécutent les tests d'intégration après les tests unitaires et d'architecture. Avant cette étape, ils échouent avec un message qui nomme le prérequis si aucun runtime de conteneurs compatible Docker n'est joignable.
- `scripts/test-template.sh` exécute les tests d'intégration de la solution générée par les deux scripts et contient une sonde isolée qui simule un runtime de conteneurs injoignable afin de vérifier le message de prérequis sans désactiver le parcours positif.
- Job CI exécutant `scripts/demo-hs016-agent-fix.sh prepare` depuis un checkout propre. Fixture PB-008 et vérificateur de la démonstration adaptés à la nouvelle forme des slices et aux chemins de tests qu'elle utilise.
- `AGENTS.md` et `docs/rules/HS016.md` ne citent plus `IBookingStore` et donnent un exemple de contrat public de module valide.

**Dépendances**

Incrément 1 terminé.

**Critères d'acceptation**

- Une réservation confirmée par HTTP est relue depuis PostgreSQL par un contexte neuf, et une seconde instance de l'application sur la même base l'annule.
- Annuler deux fois renvoie 400 et l'état persisté reste `Cancelled`. Une réservation inconnue renvoie 404.
- Le modèle EF Core ne contient aucune modification en attente par rapport aux migrations, dans la solution générée.
- `MyApp.Domain` ne référence toujours que la bibliothèque de classes de base : les tests HS001 existants restent verts.
- Aucun type de `Shared` ne référence un type de `Features`. Si PB-014 est intégré, HS017 le vérifie. Sinon, PB-014 en fait un cas d'acceptation.
- Sans runtime de conteneurs joignable, les deux scripts de vérification échouent avec un code non nul et le message de prérequis.
- Les jobs CI build, template et démonstration réussissent. Le job build exécute aussi les tests d'intégration du template.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Invariant de chevauchement (PB-010), événement de domaine (PB-011), médiateur et validation (PB-012), requête `GetBooking` (PB-013).
- SQL Server et Aspire (incrément 8).
- Migration automatique au démarrage, données d'exemple, multi-tenant.
- Test d'architecture HS017 lui-même (PB-014).

### PB-010 : Interdire le chevauchement de deux réservations d'une même salle

**Résultat visible**

`POST /bookings` refuse une réservation dont la période chevauche une réservation confirmée de la même salle avec une réponse 409 `ProblemDetails` qui explique le conflit. L'invariant tient sous concurrence : sur des confirmations simultanées pour un même créneau, une seule réussit.

**Livrables**

- `BookingPeriod.Overlaps` sur des intervalles semi-ouverts `[début, fin)` : deux périodes adjacentes ne se chevauchent pas.
- Règle « pas deux réservations confirmées qui se chevauchent sur la même salle » portée par `MyApp.Domain/Bookings/`. Le handler charge les réservations confirmées de la salle sur la période et les fournit au domaine, sans comparer lui-même de périodes.
- Erreur de domaine dédiée au conflit, traduite en 409. Les autres violations de règles métier restent en 400.
- Contrainte d'exclusion PostgreSQL créée par migration (`btree_gist`, même salle, `tstzrange(début, fin, '[)')` qui se chevauchent, réservations confirmées uniquement).
- Violation de cette contrainte traduite en la même réponse 409, sans exposer l'erreur PostgreSQL.
- Tests unitaires du domaine et tests d'intégration au chemin de `ConfirmBooking`.
- `scripts/test-template.sh` et fixture PB-008 mis à jour si nécessaire.

**Dépendances**

PB-009.

**Critères d'acceptation**

- Domaine : chevauchement partiel, inclusion, égalité et périodes adjacentes couverts. Une réservation annulée ne bloque pas. Une autre salle n'est pas concernée.
- Intégration : un chevauchement séquentiel renvoie 409 et n'écrit aucune ligne. Une période adjacente, une autre salle ou un créneau libéré par une annulation renvoient 201.
- Concurrence : des confirmations simultanées pour le même créneau produisent exactement une réservation et des 409 pour les autres, garanties par la base et non par un verrou applicatif.
- Le modèle EF Core ne contient aucune modification en attente.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Liste des salles libres sur une période, remboursement partiel, équipements et refactorisation de la règle : ce sont des tâches du benchmark v0.4.
- Agrégat `Room`, modification ou déplacement d'une réservation.
- Verrouillage optimiste général.

### PB-011 : Lever `BookingConfirmed` à la confirmation

**Résultat visible**

Confirmer une réservation enregistre un événement `BookingConfirmed` sur l'agrégat. L'exemple Bookings montre ainsi le modèle d'événement de domaine que l'agent recopie.

**Livrables**

- `MyApp.Domain/Bookings/Events/BookingConfirmed.cs` : un `record` nommé au passé, porteur de l'identifiant, de la salle et de la période.
- L'agrégat enregistre les événements qu'il lève et les expose en lecture seule, sans setter public.
- Configuration EF Core qui ignore ces événements : une réservation rechargée n'en contient aucun.
- Tests unitaires du domaine.
- `scripts/test-template.sh` et fixture PB-008 mis à jour si nécessaire.

**Dépendances**

PB-009, pour la configuration EF Core de l'agrégat.

**Critères d'acceptation**

- Une confirmation enregistre exactement un `BookingConfirmed` dont les données correspondent à la réservation.
- Une annulation n'enregistre pas de `BookingConfirmed`.
- Le domaine reste limité à la bibliothèque de classes de base et le modèle EF Core ne contient aucune modification en attente.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- La publication des événements et leurs handlers ne font pas partie de l'acceptation v0.1.
- Outbox, bus de messages, événement d'annulation.
- Analyseur HS009 (v0.2).

### PB-012 : Faire passer les commandes par un médiateur maison avec validation

**Résultat visible**

Les endpoints envoient leurs commandes par `IMediator`. Une commande invalide reçoit un 400 `ValidationProblem` qui nomme les champs fautifs avant d'atteindre son handler. Chaque commande traverse les comportements de validation, de transaction et de logs.

**Livrables**

- `Shared/Messaging/` : `IRequest`, `IRequestHandler`, `IPipelineBehavior`, `IMediator` et leur implémentation, de l'ordre de 100 lignes, sans MediatR ni dépendance runtime HardSlice.
- Distinction explicite entre commandes et requêtes, exploitable par les tests d'architecture.
- `Shared/Behaviors/` : validation par FluentValidation, frontière transactionnelle unique par commande, logs du nom de la requête, de sa durée et de son issue, sans valeurs du contenu.
- `ConfirmBooking` et `CancelBooking` migrés : commande publique, handler, validateur et endpoint `internal`, endpoint qui envoie par `IMediator` et renvoie des `TypedResults`.
- Validateurs `ConfirmBookingValidator` et `CancelBookingValidator`.
- Enregistrement des handlers et validateurs par le module, du médiateur et des comportements par l'hôte.
- Tests unitaires du médiateur, de l'ordre du pipeline et des validateurs. Tests d'intégration des réponses 400.
- `BookingsReferenceTests` compile la référence avec FluentValidation.
- Section « Adding a slice » d'`AGENTS.md` mise à jour : commande ou requête, validateur, handler, endpoint par le médiateur, tests.
- `scripts/test-template.sh` et fixture PB-008 mis à jour.

**Dépendances**

PB-009, pour la frontière transactionnelle sur `AppDbContext`.

**Critères d'acceptation**

- Une commande invalide renvoie 400 avec les champs fautifs, n'atteint pas son handler et n'écrit rien en base.
- Une commande valide est validée, exécutée puis enregistrée dans une seule transaction. Une exception annule la transaction.
- Les comportements s'exécutent dans un ordre déterministe, couvert par un test.
- Les endpoints n'appellent plus aucun handler directement.
- Les comportements HTTP de PB-009, et de PB-010 s'il est intégré, restent inchangés.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Notifications ou publication d'événements par le médiateur.
- MediatR ou toute autre bibliothèque de médiation.
- Test d'architecture HS013 (PB-015) et analyseurs HS003 à HS005 (v0.2).
- Templates `hardslice-command` et `hardslice-query` (v0.3).
- Requête `GetBooking` (PB-013).

### PB-013 : Lire une réservation par une projection

**Résultat visible**

`GET /bookings/{id}` renvoie 200 avec l'identifiant, la salle, la période et le statut de la réservation, ou 404. L'URL `Location` renvoyée par `POST /bookings` mène désormais à une ressource existante.

**Livrables**

- Slice `Features/Bookings/GetBooking/GetBooking.cs` : requête publique, DTO, handler et endpoint `internal`.
- Handler qui lit par `AsNoTracking` et une projection, sans charger l'agrégat ni appeler `SaveChanges`, hors frontière transactionnelle.
- Endpoint mappé dans le groupe du module et renvoyant des `TypedResults`.
- Tests d'intégration au chemin de la slice.
- Carte des slices d'`AGENTS.md` mise à jour.
- `scripts/test-template.sh` mis à jour.

**Dépendances**

PB-009 pour la persistance, PB-012 pour le médiateur.

**Critères d'acceptation**

- Une réservation confirmée est lue à l'URL `Location` renvoyée par sa création.
- Une réservation annulée est lue avec le statut `Cancelled`.
- Un identifiant inconnu renvoie 404.
- La requête ne suit aucune entité dans le contexte EF Core, ce qui est vérifié par un test.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Liste, recherche, pagination et salles libres.
- Cache.
- Analyseur HS006 (v0.2).

### PB-014 : Bloquer les violations de frontières par des tests d'architecture

**Résultat visible**

Dans une application générée, une violation de HS001, HS012, HS016 ou HS017 fait échouer `dotnet test` et les deux scripts de vérification. Le message nomme le symbole fautif, la règle, la correction attendue et la fiche. La solution générée contient un `hardslice.json` et un `.editorconfig` minimaux.

**Livrables**

- Choix entre ArchUnitNET et NetArchTest, évalué sur la maintenance, la licence, l'expressivité des règles de ce ticket et la durée des tests sur la solution générée. Le choix et son évaluation sont consignés dans ce ticket à sa livraison.
- `hardslice.json` minimal à la racine générée : style `slices` et dossiers autorisés de `Shared` (par défaut `Messaging`, `Persistence`, `Behaviors`) lus par HS017. Un fichier absent ou invalide fait échouer les tests d'architecture avec un message explicite.
- `.editorconfig` minimal déclarant la sévérité `error` de HS016, sans autre règle HS ni niveau d'analyse.
- Tests d'architecture dans `tests/MyApp.ArchitectureTests` :
  - HS001 : le Domain ne dépend d'aucun autre projet, ni d'EF Core, ni d'ASP.NET Core, ni de la DI.
  - HS012 : un module n'utilise que le contrat public d'un autre module, tel que HS016 le définit.
  - HS016 : aucun type d'une slice n'utilise un type d'une autre slice dans l'assembly compilé, et les handlers, validateurs et endpoints sont `internal`.
  - HS017 : `Shared` ne dépend jamais de `Features` et ne contient que les dossiers autorisés par `hardslice.json`.
- Messages en anglais au format de HS016 : symbole fautif, règle en une phrase, correction attendue, `Doc: 'docs/rules/HSxxx.md'`.
- Fiches `docs/rules/HS001.md`, `HS012.md` et `HS017.md`, et `HS016.md` complétée par sa partie test d'architecture, avec les mêmes sections que la fiche HS016.
- `AGENTS.md` : édition de `hardslice.json` et de `.editorconfig` ajoutée aux contournements interdits.
- `scripts/test-template.sh` : une violation semée par règle dans l'application générée, avec un échec attendu des deux scripts, le message de la règle et une fiche existante. La sonde HS012 est une violation que l'analyseur HS016 ne couvre pas.

**Décision : bibliothèque des tests d'architecture (résolution de la question n° 1 de la spécification)**

ArchUnitNET (`TngTech.ArchUnitNET` 0.13.4) est retenu, référencé par `tests/MyApp.ArchitectureTests` seulement. Évaluation faite à la livraison, le 29 octobre 2026 :

- Maintenance : ArchUnitNET publie régulièrement (0.13.3 en mars 2026, 0.13.4 en août, 0.13.5 en octobre), porté par TNG Technology Consulting. NetArchTest.Rules n'a plus de version depuis la 1.3.2 de mai 2021. Son fork NetArchTest.eNhancedEdition (1.4.5, juin 2025) repose sur un seul mainteneur.
- Licence : ArchUnitNET est sous Apache-2.0, ses dépendances (Mono.Cecil, Newtonsoft.Json, CycleDetection, JetBrains.Annotations) sous MIT. NetArchTest est sous MIT. Les deux conviennent : la dépendance reste dans un projet de tests et n'est jamais chargée au runtime de l'application.
- Expressivité : chaque message doit nommer le symbole fautif et le type qu'il utilise. ArchUnitNET expose, pour chaque type, ses dépendances (signatures, corps de méthodes, arguments génériques, attributs) avec leur cible, et rattache les types générés par le compilateur (lambdas, machines à états async) au type qui les déclare. HS001, HS012, HS016 et HS017 s'écrivent comme des requêtes sur ce graphe, au format de message de HS016. NetArchTest répond à « ce type dépend-il de ce namespace ? » sans dire par quelle dépendance : « aucune slice n'utilise une autre slice » demanderait un prédicat par paire de slices, et retrouver la cible des règles personnalisées sur Mono.Cecil.
- Durée, mesurée sur l'application du template : ArchUnitNET charge les deux assemblies en 450 ms environ à froid (50 ms à chaud), NetArchTest en 45 ms environ. Le projet de tests d'architecture initial (21 tests, avant la revue) s'exécutait en moins de 2 s, surtout le démarrage de l'hôte de tests : l'écart n'est pas déterminant.

La bibliothèque fournit le graphe des dépendances. Son API fluente et ses messages ne sont pas utilisés, pour garder le format HardSlice. La 0.13.4 est préférée à la 0.13.5, publiée trois jours avant la livraison.

La revue a mis en évidence deux omissions du graphe : les types nommés uniquement dans les clauses `catch` et les dépendances d'attributs d'assembly. Les premières sont ajoutées par réflexion sur les corps des méthodes et constructeurs, en rattachant les types générés (async, itérateurs, lambdas) à leur déclarant. Les secondes restent couvertes par le contrôle des références de l'assembly Domain. La visibilité des handlers, validateurs et endpoints est vérifiée sur toute la chaîne des types déclarants, y compris les types imbriqués `protected` et `protected internal`. HS017 inclut également les types directement dans le namespace racine `Features`. Des sondes de non-régression couvrent ces quatre cas dans les deux scripts de vérification.

**Dépendances**

Incrément 1 terminé. Le ticket peut avancer en parallèle de PB-009 à PB-013.

**Critères d'acceptation**

- L'application générée passe toutes les règles sans exception ni suppression.
- Chaque sonde fait échouer les deux scripts avec le diagnostic attendu et une fiche existante au chemin annoncé.
- La disposition de persistance de PB-009, dès qu'elle est intégrée, passe HS001 et HS017 sans dossier ni exception supplémentaires.
- Un `hardslice.json` absent ou invalide produit un échec explicite.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- HS002 et le mode couches (v0.5).
- Nouveaux analyseurs, autres sévérités HS et niveaux d'analyse (v0.2).
- `dotnet hardslice check` et `explain` (v0.2).
- Clés de `hardslice.json` pour les modules, les chemins ou les couches, et configurabilité générale (v0.5).
- HS000 (v0.3).

### PB-015 : Bloquer les slices sans validateur ni tests

**Résultat visible**

Dans une application générée, une commande paramétrée sans validateur, un handler de commande sans tests ou une slice sans dossier de tests au même chemin fait échouer `dotnet test` et les deux scripts de vérification, avec un message réparable et sa fiche.

**Livrables**

- Tests d'architecture :
  - HS013 : toute commande qui a des paramètres a un validateur.
  - HS014 : tout handler de commande a au moins un test au chemin de sa slice, dans `MyApp.Tests` ou `MyApp.IntegrationTests`.
  - HS018 : les tests de `Features/<Module>/<Slice>/` sont au même chemin dans `tests/`. Une slice sans dossier de tests et un dossier de tests sans slice correspondante sont signalés.
- Messages au format de PB-014.
- Fiches `docs/rules/HS013.md`, `HS014.md` et `HS018.md`.
- `scripts/test-template.sh` : une violation semée par règle, avec un échec attendu des deux scripts.

**Livraison**

HS013 lit l'assembly compilé : une commande est un type concret qui implémente `ICommand<T>`, ses paramètres sont ses propriétés et champs publics d'instance, son validateur un type concret qui implémente `IValidator<T>`. Les arguments et contraintes génériques sont vérifiés : un validateur spécialisé ou plus contraint ne couvre pas toute une commande générique. L'enregistrement du validateur reste prouvé par le test d'intégration d'une requête invalide.

HS014 et HS018 lisent les sources des tests sur le disque plutôt que les assemblies de tests, que le projet de tests d'architecture ne construit ni ne référence : un assembly périmé masquerait un test supprimé. Un test est une méthode marquée `[Fact]`, `[Theory]` ou un attribut xUnit nommé comme eux, lue dans l'arbre syntaxique de `Microsoft.CodeAnalysis.CSharp` 5.0.0, la version du dépôt. Sa licence MIT a été vérifiée à son introduction. La dépendance reste dans `tests/MyApp.ArchitectureTests`. Les slices de HS018 sont les dossiers `Features/<Module>/<Slice>/` du disque et les namespaces de l'assembly compilé.

HS014 analyse les branches conditionnelles avec les symboles de chaque projet de tests : framework, `DefineConstants` propres au projet et configuration Debug/Release. `Directory.Build.targets` les transmet aux métadonnées de l'assembly d'architecture au build, avec les fichiers `Compile` évalués par MSBuild : les sources exclues ne comptent pas. Les alias d'attributs sont résolus selon leur portée (namespace, fichier ou projet), y compris les alias globaux générés par le SDK. Les fichiers restent lus sur le disque : un fichier supprimé ne compte pas via un ancien assembly. L'inventaire doit être reconstruit après modification des entrées du projet.

**Dépendances**

PB-012 pour l'identification des commandes, handlers et validateurs. PB-014 pour la bibliothèque, le format des messages et des fiches.

**Critères d'acceptation**

- L'exemple Bookings passe les trois règles. HS014 et HS018 acceptent des tests situés dans `MyApp.Tests` comme dans `MyApp.IntegrationTests`.
- Chaque sonde fait échouer les deux scripts avec le diagnostic attendu et une fiche existante.
- `GetBooking`, qu'il soit intégré avant ou après ce ticket, est soumis à HS018. En tant que requête, il reste explicitement hors du périmètre de HS013 et HS014.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Mesure de couverture ou de qualité des tests.
- Analyseurs HS004 et HS015 (v0.2).
- Exécution des seuls tests de la slice touchée par les hooks (v0.3).

### PB-016 : Générer une application vide avec `--no-sample`

**Résultat visible**

`dotnet new hardslice-api --no-sample` génère une solution sans module Bookings, qui compile et dont les tests unitaires, d'architecture et d'intégration ainsi que les deux scripts de vérification sont verts.

**Livrables**

- Option `--no-sample` du template, désactivée par défaut.
- Exclusion du domaine Bookings, du module `Features/Bookings`, de leurs tests et des migrations de l'exemple.
- Conservation de `Shared/Messaging`, `Shared/Persistence` sans configuration d'agrégat, `Shared/Behaviors`, `hardslice.json`, `.editorconfig`, des tests d'architecture et des scripts.
- Aucun projet de tests vide : chaque projet conservé exécute au moins un test pertinent, par exemple le démarrage de l'application sur PostgreSQL.
- `AGENTS.md` généré sans module dans sa carte et avec la marche à suivre pour un premier module.
- `scripts/test-template.sh` génère et vérifie les deux variantes.

**Livraison**

`--no-sample` est le paramètre booléen `NoSample` de `template.json`, nommé pour la ligne de commande par `dotnetcli.host.json`. Il exclut le domaine `Bookings`, le module `Features/Bookings`, les migrations, les tests unitaires et d'intégration de l'exemple, et `TransactionBehaviorTests`, qui a besoin de l'agrégat `Booking`. `Program.cs` et `AGENTS.md` portent les seules conditions du moteur de templates. Écrites `#if (!NoSample)`, celles de `Program.cs` restent vraies pour le compilateur : la solution du dépôt compile la variante par défaut, la variante vide n'est compilée que par `scripts/test-template.sh`. `TemplatePackageTests` vérifie `AGENTS.md` dans chacune des deux variantes.

Dans la variante vide, `MyApp.Tests` garde les tests de `Shared/Messaging` et `Shared/Behaviors`. `MyApp.IntegrationTests` garde `MigrationsTests`, qui échoue dès qu'un premier agrégat est mappé sans sa migration, et reçoit `ProgramTests`, présent dans les deux variantes : l'application démarre en Development, ce qui valide ses enregistrements, répond en HTTP et trouve sa base PostgreSQL migrée. Les tests d'architecture et leurs propres tests prennent leurs exemples dans un module fictif `Orders`. Les fiches `docs/rules/` gardent leurs exemples Bookings : elles documentent les règles, pas l'application générée.

`scripts/test-template.sh` génère `Blank` avec `--no-sample` depuis le même paquet. Il vérifie qu'aucun fichier hors `docs/rules/` ne mentionne Bookings, que les chemins cités par `AGENTS.md` existent, que les deux scripts et `dotnet ef migrations has-pending-model-changes` passent et que chaque projet de tests exécute les tests de la fondation. Il sème ensuite un premier module fautif : HS016 (analyseur et test d'architecture), HS018, HS013, HS014, HS017 et HS001 font échouer les deux scripts.

**Dépendances**

PB-010, PB-011 et PB-013 pour l'exemple complet à exclure. PB-015, et par lui PB-014, pour l'ensemble des règles v0.1 à vérifier sur une application vide.

**Critères d'acceptation**

- Les deux variantes passent les deux scripts de vérification depuis le paquet local.
- La variante vide ne contient aucune référence à Bookings dans son code, ses tests, ses migrations ou sa carte.
- Une violation semée dans la variante vide fait toujours échouer au moins une règle d'architecture et l'analyseur HS016 : les règles ne passent pas faute de cible.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Template `hardslice-module` et génération d'un premier module (v0.3).
- Options `--aspire` et SQL Server (incrément 8).

### PB-017 : Documenter le template v0.1 et le valider depuis un checkout propre

**Résultat visible**

Un nouvel utilisateur suit le `README.md` du dépôt pour construire le paquet local, générer une application avec ou sans exemple, appliquer les migrations sur PostgreSQL, lancer l'API et exécuter la vérification. La CI prouve tout le contrat v0.1 depuis des runners neufs.

**Livrables**

- `README.md` à la racine du dépôt, en anglais : rôle de HardSlice, statut v0.1 en préversion locale, prérequis (.NET SDK épinglé, runtime de conteneurs compatible Docker, PowerShell pour `check.ps1`), installation du paquet local, `dotnet new hardslice-api` et `--no-sample`, exécution de l'application, vérification, règles livrées et lien vers leurs fiches, limites connues.
- `LICENSE` MIT.
- `AGENTS.md` du template final et cohérent, de moins de 150 lignes : carte `ConfirmBooking`, `CancelBooking`, `GetBooking` et contrat public du module, ajout d'une slice, vérification avec Docker, règles HS001, HS012 à HS014 et HS016 à HS018 et leurs fiches.
- `scripts/test-template.sh` exécute le parcours documenté sur la solution générée : restauration des outils, application des migrations sur un conteneur PostgreSQL, démarrage de l'API, création puis lecture d'une réservation.
- README de la démonstration PB-008 exact pour le template v0.1.
- CI : jobs build, template et démonstration, chacun depuis un checkout neuf, sans cache ni état hérité d'un autre job.

**Livraison**

Le `README.md` décrit le parcours d'un nouvel utilisateur en cinq étapes : construction des deux paquets dans `artifacts/packages` et installation du template, `nuget.config` dont la correspondance de sources réserve les paquets `HardSlice.*` au dossier local, génération avec ou sans exemple, vérification par les deux scripts et démarrage de l'API (PostgreSQL dans un conteneur publié sur 127.0.0.1 seulement, attente bornée à 60 secondes de `pg_isready` en TCP dans le conteneur, `dotnet tool restore`, `dotnet ef database update`, `dotnet run` en Development, réservation créée puis relue avec `curl`). Le paquet garde la version fixe 0.1.0 : le README indique comment réinstaller le template et vider le dossier global des paquets NuGet après une reconstruction.

`scripts/generate-app.sh` exécute les étapes 1 et 2 avec les mêmes commandes et le même `nuget.config`, isolés dans le dossier de travail (flux, ruche de templates, dossier des paquets). `scripts/test-template.sh` exécute les étapes 3 et 4 sur les deux variantes : un seul conteneur `postgres:18-alpine` sur un port libre de 127.0.0.1, attendu par la même commande que le README, la chaîne de connexion générée avec ce port, l'API sur un port libre. Avec l'exemple, la réservation du README est créée (201 et `Location`), relue (200) puis refusée en double (409). Sans exemple, l'API démarre sur sa base créée par `dotnet ef database update` et répond 404. Le script vérifie aussi que la solution générée par défaut contient les livrables v0.1 de la spécification, contrainte d'exclusion PostgreSQL comprise.

`ReadmeTests` vérifie que les liens relatifs du README existent et que sa table des règles cite exactement les fiches livrées par le template. `AGENTS.md` nomme `BookingsModule` comme contrat public du module, conformément à HS012 et HS016, et reçoit une section « Running the API ». Il compte 118 lignes générées avec l'exemple et 125 sans. Le README de la démonstration PB-008 précise ce qui distingue la trace enregistrée du template v0.1. La CI déclare l'absence de cache (`cache: false`) et ne conserve pas les identifiants du checkout.

**Dépendances**

PB-016, et par lui PB-009 à PB-015.

**Critères d'acceptation**

- Chaque commande du parcours de démarrage du README est exécutée par `scripts/test-template.sh` ou par la CI.
- Les trois jobs CI sont verts sur `main`.
- Tous les livrables v0.1 de la spécification sont présents dans la solution générée par défaut.

**Vérification**

```text
dotnet restore
dotnet build --no-restore
dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

**Exclusions**

- Publication NuGet en préversion (v0.2) ou stable (v1.0), site de documentation (v1.0).
- `CLAUDE.md`, `GEMINI.md`, `.github/copilot-instructions.md`, skills et hooks (v0.3).
- Azure Pipelines (v1.0).
- Rendre le dépôt public, qui reste une action du mainteneur.
- Nouveau run d'agent enregistré pour la démonstration PB-008.

### Définition de fini

L'incrément est terminé lorsque PB-009 à PB-017 sont satisfaits depuis un checkout propre et que les jobs CI build, template et démonstration sont verts sur `main`. Concrètement :

- La solution du dépôt passe `dotnet restore`, `dotnet build --no-restore` et `dotnet test --no-build`, tests d'intégration compris.
- `scripts/test-template.sh` génère depuis le paquet local la variante par défaut et la variante `--no-sample`, les vérifie avec `scripts/check.sh` et `scripts/check.ps1`, exécute le parcours documenté, détecte l'absence de Docker, et prouve que HS001, HS012, HS013, HS014, HS016, HS017 et HS018 échouent sur leur sonde avec une fiche existante.
- `scripts/demo-hs016-agent-fix.sh prepare` reproduit le diagnostic HS016 attendu sur le template v0.1.
- La solution générée par défaut contient les livrables v0.1 de la spécification : module Bookings avec agrégat `Booking`, objet valeur `BookingPeriod`, événement `BookingConfirmed`, invariant de chevauchement garanti par PostgreSQL, slices `ConfirmBooking`, `CancelBooking` et `GetBooking`, tests unitaires, d'intégration et d'architecture, `hardslice.json`, `.editorconfig`, `AGENTS.md`, `scripts/check.sh` et `scripts/check.ps1`.

Aucune porte documentaire supplémentaire ne s'applique.

## 4. Incrément 3 terminé : Analyseurs v0.2

Statut : PB-018 à PB-032 terminés le 02/11/2026. PB-033 n'est pas publié seul : sa publication est reprise par PB-051, qui publie une seule préversion, `0.3.0-preview.1`.

### Résultat attendu

> Dans une solution générée par `dotnet new hardslice-api`, avec ou sans Bookings, `dotnet build` arrête chaque dérive principale par un diagnostic HS qui porte son propre identifiant : accès direct à la base depuis un endpoint, slice mal formée, handler de commande qui renvoie une entité, handler de requête qui suit ou écrit, état d'entité modifiable de l'extérieur, référence directe entre agrégats, événement qui n'est pas un `record`, lecture de l'horloge système, appel bloquant ou `async void`, endpoint hors de sa slice. Chaque règle a sa fiche, ses tests et sa place dans un niveau d'analyse. `dotnet hardslice check` et `dotnet hardslice explain` sont livrés par un outil local épinglé à la version des analyseurs. Les paquets `0.2.0-preview.1` sont publiés sur NuGet.org.

### Arbitrages de l'incrément

Décisions du mainteneur du 30/10/2026, reportées dans la [spécification](specifications.md) et le [plan](plan.md) :

- **Classification par contrats applicatifs.** Le Domain généré déclare `IEntity` et `IAggregateRoot : IEntity`, à côté d'`IDomainEvent`. Ces interfaces appartiennent à l'application : aucun paquet HardSlice n'est requis au runtime. Les analyseurs reconnaissent les contrats par leur nom de métadonnée et leur assembly déclarant, jamais par leur nom simple. Une propriété `Id` ne classe jamais un type.
- **HS010 et HS011 sont des analyseurs HardSlice ciblés.** `BannedApiAnalyzers` n'est pas utilisé : il produirait `RS0030` pour les deux règles, qu'on ne pourrait alors ni configurer, ni supprimer, ni compter séparément. HardSlice n'ajoute aucun autre analyseur qui signalerait les mêmes appels.
- **HS009 vérifie la structure, HS019 le nommage.** `record` et `IDomainEvent` sont vérifiés de façon fiable par HS009. Le temps passé du nom est une convention : HS019 la signale comme suggestion, jamais comme erreur.
- **Diagnostics de configuration HS900 à HS902.** Ils signalent une classification impossible, au lieu de laisser une règle se taire.
- **Niveaux d'analyse.** `Minimum`, `Recommended` et `All` activent ou désactivent des règles. Ils ne changent jamais la sévérité d'une règle active.
- **Messages.** Pas de `CodeFixProvider` en v0.2. Pas de référence `Skill:` avant la livraison de la skill en v0.3.
- **Outil.** `dotnet hardslice check` porte la vérification. `scripts/check.sh` et `scripts/check.ps1` deviennent des lanceurs minces. Les diagnostics restent produits par `dotnet build` seul.

### Contrats communs aux analyseurs

Ces contrats s'appliquent à tous les tickets de règle. Le premier ticket intégré qui en a besoin les met en place. Les suivants les réutilisent.

**Cartographie des slices et classification des types sont séparées.** `SliceMap` reste fondé sur les espaces de noms `<Assembly>.Features.<Module>.<Slice>` de la compilation analysée. La classification (`DomainModel`, PB-018) travaille sur les symboles, y compris ceux des assemblies référencés : un handler de `MyApp` reconnaît `Booking` de `MyApp.Domain` compilé à part. Aucun analyseur ne charge la solution entière.

**Où chaque règle s'exécute.** Une règle sur la déclaration d'un type (HS007, HS008, HS009, HS019) s'exécute dans la compilation qui déclare ce type, donc HS007 dans celle du Domain. Les autres règles (HS003 à HS006, HS010, HS011, HS015, HS902) s'exécutent dans la compilation du code examiné et lisent les symboles référencés.

**Projets de tests.** Les règles HS003 à HS011, HS015, HS019 et HS900 à HS902 ne s'appliquent pas aux projets dont `IsTestProject` vaut `true`. HS016 garde son comportement actuel.

**Lecture de la configuration.** Le paquet `HardSlice.Analyzers` livre `build/HardSlice.Analyzers.props` et `build/HardSlice.Analyzers.targets`, importés par la `GlobalPackageReference` du template (actifs `Build` inclus). Ils ajoutent le `hardslice.json` le plus proche au-dessus du projet comme `AdditionalFiles` et exposent `IsTestProject`, `MSBuildProjectDirectory` et `HardSliceAnalysisMode` par `CompilerVisibleProperty`. La lecture de `hardslice.json` doit fonctionner dans tous les hôtes du compilateur : un analyseur `netstandard2.0` ne peut pas compter sur le chargement de `System.Text.Json` dans chacun d'eux. Le moyen de lecture est choisi en proportion du format attendu, petit et fermé, sans imposer un parseur JSON généraliste. Une entrée hors de ce format est rejetée par HS900, qui nomme la clé en cause. Les tests couvrent le fichier absent, le JSON invalide, la clé inconnue et la valeur mal formée.

**Format des messages.** Une ligne en anglais : `HSxxx: <symbole fautif et sa position architecturale>. <règle en une phrase>. Fix: <correction>. Skill: <skill>. Doc: 'docs/rules/HSxxx.md'.`, comme HS016 (`Skill:` depuis PB-044) : le chemin entre apostrophes et le point final satisfont RS1032, qui exige qu'un message de plusieurs phrases se termine par un point (PB-018). La fiche contient : pourquoi, mauvais exemple, bon exemple, contournements interdits et ce que la règle ne détecte pas.

**Livrables de chaque ticket de règle**, dans le même changement :

- Descripteur dans `AnalyzerReleases.Unshipped.md`.
- Fiche `docs/rules/HSxxx.md` dans le template, ligne de la table des règles du `README.md` (vérifiée par `ReadmeTests`) et de `AGENTS.md`, qui reste sous 150 lignes.
- Tests dans `HardSlice.Analyzers.Tests` : cas conformes, cas fautifs, cas génériques et, lorsque la règle lit un symbole d'un autre projet, montage application + Domain réellement séparé (Domain compilé à part et référencé en métadonnées).
- `BookingsReferenceTests` vert : la référence ne produit aucun diagnostic HS.
- `scripts/test-template.sh` : une sonde par règle, dans la variante Bookings et dans la variante `--no-sample` dès que la règle y a une cible. Les sondes existantes restent. La sonde d'une règle bloquante fait échouer `check.sh` et `check.ps1` avec le message attendu et une fiche existante. La sonde de HS019, non bloquante, vérifie qu'avec la configuration livrée le build et les deux scripts réussissent et que la suggestion HS019 figure dans le journal SARIF du compilateur (`ErrorLog`).
- Ligne de la règle dans la matrice des niveaux d'analyse si PB-020 est intégré, sinon PB-020 l'ajoute.
- Mesure de performance enregistrée dès que PB-019 est intégré, seuils respectés.

### Contrats déclarés dans `hardslice.json`

PB-018 ajoute une section `contracts` au fichier généré. Chaque valeur est un nom de métadonnée suivi de l'assembly qui doit le déclarer :

```json
{
  "style": "slices",
  "contracts": {
    "entity": "MyApp.Domain.IEntity, MyApp.Domain",
    "aggregateRoot": "MyApp.Domain.IAggregateRoot, MyApp.Domain",
    "domainEvent": "MyApp.Domain.IDomainEvent, MyApp.Domain",
    "command": "MyApp.Shared.Messaging.ICommand`1, MyApp",
    "query": "MyApp.Shared.Messaging.IQuery`1, MyApp",
    "requestHandler": "MyApp.Shared.Messaging.IRequestHandler`2, MyApp"
  },
  "shared": {
    "allowedFolders": ["Messaging", "Persistence", "Behaviors"]
  }
}
```

L'assembly déclarant est nécessaire : il distingue un contrat absent d'un contrat simplement invisible. La compilation de `MyApp.Domain` ne référence pas `MyApp` et ne voit donc pas `ICommand<T>`. Ce n'est pas une erreur. Si la compilation de `MyApp` ne le trouve plus, c'en est une. Un contrat est **requis** dans toute compilation qui est son assembly déclarant ou le référence. Les types de bibliothèque utilisés par les règles (`IValidator<T>` de FluentValidation, `DbContext` et `DbSet<T>` d'EF Core, `IResult` et `HttpResults` d'ASP.NET Core) sont reconnus par leur symbole et ne sont pas configurables.

La configurabilité générale des conventions reste en v0.5 : ce fichier déclare des contrats, il ne permet pas encore de renommer `Features` ni de décrire une architecture en couches.

### Prérequis de la préversion NuGet

Identifiés dès le démarrage de l'incrément. Le développement et la validation locale des paquets n'en dépendent pas : seul PB-033 les exige.

- Compte NuGet.org du mainteneur, disponibilité vérifiée des identifiants `HardSlice.Analyzers`, `HardSlice.Templates` et `HardSlice.Tool`, réservation du préfixe `HardSlice.` demandée.
- Publication de confiance NuGet.org (OIDC GitHub) configurée pour le dépôt, ou à défaut clé d'API limitée au push de `HardSlice.*`, stockée dans un environnement GitHub protégé `nuget` avec approbation du mainteneur.
- Dépôt GitHub public avant toute publication sur NuGet.org : les liens des paquets vers le code, les fiches et la documentation doivent être utilisables. Ce prérequis ne bloque ni la construction ni la validation des paquets sur la source locale (PB-032).
- Version `0.2.0-preview.1`, remplacée le 03/11/2026 par `0.3.0-preview.1`, la seule préversion publiée (PB-051).

### Graphe des dépendances

| Ticket | Dépend de | Peut avancer en parallèle de |
|---|---|---|
| PB-018 | incrément 2 | PB-019 à PB-024, PB-032 |
| PB-019 | incrément 2 | tous (mesure ensuite chaque ticket de règle) |
| PB-020 | incrément 2 | tous (point de fusion avec chaque ticket de règle) |
| PB-021 | incrément 2 | tous les tickets de règle |
| PB-022 (HS003) | incrément 2 | tous |
| PB-023 (HS015) | incrément 2 | tous |
| PB-024 (HS011) | incrément 2 | tous |
| PB-025 (HS010) | PB-018 | PB-026 à PB-031 |
| PB-026 (HS004) | PB-018 | PB-025, PB-027 à PB-031 |
| PB-027 (HS005) | PB-018 | PB-025, PB-026, PB-028 à PB-031 |
| PB-028 (HS006) | PB-018 | PB-025 à PB-027, PB-029 à PB-031 |
| PB-029 (HS007) | PB-018 | PB-025 à PB-028, PB-030, PB-031 |
| PB-030 (HS008) | PB-018 | PB-025 à PB-029, PB-031 |
| PB-031 (HS009, HS019) | PB-018 | PB-025 à PB-030 |
| PB-032 | PB-021 | tous les tickets de règle |
| PB-033 | PB-018 à PB-032, prérequis NuGet | aucun |

```text
incrément 2 ─┬─ PB-018 classification ──┬─ PB-025 HS010
             │                          ├─ PB-026 HS004
             │                          ├─ PB-027 HS005
             │                          ├─ PB-028 HS006
             │                          ├─ PB-029 HS007
             │                          ├─ PB-030 HS008
             │                          └─ PB-031 HS009, HS019
             ├─ PB-022 HS003
             ├─ PB-023 HS015
             ├─ PB-024 HS011
             ├─ PB-019 performance (mesure chaque règle)
             ├─ PB-020 niveaux d'analyse (point de fusion des règles)
             └─ PB-021 outil ── PB-032 paquets locaux
                                          └─ (tout) ── PB-033 publication
```

L'outil ne bloque aucune règle : `explain` embarque toutes les fiches présentes au moment du pack. PB-027 et PB-028 partagent l'analyse « ce type contient-il une entité » : le premier intégré la livre, le second la réutilise.

### PB-018 : Classer les types du domaine et de la messagerie par leurs contrats

**Résultat observable**

Le Domain généré déclare `IEntity` et `IAggregateRoot`, `Booking` implémente `IAggregateRoot`, et `hardslice.json` déclare les contrats. Retirer un contrat requis, rendre un type ambigu ou mapper un type du Domain sans contrat fait échouer `dotnet build` avec HS900, HS901 ou HS902.

**Périmètre**

- `src/MyApp.Domain/IEntity.cs` et `IAggregateRoot.cs` dans les deux variantes du template, documentés dans `AGENTS.md`.
- `Booking : IAggregateRoot`.
- Section `contracts` de `hardslice.json`. `HardSliceConfiguration` des tests d'architecture l'accepte et valide sa forme.
- Props et targets du paquet décrits dans les contrats communs.
- `DomainModel` : résolution des contrats dans la compilation et ses références, implémentation directe ou héritée (classe de base, interface dérivée), types génériques construits ramenés à leur définition.
- Trois diagnostics de configuration et leurs fiches.

Un type est une **entité** s'il implémente le contrat `entity`, une **racine d'agrégat** s'il implémente `aggregateRoot`, un **événement de domaine** s'il implémente `domainEvent`, une **commande** ou une **requête** s'il implémente `command` ou `query`, un **handler** s'il implémente `requestHandler`. Ces catégories ne reposent sur aucune autre heuristique.

**Diagnostics de configuration**

HS900, configuration inutilisable. Signalé une fois par compilation, uniquement si une règle active a besoin de l'élément en cause :

- `hardslice.json` introuvable ou invalide.
- Clé de `contracts` absente ou mal formée.
- Contrat requis (au sens ci-dessus) introuvable dans son assembly déclarant.
- Incohérence entre contrats : `aggregateRoot` ne dérive pas de `entity`, deux clés désignent le même type.

HS901, classification ambiguë, signalé sur la déclaration du type :

- Type à la fois entité et événement de domaine.
- Type à la fois commande et requête.
- Type à la fois entité et requête ou commande.

HS902, type soumis à la classification mais non classifiable. Un type est soumis à la classification lorsqu'il est déclaré dans l'assembly du contrat `entity` et qu'il est mappé comme entité EF Core par l'une de ces formes :

- Argument de type d'une implémentation d'`IEntityTypeConfiguration<T>`.
- `T` d'une propriété `DbSet<T>` d'un type dérivé de `DbContext`.
- Appel générique `ModelBuilder.Entity<T>()`.

S'il n'implémente pas `entity`, HS902 est signalé sur la forme de mapping, dans la compilation qui la contient.

**Ce qui reste indétectable**, documenté dans les fiches HS902 et HS007 :

- Entité mappée par convention (découverte par navigation), par `Entity(typeof(T))` ou par nom.
- Type possédé (`OwnsOne`, `OwnsMany`) et type complexe (`ComplexProperty`) : HS902 ne les soumet pas à la classification. Un type possédé peut être un objet valeur ou une entité enfant. HardSlice ne le déduit pas du mapping, et seuls `IEntity` et `IAggregateRoot` font autorité. Une entité enfant possédée qui n'implémente pas `IEntity` échappe donc à HS005, HS007 et HS008 sans diagnostic.
- Entité non persistée qui n'implémente aucun contrat.
- Mapping dans un projet qui n'utilise pas les analyseurs HardSlice.

**Dépendances**

Incrément 2.

**Cas conformes**

- Bookings généré : `Booking : IAggregateRoot`, `BookingPeriod` en type complexe, aucun diagnostic.
- `BookingLine : IEntity` mappé par `OwnsMany(booking => booking.Lines)` : aucun HS902, et l'entité reste couverte par HS005, HS007 et HS008 grâce à son contrat.
- Variante `--no-sample` : contrats présents, aucune entité, aucun diagnostic.
- `MyApp.Domain` compilé seul : les contrats de messagerie, invisibles, ne sont pas requis.

**Cas fautifs**

- `IEntity` supprimé : HS900 dans `MyApp.Domain` et dans `MyApp`, puisque HS901 et HS902 en dépendent.
- `contracts.command` renommé : HS900 dans `MyApp` seulement.
- `Room` configuré par `RoomConfiguration : IEntityTypeConfiguration<Room>` sans `IEntity` : HS902.
- Type qui implémente `IAggregateRoot` et `IDomainEvent` : HS901.

**Génériques et inter-assemblies**

- Contrat implémenté par une classe de base générique `Entity<TId> : IEntity`.
- Interface applicative dérivée `IAuditedEntity : IEntity`.
- Domain référencé en métadonnées et en référence de projet.
- Type homonyme `IEntity` d'un autre espace de noms ou d'un autre assembly : ignoré.

**Sévérité et diagnostic**

HS900, HS901 et HS902 en `error`, dans tous les niveaux d'analyse, lorsqu'une règle active en dépend.

```text
HS902: 'Room' is mapped as an EF Core entity by 'RoomConfiguration' but implements neither 'IEntity' nor 'IAggregateRoot'. HardSlice classifies domain types only through these contracts. Fix: implement IAggregateRoot if 'Room' is the root of its aggregate, IEntity otherwise. Doc: 'docs/rules/HS902.md'.
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-019 : Mesurer le coût des analyseurs sur un build incrémental réel

**Résultat observable**

`scripts/measure-analyzers.sh` produit un rapport de durées avec et sans analyseurs HardSlice sur une fixture documentée. Le job CI `performance` échoue si un seuil est dépassé.

**Périmètre**

- Fixture générée depuis le paquet local : application `PerfApp` avec Bookings et 20 modules synthétiques de 10 slices chacun, agrégats compris, produits par un script déterministe.
- Variante sans analyseurs : copie de la fixture dont un `Directory.Build.targets` retire les éléments `Analyzer` du paquet `HardSlice.Analyzers`. Aucune propriété de désactivation n'est ajoutée au paquet.
- Scénarios, chacun avec et sans analyseurs :
  - A : build incrémental après modification du corps d'une méthode d'une slice.
  - B : build incrémental après modification de l'API publique d'un agrégat du Domain, qui recompile les projets dépendants.
  - C : build complet `--no-incremental`, comme référence.
- Un build sans changement n'est pas mesuré : il peut ne rien analyser.
- Une exécution de chauffe, puis cinq exécutions mesurées, médiane retenue, serveur de compilation actif.
- `-p:ReportAnalyzer=true` en complément, pour expliquer le coût de chaque analyseur, mais seuls les seuils sur la durée totale font foi.
- Rapport `docs/performance/analyzers.md` : SDK effectif (`dotnet --version`), runner, nombre de cœurs, mémoire, fixture, médianes.
- Job CI `performance` sur `ubuntu-latest`, sur `main` et sur les pull requests qui touchent les analyseurs ou le template.

**Seuils initiaux**, sur la médiane, pour la fixture, le SDK épinglé par `global.json` et le runner documentés :

| Scénario | Durée totale avec analyseurs | Surcoût des analyseurs HardSlice |
|---|---:|---:|
| A | ≤ 10 s, budget du build après édition de la spécification | ≤ 1 s |
| B | ≤ 20 s | ≤ 2 s |
| C | mesuré, sans seuil | ≤ 15 % |

Un seuil ne change que par une décision du mainteneur consignée dans le rapport, jamais automatiquement.

**Dépassement d'un seuil**

Le rapport donne, pour chaque scénario et chaque variante, le minimum, la médiane et le maximum des cinq mesures. Un dépassement est d'abord qualifié :

- **variabilité de l'environnement** : la dispersion d'une série (maximum moins minimum, rapporté à la médiane) dépasse 20 %. La série est instable : le job est relancé sur un nouveau runner, sans conclusion.
- **coût du build sans HardSlice** : la variante sans analyseurs dépasse déjà le budget de durée totale. Le dépassement ne vient pas des analyseurs : il est signalé dans le rapport et l'arbitrage porte sur la fixture, le runner ou le budget.
- **surcoût des analyseurs** : la variante sans analyseurs respecte le budget, mais le surcoût dépasse son seuil. `ReportAnalyzer` désigne l'analyseur en cause.

Un surcoût n'est une régression confirmée qu'après deux exécutions stables consécutives du job au-dessus du seuil. Il bloque alors l'intégration du ticket qui l'introduit, et seulement celui-là. Les autres catégories ne font pas échouer les pull requests : elles ouvrent un arbitrage.

Si la mesure initiale, avec HS016 seul, dépasse déjà un seuil après qualification, PB-019 attend la décision du mainteneur. Les tickets de règle continuent pendant ce temps : ils enregistrent leurs mesures dans le rapport, et le job `performance` reste informatif jusqu'à la décision.

**Dépendances**

Incrément 2.

**Acceptation**

```text
scripts/measure-analyzers.sh
```

Le rapport est produit, les seuils sont respectés avec HS016, et le job CI `performance` est vert.

### PB-020 : Choisir les règles actives par un niveau d'analyse

**Résultat observable**

`<HardSliceAnalysisMode>` dans `Directory.Build.props` sélectionne `Minimum`, `Recommended` ou `All`. Le template utilise `All`. Un réglage individuel de `.editorconfig` l'emporte sur le niveau.

**Périmètre**

- Un fichier `.globalconfig` par niveau, livré dans le paquet et ajouté par `build/HardSlice.Analyzers.targets` aux `GlobalAnalyzerConfigFiles`.
- Valeur absente : `Recommended`. Valeur inconnue : erreur MSBuild qui liste les valeurs admises, jamais un repli silencieux.
- Les sévérités par défaut des descripteurs correspondent à `Recommended`.
- Un niveau active ou désactive une règle. Il ne change jamais sa sévérité. Aucun niveau ne désactive tout.
- `.editorconfig` du template : il garde la ligne HS016 et le rappel qu'abaisser une sévérité est un contournement.

**Matrice**

| Règle | Minimum | Recommended | All |
|---|---|---|---|
| HS003 | error | error | error |
| HS004 | – | error | error |
| HS005 | – | error | error |
| HS006 | – | error | error |
| HS007 | error | error | error |
| HS008 | – | error | error |
| HS009 | – | error | error |
| HS010 | error | error | error |
| HS011 | error | error | error |
| HS015 | – | error | error |
| HS016 | error | error | error |
| HS019 | – | – | suggestion |
| HS900 à HS902 | error si une règle active en dépend | idem | idem |

`Minimum` réunit les règles qui ne supposent ni la forme d'une slice ni la messagerie du template, plus HS016. Le template utilise `TreatWarningsAsErrors=true` : un `warning` y bloque. HS019, heuristique, est donc en `suggestion`, visible dans l'IDE et sans effet sur le build. Aucun niveau ne la rend bloquante.

**Dépendances**

Incrément 2. Point de fusion avec chaque ticket de règle : le ticket intégré en second ajoute la ligne manquante.

**Cas vérifiés**

- Chaque niveau active exactement les règles de sa ligne, vérifié par un test qui compile une sonde par règle.
- `dotnet_diagnostic.HS004.severity = none` dans `.editorconfig` désactive HS004 sous `All`.
- `dotnet_diagnostic.HS004.severity = error` dans `.editorconfig` active HS004 sous `Minimum`.
- `#pragma warning disable` et `[SuppressMessage]` agissent sur une seule règle HS.
- Valeur `Strict` : le build échoue avec la liste des niveaux.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-021 : Livrer `dotnet hardslice check` et `explain` dans un outil local épinglé

**Résultat observable**

Dans une solution générée, `dotnet tool restore` installe `HardSlice.Tool` à la même version que `HardSlice.Analyzers`. `dotnet hardslice check` exécute la vérification complète. `dotnet hardslice explain HS016` affiche la fiche.

**Périmètre**

- Projet `src/HardSlice.Tool`, outil .NET `net10.0`, commande `dotnet-hardslice`, appelée `dotnet hardslice`.
- `.config/dotnet-tools.json` du template : entrée `hardslice` à la version de `HardSlice.Analyzers`, `rollForward: false`. `dotnet-ef` garde sa version, alignée sur EF Core (10.0.14 aujourd'hui).
- `check` reprend tout le contrat actuel des scripts, dans le même ordre et avec les mêmes messages : build de la solution (restauration comprise), tests unitaires, tests d'architecture, détection d'un runtime de conteneurs compatible Docker avec le message actuel, tests d'intégration. Il propage le code de sortie de la première étape en échec et rend `1` sans Docker.
- `check` échoue avec un message explicite si la version de `HardSlice.Analyzers` déclarée dans `Directory.Packages.props` diffère de la sienne.
- `check` ne réinterprète pas la sortie du compilateur : les diagnostics restent ceux de `dotnet build`.
- `scripts/check.sh` et `scripts/check.ps1` deviennent des lanceurs minces : `dotnet tool restore`, puis `dotnet hardslice check`, code de sortie propagé.
- `explain <id>` affiche la fiche embarquée et rend `0`. Un identifiant inconnu rend `2` et liste les fiches disponibles.
- Source unique des fiches : `src/HardSlice.Templates/content/hardslice-api/docs/rules/`, embarquée dans l'outil au build et livrée par le template.
- `README.md` et `AGENTS.md` décrivent `check` et `explain`.

**Limites**

Pas de `init`, `map`, `baseline`, `report` ni `verify` (v0.5). Pas d'option qui saute une étape de la vérification.

**Dépendances**

Incrément 2.

**Cas vérifiés**

- Les sondes existantes de `scripts/test-template.sh` échouent toujours par les deux scripts, avec les mêmes messages.
- `DOCKER_HOST` vers un socket absent : message actuel et code `1`.
- Test de l'outil : le texte de chaque fiche embarquée est identique au fichier livré par le template. L'ensemble des fiches est égal à l'ensemble des règles livrées.
- Version de l'outil, de l'entrée `hardslice` du manifeste et de la `GlobalPackageReference` identiques. Une version différente fait échouer `check`. La version de `dotnet-ef` n'est pas concernée.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-022 : HS003, un endpoint n'accède jamais directement à la base

**Résultat observable**

Un endpoint qui reçoit, injecte ou obtient un `DbContext` fait échouer le build avec HS003.

**Périmètre**

- Endpoint : délégué passé à une méthode de mapping d'ASP.NET Core reconnue par son symbole (`MapGet`, `MapPost`, `MapPut`, `MapDelete`, `MapPatch`, `MapMethods`, `Map` d'`EndpointRouteBuilderExtensions`, `MapFallback`), sur un `IEndpointRouteBuilder` ou un `RouteGroupBuilder`. Les noms `Map*` et `*Endpoint` ne suffisent jamais.
- Formes du délégué : lambda, méthode anonyme, groupe de méthodes statique ou d'instance déclaré dans la compilation.
- Accès à la base : dans le corps du délégué, lambdas et fonctions locales comprises, tout paramètre, variable locale, champ, propriété ou résultat d'appel dont le type est ou dérive de `DbContext`, `DbSet<T>`, `IDbContextFactory<T>`, `DatabaseFacade`, `DbConnection`, `IDbConnection` ou `DbDataSource`.
- S'applique partout dans la compilation, slices, module et `Program.cs` compris.

**Limites**

Les méthodes appelées par l'endpoint ne sont pas suivies. Un délégué venu d'une variable, d'un champ ou d'un assembly en métadonnées n'est pas analysable et ne produit aucun diagnostic. Les contrôleurs MVC ne sont pas couverts.

**Dépendances**

Incrément 2.

**Cas conformes**

Endpoints de Bookings qui reçoivent `IMediator` et endpoint qui n'utilise que `HttpContext`.

**Cas fautifs**

- Paramètre `AppDbContext db` d'une lambda.
- Groupe de méthodes `MapGet("/", List)` dont la méthode reçoit `AppDbContext`.
- Champ `DbContext` d'une classe dont une méthode d'instance est passée à `MapPost`.
- `context.RequestServices.GetRequiredService<AppDbContext>()`.
- `NpgsqlDataSource` injecté.

**Génériques et inter-assemblies**

`DbSet<Booking>`, `IDbContextFactory<AppDbContext>`, contexte dérivé d'une base intermédiaire, contexte déclaré dans un projet référencé.

**Sévérité et diagnostic**

`error`.

```text
HS003: endpoint 'POST /bookings' in slice 'Bookings/ConfirmBooking' uses 'AppDbContext' (parameter 'db'). Endpoints never reach the database. Fix: move the data access into the handler of 'ConfirmBookingCommand' and send the command with IMediator. Doc: docs/rules/HS003.md
```

Un diagnostic par endpoint et par symbole fautif.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-023 : HS015, l'endpoint d'une slice reste dans sa slice, son groupe et ses `TypedResults`

**Résultat observable**

Un endpoint mappé hors de sa slice, hors du groupe du module, non enregistré par son module ou qui ne renvoie pas un type de `HttpResults` fait échouer le build avec HS015.

**Périmètre**

Pour tout appel de mapping reconnu comme dans PB-022 et situé dans l'espace de noms `Features` :

- Emplacement : l'appel est dans une slice. Un appel dans le type du module ou à la racine de `Features` est fautif.
- Groupe : le récepteur de l'appel est un `RouteGroupBuilder`. Un récepteur `IEndpointRouteBuilder` ou `WebApplication` est fautif.
- Enregistrement : la méthode de la slice qui contient l'appel est invoquée par le type `<Module>Module` de son module. Vérifié en fin de compilation.
- Résultat : le type de retour du délégué, après `Task<T>` ou `ValueTask<T>`, est un type de l'espace de noms `Microsoft.AspNetCore.Http.HttpResults` (`Ok<T>`, `Created`, `NotFound`, `Results<T1, T2>`…). `IResult`, un DTO, `object`, `void`, `Task` et `ValueTask` sont fautifs.

**Limites**

Les endpoints hors de `Features`, comme un endpoint technique de `Program.cs`, ne sont pas des endpoints de slice : HS015 ne les vérifie pas, HS003 si. Un type de résultat personnalisé qui implémente `IResult` est fautif en v0.2. Dans l'IDE, l'enregistrement par le module n'est signalé qu'en analyse complète de la solution.

**Dépendances**

Incrément 2.

**Cas conformes**

Les trois endpoints de Bookings, `Task<Results<Ok<BookingDto>, NotFound>>` et groupe imbriqué `group.MapGroup("/{id}")`.

**Cas fautifs**

`app.MapPost` dans une slice, mapping dans `BookingsModule`, `Results.Ok(dto)` (type `IResult`), lambda qui renvoie le DTO et `ArchiveBookingEndpoint.Map` jamais appelé par `BookingsModule`.

**Génériques et inter-assemblies**

`Results<Created<T>, Conflict>` et groupe de méthodes générique. Module et slices sont dans la même compilation : pas de cas inter-assemblies.

**Sévérité et diagnostic**

`error`.

```text
HS015: endpoint 'GET /bookings/{id:guid}' in slice 'Bookings/GetBooking' returns 'IResult'. A slice endpoint returns TypedResults, so its responses are part of its signature. Fix: return 'Results<Ok<BookingDto>, NotFound>' built with TypedResults. Doc: docs/rules/HS015.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-024 : HS011, pas d'appel bloquant ni d'`async void`

**Résultat observable**

`.Result`, `.Wait()`, `GetAwaiter().GetResult()` et toute forme d'`async void` font échouer le build avec HS011.

**Périmètre**

Symboles reconnus, et seulement eux :

- Propriété `Result` de `Task<TResult>` et de `ValueTask<TResult>`.
- Méthodes `Wait` de `Task`, `Task.WaitAll` et `Task.WaitAny`, toutes surcharges.
- Appel explicite de `GetResult()` sur `TaskAwaiter`, `TaskAwaiter<TResult>`, `ValueTaskAwaiter<TResult>` et leurs variantes configurées.

Formes d'`async void` :

- Méthode, fonction locale, implémentation d'interface ou substitution déclarée `async` qui renvoie `void`.
- Lambda ou méthode anonyme `async` convertie en un délégué dont `Invoke` renvoie `void` (`Action`, `Action<T>`, `EventHandler`, délégué personnalisé), par exemple `list.ForEach(async item => …)`.

S'applique à tous les projets de production.

**Limites**

`await` n'est pas un appel bloquant. Un membre nommé `Result` ou `Wait` d'un autre type n'est pas concerné. `.Result` sur une tâche déjà attendue est signalé quand même : la fiche indique d'utiliser `await` une seconde fois.

**Dépendances**

Incrément 2.

**Cas conformes**

`await task`. `Task.Run(async () => …)`, converti en `Func<Task>`. Propriété `Result` d'un type `OperationResult` de l'application. Méthode d'extension `Wait` d'une bibliothèque tierce.

**Cas fautifs**

Les trois appels bloquants, sur `Task<List<T>>` et `ValueTask<T>`. `async void` sur une méthode, une fonction locale et une lambda passée à `List<T>.ForEach`.

**Génériques et inter-assemblies**

Tâches génériques imbriquées. `async void` dans le Domain, signalé dans sa propre compilation.

**Sévérité et diagnostic**

`error`.

```text
HS011: 'ConfirmBookingHandler.Handle' blocks on 'Task<TResult>.Result'. Code never blocks on asynchronous work. Fix: make the caller async and await the task. Doc: docs/rules/HS011.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-025 : HS010, pas d'horloge système dans le domaine et les slices

**Résultat observable**

Une lecture de l'horloge système dans le Domain ou dans une slice fait échouer le build avec HS010.

**Périmètre**

- Symboles : `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` et `DateTimeOffset.UtcNow`.
- Périmètre annoncé par la spécification, sans élargissement : code de l'assembly déclarant du contrat `entity`, et code des slices de la compilation analysée (`SliceMap`).
- Lectures dans un arbre d'expression (filtre EF Core) comprises : la fiche indique de passer l'instant en paramètre.
- `nameof` n'est pas une lecture.

**Limites**

Le code du module (`BookingsModule`, configurations EF Core), `Shared`, `Program.cs` et les tests ne sont pas couverts. Une lecture déplacée dans un utilitaire de `Shared` appelé par une slice n'est pas détectée : la fiche la cite comme contournement interdit. `TimeProvider.System` n'est pas signalé.

**Dépendances**

PB-018, pour reconnaître l'assembly du Domain.

**Cas conformes**

`TimeProvider` injecté et `GetUtcNow()`. Instant reçu en paramètre par le domaine. `DateTime.UtcNow` dans `Shared/Behaviors`.

**Cas fautifs**

`DateTimeOffset.UtcNow` dans `Booking`, dans `ConfirmBookingHandler` et dans un filtre `Where`. `using static System.DateTime;` puis `Now`.

**Génériques et inter-assemblies**

Domain compilé à part : signalé dans la compilation du Domain. Méthode générique d'une slice.

**Sévérité et diagnostic**

`error`.

```text
HS010: 'ConfirmBookingHandler.Handle' in slice 'Bookings/ConfirmBooking' reads 'DateTimeOffset.UtcNow'. The domain and the slices never read the system clock. Fix: inject TimeProvider and call GetUtcNow(), or pass the instant to the domain as a parameter. Doc: docs/rules/HS010.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-026 : HS004, structure, nommage et emplacement d'une slice

**Résultat observable**

Une slice sans requête, sans handler ou sans endpoint, mal nommée ou dont un fichier est hors de son dossier fait échouer le build avec HS004.

**Périmètre**

Pour chaque slice `Features/<Module>/<Slice>` :

- Exactement une requête : `<Slice>Command` qui implémente `command`, ou `<Slice>Query` qui implémente `query`.
- Son handler, nommé `<Slice>Handler`, dans la slice.
- Son endpoint, type statique `<Slice>Endpoint`, dans la slice.
- Un validateur de la requête, s'il existe (`IValidator<T>` de FluentValidation), est nommé `<Slice>Validator` et déclaré dans la slice. Son absence relève de HS013.
- Une requête, un handler ou un validateur hors de toute slice (racine du module, `Shared`, ailleurs) est fautif.
- Emplacement : chaque déclaration d'un type de la slice est dans un fichier sous `<projet>/Features/<Module>/<Slice>/`, et chaque type déclaré dans ce dossier appartient à l'espace de noms de la slice. Les types partiels sont vérifiés déclaration par déclaration. Le code généré est exclu.

**Limites**

Le nom et le nombre des fichiers ne sont pas contrôlés (question ouverte n° 5 de la spécification). L'obligation d'un endpoint vaut pour toutes les slices de v0.2. Elle sera revue en v0.3 pour les slices déclenchées par un événement. Un handler placé dans une autre slice relève de HS016, qui le signale déjà : HS004 ne le signale pas une seconde fois.

**Dépendances**

PB-018, pour les contrats de messagerie.

**Cas conformes**

Les trois slices de Bookings, dont `GetBooking` sans validateur et avec un DTO. Variante `--no-sample` sans slice.

**Cas fautifs**

Slice sans requête, `ArchiveCommand` dans `ArchiveBooking`, deux requêtes dans une slice, handler `ArchiveHandler`, endpoint absent, validateur `ArchiveRules`, validateur à la racine du module et fichier `Features/Bookings/ConfirmBooking.cs` avec l'espace de noms de la slice.

**Génériques et inter-assemblies**

Commande générique `ArchiveBookingCommand<T>`, nommée sans son arité. Handler qui hérite d'une base générique. Contrats de messagerie résolus en métadonnées.

**Sévérité et diagnostic**

`error`.

```text
HS004: slice 'Bookings/ArchiveBooking' declares 'ArchiveCommand'. A slice holds one request named after it, its handler and its endpoint. Fix: rename the command to 'ArchiveBookingCommand'. Doc: docs/rules/HS004.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-027 : HS005, un handler de commande ne renvoie jamais d'entité

**Résultat observable**

Un handler de commande dont la réponse contient une entité, directement, dans une enveloppe ou dans un DTO, fait échouer le build avec HS005.

**Périmètre**

- Handler de commande : implémentation, directe ou héritée, de `requestHandler` pour une requête qui implémente `command`. La réponse examinée est son argument `TResponse`.
- La réponse contient une entité si l'on atteint un type qui implémente `entity`, racine ou entité enfant, en parcourant :
  - le type lui-même et `Nullable<T>`.
  - les éléments de tableau.
  - les arguments de tout type générique construit (`List<T>`, `IReadOnlyList<T>`, `Dictionary<TKey, TValue>`, `Result<T>`…).
  - les éléments de tuple.
- **DTO contenant une entité** : parcours distinct des propriétés et champs publics d'instance des types déclarés dans l'assembly du Domain, dans la compilation analysée ou dans un assembly qui référence le Domain. Ce sont les seuls où un DTO peut contenir une entité. Les types du framework et des bibliothèques ne sont pas parcourus. Le parcours est récursif et protégé contre les cycles. Le message nomme le chemin jusqu'à l'entité.

**Limites**

Une entité typée `object`, `dynamic` ou rangée dans une collection non générique, un sous-type connu seulement à l'exécution, ou un membre non public ne sont pas détectés. Un handler générique dont `TResponse` est un paramètre de type sans contrainte n'est pas analysable. Contraint à `IEntity`, il est fautif.

**Dépendances**

PB-018.

**Cas conformes**

`BookingId` (objet valeur du Domain, parcouru : il ne contient qu'un `Guid`), `bool` de `CancelBooking`, DTO de scalaires et `Unit`.

**Cas fautifs**

`Booking`, `List<Booking>`, `Booking[]`, `(BookingId, Booking)`, `Result<Booking>`, entité enfant `BookingLine`, DTO `ConfirmationDto` dont la propriété `Booking` est l'entité et DTO dont une propriété est `IReadOnlyList<BookingLine>`.

**Génériques et inter-assemblies**

Domain compilé à part et référencé en métadonnées. DTO déclaré dans un projet qui référence le Domain. Enveloppe générique déclarée dans `Shared`.

**Sévérité et diagnostic**

`error`, sur la déclaration du handler.

```text
HS005: handler 'ConfirmBookingHandler' of command 'ConfirmBookingCommand' returns 'ConfirmationDto', whose property 'Booking' holds the entity 'Booking'. Command handlers return an identifier, a DTO of values or nothing. Fix: return 'BookingId', or a DTO built from the entity's values. Doc: docs/rules/HS005.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-028 : HS006, un handler de requête ne suit ni n'écrit

**Résultat observable**

Un handler de requête qui écrit par EF Core, réactive ou reconfigure le suivi, ou lit une entité sans garantir localement qu'elle n'est pas suivie fait échouer le build avec HS006.

**Contrat**

Références : [Tracking vs. No-Tracking Queries](https://learn.microsoft.com/en-us/ef/core/querying/tracking), [ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete).

Un handler de requête implémente `requestHandler` pour une requête qui implémente `query`. Tout son code est examiné : méthodes, lambdas, fonctions locales et initialiseurs. HS006 exige une **garantie locale** d'absence de suivi, visible dans le handler. Le réglage global `UseQueryTrackingBehavior` n'est pas analysé : il vit dans la racine de composition et peut changer sans que le handler change. L'absence d'`AsNoTracking` local ne prouve donc pas que la lecture est suivie. Elle signifie que le handler ne garantit pas qu'elle ne l'est pas, et c'est ce que HS006 signale.

**Fautif** :

1. **Écriture EF Core directe** : appel de `SaveChanges`, `SaveChangesAsync`, `ExecuteUpdate`, `ExecuteUpdateAsync`, `ExecuteDelete`, `ExecuteDeleteAsync` (`EntityFrameworkQueryableExtensions`), `ExecuteSql`, `ExecuteSqlAsync`, `ExecuteSqlRaw`, `ExecuteSqlRawAsync`, `ExecuteSqlInterpolated`, `ExecuteSqlInterpolatedAsync` (`RelationalDatabaseFacadeExtensions`), ou modification du suivi par `Add`, `AddAsync`, `AddRange`, `AddRangeAsync`, `Attach`, `AttachRange`, `Update`, `UpdateRange`, `Remove` et `RemoveRange` de `DbContext` ou `DbSet<T>`.
2. **Suivi réactivé ou reconfiguré** : appel d'`AsTracking`, ou affectation de `ChangeTracker.QueryTrackingBehavior`, quelle que soit la valeur. C'est une convention du handler : il ne modifie pas la configuration du contexte qu'il reçoit, car ce contexte peut servir à d'autres composants de la même portée (c'est le cas du `DbContext` à portée de requête du template), ce que le handler n'a pas à connaître.
3. **Lecture qui suit toujours** : `Find` et `FindAsync`.
4. **Lecture sans garantie locale** : une requête reconnue, enracinée dans un ensemble d'entités, dont le résultat contient une entité, et dont la chaîne garantie ne contient ni `AsNoTracking` ni `AsNoTrackingWithIdentityResolution`.

**Requête reconnue** :

- Racine : propriété `DbSet<T>`, `Set<T>()`, `FromSql`, `FromSqlRaw` ou `FromSqlInterpolated`, avec `T` entité au sens de PB-018.
- Chaîne d'opérateurs LINQ et EF Core dans une même expression.
- Variable locale `IQueryable<T>` de la même méthode, initialisée par une requête reconnue et réaffectée seulement sous la forme `query = query.<opérateurs>`, que la réaffectation soit conditionnelle ou non. Toute autre réaffectation rend la requête non analysable.
- **chaîne garantie** : l'expression elle-même, ou pour une variable locale son initialiseur. Les réaffectations sont supposées pouvoir ne pas s'exécuter, faute d'analyse du flot de contrôle : un `AsNoTracking` ajouté par une réaffectation ne garantit rien, alors qu'un `AsTracking` ajouté par une réaffectation reste fautif.
- Exécution : opérateur terminal synchrone ou asynchrone (`ToList`, `ToArray`, `ToDictionary`, `First`, `Single`, `Last`, `ElementAt` et leurs variantes, `Load`, `AsAsyncEnumerable`), ou `foreach` sur la requête.

**Le résultat contient une entité** lorsque le type de l'élément final contient une entité au sens de PB-027, ou lorsque la dernière projection fait passer une expression de type entité dans le résultat : membre d'un type anonyme, argument d'un constructeur ou d'un initialiseur de DTO, argument d'une méthode évaluée côté client.

**Conforme** :

- Requête reconnue avec `AsNoTracking` ou `AsNoTrackingWithIdentityResolution` dans sa chaîne garantie, sans `AsTracking`.
- Requête reconnue dont le résultat ne contient aucune entité, par exemple `Select(b => b.Id)` ou un DTO de scalaires : EF Core ne suit rien.

**Non analysable** : HS006 ne produit aucun diagnostic et ne déclare pas le code conforme. Un utilitaire peut parfaitement respecter la règle sans que HS006 puisse le vérifier :

- Requête obtenue d'un champ, d'une propriété, d'un paramètre ou d'une méthode utilitaire.
- Requête ou contexte passé à une méthode qui n'est pas un opérateur LINQ ou EF Core : la méthode n'est pas suivie.
- Variable locale réaffectée autrement que par `query = query.<opérateurs>`.
- Requête compilée (`EF.CompileQuery`, `EF.CompileAsyncQuery`).
- Écriture faite dans un utilitaire, par ADO.NET ou par une autre bibliothèque.

**Limites**

Pas d'analyse interprocédurale ni de flot de contrôle général en v0.2. La fiche HS006 sépare deux listes : les formes que la règle ne sait pas analyser, permises lorsqu'elles respectent le contrat, et les **contournements interdits**, c'est-à-dire déplacer une écriture ou une lecture sans garantie locale dans un utilitaire, ou passer par une autre bibliothèque, pour échapper au diagnostic.

**Dépendances**

PB-018.

**Cas conformes**

`GetBookingHandler` actuel, `Select(b => b.Id).ToListAsync()` sans `AsNoTracking`, `AsNoTrackingWithIdentityResolution` puis projection d'entités et filtre conditionnel `if (roomId is { } id) query = query.Where(b => b.RoomId == id);` sur une variable initialisée par `Set<Booking>().AsNoTracking()`.

**Cas fautifs**

`SaveChangesAsync`, `ExecuteDeleteAsync`, `ExecuteSqlRawAsync`, `db.Add(...)`, `AsNoTracking().AsTracking()`, `ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking`, `FindAsync`, `Set<Booking>().ToListAsync()` et `Select(b => new { b, b.Id })` sans `AsNoTracking`. `Select(b => Describe(b))` sans `AsNoTracking`, où `Describe` est une méthode C# évaluée côté client. `AsNoTracking` conditionnel : `var query = db.Set<Booking>(); if (readOnly) query = query.AsNoTracking(); return await query.ToListAsync(ct);` produit HS006, car l'initialiseur ne garantit pas l'absence de suivi sur tous les chemins.

**Génériques et inter-assemblies**

Entités du Domain en métadonnées, `DbSet<T>` d'un contexte déclaré dans un projet référencé et projection vers un `Result<BookingDto>` générique.

**Sévérité et diagnostic**

`error`.

```text
HS006: query handler 'GetBookingHandler' reads 'Booking' from 'Set<Booking>()' without a local guarantee that it is not tracked. Query handlers read without tracking and never write. Fix: add AsNoTracking() where the query starts, and project to a DTO. Doc: docs/rules/HS006.md
HS006: query handler 'ListBookingsHandler' writes through 'ExecuteDeleteAsync'. Query handlers read without tracking and never write. Fix: move the write into a command slice. Doc: docs/rules/HS006.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-029 : HS007, l'état d'une entité ne s'écrit pas de l'extérieur

**Résultat observable**

Une entité ou une racine d'agrégat dont un `set`, un `init` ou un champ est accessible en écriture depuis l'extérieur fait échouer le build avec HS007.

**Périmètre**

- Types qui implémentent `entity`, directement ou par héritage, racines comprises.
- Critère : un accesseur `set` ou `init` accessible depuis l'extérieur de l'assembly, et pas seulement l'accessibilité apparente sur la classe.
- Propriété d'instance dont l'accesseur `set` ou `init` est public.
- Propriété qui implémente, explicitement ou implicitement, l'accesseur `set` ou `init` d'une interface d'accessibilité effective publique, déclarée dans la compilation ou dans un assembly référencé : `((IEditableBooking)booking).Status = BookingStatus.Cancelled;` écrit l'état sans passer par une méthode du domaine.
- Champ d'instance public non `readonly` : il contourne la règle de la même façon.
- Membre public hérité d'une classe de base qui n'est pas une entité, ou déclarée dans un autre assembly : signalé sur la déclaration de l'entité.
- Record utilisé comme entité : ses propriétés positionnelles ont un `init` public et sont signalées.

**Limites**

DTO, commandes, requêtes, événements et objets valeur ne sont pas concernés. `private`, `protected`, `internal` et `private protected` sont admis, comme l'implémentation d'un setter d'interface `internal`, qui n'est pas accessible hors de l'assembly. Une écriture par réflexion n'est pas détectée.

**Dépendances**

PB-018.

**Cas conformes**

`Booking` actuel, `{ get; private set; }`, `BookingPeriod` (objet valeur) et DTO avec `init` public.

**Cas fautifs**

`public BookingStatus Status { get; set; }`, `public Guid RoomId { get; init; }`, `public DateTimeOffset CancelledAt;`, base `AuditedEntity` non entité avec `public DateTimeOffset UpdatedAt { get; set; }` héritée par une entité et entité enfant `BookingLine` avec setter public. `BookingStatus IEditableBooking.Status { get; set; }`, implémentation explicite d'une interface publique.

**Génériques et inter-assemblies**

Base générique `Entity<TId>` avec `public TId Id { get; set; }`. Base déclarée dans un autre assembly : signalé dans la compilation de l'entité dérivée.

**Sévérité et diagnostic**

`error`, dans la compilation qui déclare l'entité.

```text
HS007: entity 'Booking' exposes 'Status' with a public setter. The state of an entity changes only through its methods, which protect its invariants. Fix: make the setter private and change the state in a domain method, such as 'Booking.Cancel()'. Doc: docs/rules/HS007.md
HS007: entity 'Booking' lets 'IEditableBooking.Status' be set from outside. The state of an entity changes only through its methods, which protect its invariants. Fix: remove the setter from the public interface and change the state in a domain method. Doc: docs/rules/HS007.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-030 : HS008, un agrégat référence un autre agrégat par son identifiant

**Résultat observable**

Une entité, racine ou enfant, qui porte une référence directe à une autre racine d'agrégat fait échouer le build avec HS008.

**Périmètre**

- Membres examinés : propriétés et champs d'instance de toute accessibilité des types qui implémentent `entity` (EF Core mappe aussi les champs privés).
- Le type du membre contient une racine si l'on atteint un type qui implémente `aggregateRoot` par le type lui-même, un élément de tableau ou un argument générique (`List<Room>`, `IReadOnlyCollection<Room>`).
- **racines propriétaires possibles** d'un type d'entité enfant : les types de racines qui atteignent ce type par leurs membres, directement ou par d'autres entités enfants. HardSlice retient la définition selon laquelle une racine atteint ses entités enfants par ses membres. La déduction porte sur des types, pas sur des instances : deux racines peuvent posséder des instances distinctes d'un même type d'enfant sans partager leur état.
- Fautif, depuis une racine : tout membre dont le type contient une racine, y compris une autre instance du même type de racine. Une racine ne contient jamais un autre agrégat.
- Fautif, depuis une entité enfant : un membre dont le type contient une racine `R` lorsque l'enfant a au moins une racine propriétaire possible, que `R` n'en fait pas partie, et que tous les membres de `R` sont visibles (`R` déclarée dans la compilation analysée).
- Permis : toute référence d'une racine ou d'une entité enfant à une entité enfant, et la référence inverse d'une entité enfant vers l'une de ses racines propriétaires possibles.
- Ambigu, sans diagnostic : enfant sans racine propriétaire possible dans la compilation, ou racine `R` déclarée dans un autre assembly, dont les membres privés ne sont pas visibles. HardSlice n'affirme pas alors de violation. Aucun mécanisme de configuration de l'appartenance n'est ajouté en v0.2.

**Limites**

Les racines propriétaires possibles ne sont calculées que dans une compilation. La règle ne voit pas les instances : une référence inverse vers une racine propriétaire possible peut, à l'exécution, désigner un autre agrégat du même type, et une référence d'un agrégat à l'entité enfant d'un autre agrégat de même type n'est pas détectable par les types. Une référence typée `object` ou par une interface non classée n'est pas détectée.

**Dépendances**

PB-018.

**Cas conformes**

`Booking.RoomId` (`Guid`), `BookingId` et collection `IReadOnlyList<BookingLine>` d'entités enfants. `BookingLine.Booking`, référence inverse vers sa racine propriétaire possible. `Booking` et `Invoice` qui portent chacune une collection `IReadOnlyList<Note>` du même type d'entité enfant `Note`, avec des instances indépendantes. `Note.Booking` dans ce montage, `Booking` étant une racine propriétaire possible de `Note`.

**Cas fautifs**

`Booking.Room` de type `Room : IAggregateRoot` et `List<Room>`. `BookingLine.Room`, référence portée par une entité enfant. `Booking.PreviousBooking` de type `Booking`. `Note.Room`, alors que `Note` n'est atteinte que par `Booking` et `Invoice`.

**Génériques et inter-assemblies**

Collection générique de racines. Racine déclarée dans un autre assembly, reconnue par son contrat en métadonnées.

**Sévérité et diagnostic**

`error`.

```text
HS008: entity 'BookingLine' of aggregate 'Booking' references aggregate 'Room' through property 'Room'. An aggregate references another aggregate only by its identifier. Fix: replace the property with 'RoomId' and load 'Room' in the handler that needs it. Doc: docs/rules/HS008.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-031 : HS009 et HS019, forme et nom des événements de domaine

**Résultat observable**

Un événement de domaine qui n'est pas un `record` fait échouer le build avec HS009. Un nom qui ne se lit pas comme un fait passé produit la suggestion HS019, sans bloquer.

**Périmètre**

- HS009 : tout type, non interface, qui implémente `domainEvent`, directement ou par héritage, est un `record class` ou un `record struct`.
- HS019 : le dernier mot du nom en PascalCase finit par `ed`, ou figure dans une liste fixe de participes passés irréguliers publiée dans la fiche (`Paid`, `Sent`, `Built`, `Held`, `Sold`, `Taken`, `Written`…).
- HS009 s'exécute dans la compilation qui déclare l'événement, y compris hors du Domain.

**Limites**

HS009 vérifie que l'événement est un `record`, pas qu'il est immuable : un record peut porter une propriété `set`. Aucun contrôle d'immuabilité n'est ajouté en v0.2.

HS019 est une convention de nommage : elle ne prouve pas que le nom exprime un fait passé. `RoomSeed` et `MediaEmbed` finissent par `ed` sans être au passé. `BookingPaid` ne finit pas par `ed`, d'où la liste d'irréguliers. Elle n'est jamais bloquante et n'est active qu'en `All`, en `suggestion`. Pas de liste d'exceptions configurable en v0.2.

**Dépendances**

PB-018.

**Cas conformes**

`BookingConfirmed`, record abstrait de base, `BookingPaid` et `record struct`.

**Cas fautifs**

HS009 : `sealed class BookingConfirmed : IDomainEvent`, classe qui implémente une interface dérivée `IBookingEvent : IDomainEvent` et classe d'événement déclarée dans `MyApp`. HS019 : `ConfirmBooking`, `BookingConfirmation`.

**Génériques et inter-assemblies**

`EntityChanged<T>` et contrat en métadonnées depuis `MyApp`.

**Sévérité et diagnostic**

HS009 en `error` et HS019 en `suggestion`.

```text
HS009: domain event 'BookingConfirmed' is a class. Domain events are records. Fix: declare it as 'public sealed record BookingConfirmed(...) : IDomainEvent'. Doc: docs/rules/HS009.md
HS019: domain event 'ConfirmBooking' is not named as a past fact. Domain events are named in the past tense. Fix: rename it, for example to 'BookingConfirmed'. Doc: docs/rules/HS019.md
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-032 : Préparer les paquets `0.2.0-preview.1` et les valider localement

**Résultat observable**

Les trois paquets `HardSlice.Analyzers`, `HardSlice.Templates` et `HardSlice.Tool` sont produits en `0.2.0-preview.1` dans `artifacts/packages`, et la solution générée depuis eux passe toute la vérification, sans accès à NuGet.org pour les paquets HardSlice.

**Périmètre**

- Version unique dans `Directory.Build.props` du dépôt, propagée au moment du pack à la `GlobalPackageReference` et à l'entrée `hardslice` du manifeste d'outil du template, sans toucher à `dotnet-ef`. Un test vérifie l'égalité.
- Métadonnées : description, README de paquet, URL du dépôt, licence, étiquettes. Validation de paquet activée. Avertissements du pack traités comme des erreurs.
- `scripts/generate-app.sh` et `scripts/test-template.sh` construisent et installent les trois paquets locaux, avec la correspondance de sources qui réserve `HardSlice.*` au dossier local.
- `README.md` : version de préversion, réinstallation après reconstruction. L'installation depuis NuGet.org reste décrite par PB-033.

**Dépendances**

PB-021, pour le paquet de l'outil. Peut commencer avec les deux autres paquets.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-033 : Publier la préversion `0.2.0-preview.1`

Statut : terminé. Le workflow `.github/workflows/release.yml`, `scripts/verify-published.sh` et le README sont livrés. La publication est reportée dans PB-051 par décision du mainteneur du 03/11/2026, et `0.2.0-preview.1` n'est jamais publiée. PB-051 a publié `0.3.0-preview.1` le 07/11/2026.

**Résultat observable**

Un utilisateur installe `HardSlice.Templates::0.2.0-preview.1` depuis NuGet.org, génère une application et passe `dotnet hardslice check`.

**Périmètre**

- Workflow `.github/workflows/release.yml` déclenché par l'étiquette `v0.2.0-preview.1`, dans l'environnement protégé `nuget` : construction depuis l'étiquette, tests, pack, publication des trois paquets.
- Job de contrôle sur un runner neuf, après publication : `dotnet new install HardSlice.Templates::0.2.0-preview.1`, génération avec et sans Bookings, `dotnet tool restore`, `dotnet hardslice check`.
- `README.md` : installation depuis NuGet.org.

**Dépendances**

PB-018 à PB-032 et les prérequis NuGet ci-dessus, dont l'accessibilité publique du dépôt.

**Acceptation**

Le workflow de publication et le job de contrôle sont verts. Les trois paquets sont visibles sur NuGet.org en `0.2.0-preview.1`.

### Définition de fini

L'incrément est terminé lorsque PB-018 à PB-033 sont satisfaits et que les jobs CI build, template, démonstration et performance sont verts sur `main`. Concrètement :

- HS003 à HS011, HS015, HS019 et HS900 à HS902 sont livrés avec leur descripteur, leur fiche, leurs tests et leur sonde dans `scripts/test-template.sh`, dans les deux variantes du template lorsque la règle y a une cible.
- La référence Bookings ne produit aucun diagnostic HS, et aucun faux positif connu n'est accepté silencieusement.
- La matrice des niveaux d'analyse est vérifiée et un réglage de `.editorconfig` l'emporte sur elle.
- `dotnet hardslice check` porte la vérification, `check.sh` et `check.ps1` le lancent, et `dotnet build` seul produit toujours les diagnostics.
- Les seuils de PB-019 sont respectés.
- Les paquets `0.2.0-preview.1` sont publiés et la solution générée depuis NuGet.org passe `dotnet hardslice check` (reporté : voir le statut de PB-033).

## 5. Incrément 4 terminé : Boucle agent v0.3

Statut : découpé le 31/10/2026, arbitrages validés par le mainteneur le même jour. PB-034 à PB-050 terminés le 02/11/2026. PB-051 publie une seule préversion, `0.3.0-preview.1`, qui reprend PB-033, une fois la préparation de la section 6 (PB-052 à PB-063) et les retours de Ghostline de la section 7 (PB-064 à PB-078, et la revalidation des paquets qui les suit) terminés.

### Résultat attendu

> Dans une solution générée par `dotnet new hardslice-api`, avec ou sans Bookings, un agent ajoute un module, un agrégat, une commande, une requête et un événement par `dotnet new hardslice-module`, `hardslice-aggregate`, `hardslice-command`, `hardslice-query` et `hardslice-event`, appelés par six skills, sans recréer leur structure à la main. Claude Code reçoit les diagnostics HS après chaque édition d'un `.cs` et ne rend pas la main tant que la vérification échoue. Codex, GitHub Copilot et Gemini CLI disposent chacun d'un adaptateur natif ou du fallback documenté par `AGENTS.md` et le script de vérification. Une suppression de règle sans justification échoue avec HS000. Chaque règle bloquante possède une boucle E2E qui prouve le diagnostic, la correction et le rejet des contournements. Les paquets `0.3.0-preview.1` sont publiés sur NuGet.org.

### Arbitrages de l'incrément

Décisions du mainteneur du 31/10/2026, reportées dans la [spécification](specifications.md) et le [plan](plan.md) :

- **Les templates d'éléments génèrent, ils ne modifient pas.** `dotnet new` ne sait pas éditer un fichier existant : un template crée les fichiers de son élément et affiche les lignes à ajouter dans `<Module>Module.cs` ou `Program.cs`. La skill les ajoute. L'enregistrement reste explicite : pas de découverte par réflexion, qui le cacherait à l'agent et à HS015, ni de post-action « run script » de `dotnet new`, qui exige `--allow-scripts`. Un oubli échoue deux fois : le test d'intégration généré appelle l'endpoint, et un test de l'hôte vérifie que chaque `IRequestHandler<,>` et chaque `IValidator<>` déclaré dans l'assembly se résout depuis le conteneur de l'application.
- **Un élément généré n'est jamais « fini ».** Le code généré compile sans aucun diagnostic HS. Ses tests sont de vrais tests (préparation, appel, assertion du statut) dont seule l'assertion métier reste à écrire, et qui échouent avec un message `TODO(hardslice):` explicite. En plus, `dotnet hardslice check` échoue tant qu'un marqueur `TODO(hardslice):` reste dans `src/` ou `tests/`, et liste les fichiers : remplacer l'échec par une assertion triviale ne suffit pas. La vérification ne passe donc jamais sur un squelette, et aucun test vide ne satisfait HS014 ou HS018. Générer un comportement trivial qui passe est écarté : l'agent rendrait la main sur un squelette vert.
- **Les événements de domaine sont publiés dans la transaction de la commande.** Prérequis de `hardslice-event` et de la skill `add-domain-event` : après le handler et avant l'enregistrement, le pipeline publie les événements des agrégats suivis à leurs gestionnaires, dans la même transaction. Une erreur d'un gestionnaire annule la commande. Un gestionnaire n'envoie jamais de requête par `IMediator`, ce qui imbriquerait une transaction dans celle de la commande : il modifie les agrégats par `AppDbContext`, dans la transaction en cours. Il vit dans une slice de réaction. HS004 admet qu'une slice ait exactement une entrée, une requête avec son handler et son endpoint, ou un gestionnaire d'événement. Pas d'effet externe (e-mail, appel HTTP) dans un gestionnaire, qui s'exécuterait même si la transaction est ensuite annulée. Pas de boîte d'envoi (outbox) ni de bus, hors périmètre (section 5 de la spécification).
- **La vérification complète reste le seul verdict, et la mesure décide du mode du hook de fin.** `dotnet hardslice check` est inchangé et seul utilisé par `AGENTS.md`, le pre-commit et la CI. Le hook après édition utilise `--build` (moins de 10 s). PB-045 mesure d'abord `check` complet sur une application générée : s'il tient en 60 s, le hook de fin le lance tel quel et `--affected` n'est pas livré. Sinon `--affected` est livré, avec les tests unitaires et d'architecture toujours complets, la vérification complète dès qu'une modification sort d'une slice, et une sortie qui rappelle que seul `check` fait foi. Les modes sont appelés par `scripts/check.sh` et `scripts/check.ps1`, qui restent le point unique. Cet arbitrage remplace la limite « pas d'option qui saute une étape » de PB-021, pour ces modes seulement.
- **Les adaptateurs suivent l'état réel des CLI.** Les hooks, skills et fichiers d'instructions de Codex, Copilot CLI et Gemini CLI sont vérifiés par PB-034 à leur version du moment. Un adaptateur natif n'est livré que pour un mécanisme documenté et testé. Sinon le fallback s'applique. Les questions 3 et 4 de la spécification sont tranchées par ce ticket.
- **Une seule source par skill.** Les skills sont écrites une fois au format Agent Skills (`SKILL.md`) dans `.claude/skills/`. Un autre emplacement exigé par un CLI est produit au pack du template depuis cette source, jamais maintenu à la main.
- **HS000 contrôle les suppressions écrites dans le code source.** HS000 signale `#pragma warning disable` et `[SuppressMessage]` d'une règle HS sans commentaire `// hardslice-justification: <raison>`. Les suppressions globales (`<NoWarn>`, sévérités de `.editorconfig` ou `.globalconfig`) ne sont pas détectées : les niveaux d'analyse de PB-020 désactivent eux-mêmes des règles par `.globalconfig`, et l'analyseur ne distingue pas de façon fiable un niveau HardSlice d'un réglage manuel, ce qui ferait de HS000 une règle non déterministe. Ces fichiers, comme `hardslice.json`, les tests d'architecture et les scripts, sont protégés par le hook d'édition de Claude Code et, pour tous les agents, par la CI. Le traitement des réglages globaux est repris en v0.5 avec la baseline, qui doit connaître les règles actives.
- **Les messages nomment leur skill.** Les diagnostics et les messages des tests d'architecture gagnent `Skill: <nom>.` avant `Doc:`, une fois la skill livrée (section 8 de la spécification). Pas de `CodeFixProvider` en v0.3 non plus.

### Critères communs à tous les tickets de l'incrément

- Tout ticket qui modifie le template étend `scripts/test-template.sh` dans les deux variantes, sur la solution générée depuis les paquets locaux, et l'exécute.
- Un template d'éléments est testé en l'appliquant à une solution générée : sans Bookings, la suite module, agrégat, commande, requête et événement doit aboutir à une solution dont la vérification passe une fois la complétion de référence appliquée.
- `BookingsReferenceTests` reste vert et la référence Bookings ne produit aucun diagnostic HS.
- Tout le contenu livré à l'application (code, skills, hooks, fichiers d'instructions) est en anglais, sans tiret cadratin.
- `AGENTS.md` généré reste sous 150 lignes dans les deux variantes, vérifié par un test.
- Aucun assembly HardSlice n'est chargé au runtime de l'application générée, et aucune dépendance runtime n'est ajoutée.
- Un hook ou un adaptateur est testé par un test automatisé qui lui fournit la charge utile documentée du CLI et vérifie son code de sortie et sa sortie, sans lancer d'agent.
- Les jobs CI build, template, démonstration et performance restent verts.

### Graphe des dépendances

| Ticket | Dépend de | Peut avancer en parallèle de |
|---|---|---|
| PB-034 (état des CLI) | aucun | tous |
| PB-035 (publication des événements) | incrément 3 | PB-034, PB-036 à PB-039, PB-041, PB-045 |
| PB-036 (`hardslice-command`) | incrément 3 | PB-034, PB-035, PB-037 à PB-039, PB-041, PB-045 |
| PB-037 (`hardslice-query`) | incrément 3 | PB-034 à PB-036, PB-038, PB-039, PB-041, PB-045 |
| PB-038 (`hardslice-module`) | incrément 3 | PB-034 à PB-037, PB-039, PB-041, PB-045 |
| PB-039 (`hardslice-aggregate`) | incrément 3 | PB-034 à PB-038, PB-041, PB-045 |
| PB-040 (`hardslice-event`) | PB-035 | PB-041 à PB-045 |
| PB-041 (HS000) | incrément 3 | tous sauf PB-049 |
| PB-042 (fichiers d'instructions) | PB-034 | PB-035 à PB-041, PB-045 |
| PB-043 (skills de génération) | PB-034, PB-036 à PB-040 | PB-041, PB-045 à PB-048 |
| PB-044 (skills de correction, `Skill:`) | PB-043 | PB-045 à PB-048 |
| PB-045 (modes des hooks, marqueurs `TODO`) | incrément 3 | PB-034 à PB-044 |
| PB-046 (hooks Claude Code) | PB-045 | PB-042 à PB-044, PB-047, PB-048 |
| PB-047 (adaptateurs Codex, Copilot, Gemini) | PB-034, PB-042, PB-045 | PB-043, PB-044, PB-046, PB-048 |
| PB-048 (pre-commit et CI générée) | PB-045 | PB-042 à PB-047 |
| PB-049 (boucles E2E par règle) | PB-041, PB-044, PB-046 | PB-047, PB-048 |
| PB-050 (scénario agent complet) | PB-043, PB-044, PB-046 | PB-049 |
| PB-051 (préversion `0.3.0-preview.1`) | PB-034 à PB-050, le workflow de PB-033, puis PB-052 à PB-078 (sections 6 et 7) | aucun |

```text
PB-034 état des CLI ────────────┬─ PB-042 instructions ──────────────┐
                                │                                    │
incrément 3 ─┬─ PB-035 ── PB-040 hardslice-event ──┐                 │
             ├─ PB-036 hardslice-command ──────────┤                 │
             ├─ PB-037 hardslice-query ────────────┼─ PB-043 skills ─┼─ PB-044 skills, Skill: ─┐
             ├─ PB-038 hardslice-module ───────────┤                 │                         │
             ├─ PB-039 hardslice-aggregate ────────┘                 │                         ├─ PB-049 boucles E2E
             ├─ PB-041 HS000 ────────────────────────────────────────┼─────────────────────────┤
             └─ PB-045 modes ─┬─ PB-046 hooks Claude Code ───────────┼─────────────────────────┴─ PB-050 scénario agent
                              ├─ PB-047 adaptateurs ◀────────────────┘
                              └─ PB-048 pre-commit et CI
(tout), PB-033 ── PB-051 publication
```

PB-036 à PB-040 modifient `content/` et la configuration du paquet de templates : ce sont des points de fusion, pas des dépendances. PB-042, PB-043 et PB-044 modifient tous `AGENTS.md` : le ticket intégré en dernier vérifie la limite de 150 lignes.

### PB-034 : Établir les hooks, skills et instructions que lisent Codex, Copilot CLI et Gemini CLI

**Résultat observable**

`docs/agents/support.md` dit, pour Claude Code, Codex, GitHub Copilot CLI et Gemini CLI, à une version datée de chacun : le fichier d'instructions lu, la lecture d'`AGENTS.md`, l'existence d'un hook après édition et d'un hook de fin de tâche (nom, charge utile, code de sortie qui renvoie une erreur à l'agent), le lieu et le format des skills. Les questions 3 et 4 de la spécification sont tranchées.

**Périmètre**

- Spike borné : documentation officielle et essai réel de chaque mécanisme dans une solution générée, avec la commande d'essai consignée.
- Pour chaque mécanisme retenu : un exemple de configuration minimale, sa charge utile réelle enregistrée comme fixture de test pour PB-046 et PB-047, et sa limite connue.
- Emplacement des skills exigé par chaque CLI, et décision : lecture directe de `.claude/skills/` ou copie produite au pack.
- `specifications.md`, section 13 : questions 3 et 4 marquées résolues avec renvoi au document.

**Limites**

Pas de code de produit : ce ticket décide le contenu de PB-042, PB-043 et PB-047. Un mécanisme seulement annoncé, expérimental sans documentation, ou impossible à tester sans compte payant est noté et non retenu.

**Dépendances**

Aucune.

**Acceptation**

Le document liste les quatre CLI, chaque cellule renvoie à une source et à un essai daté, et chaque charge utile retenue existe comme fixture.

### PB-035 : Publier les événements de domaine à leurs gestionnaires

**Résultat observable**

Confirmer une réservation publie `BookingConfirmed` à un gestionnaire `IDomainEventHandler<BookingConfirmed>` dans la transaction de la commande. Si le gestionnaire lève une exception, la réservation n'est pas enregistrée et la réponse est celle de l'exception.

**Périmètre**

- `IDomainEventHandler<TEvent>` dans `Shared/Messaging`, contrainte `TEvent : IDomainEvent`.
- Les agrégats exposent leurs événements par un contrat du Domain (méthode qui lit et vide la liste), sans dépendance du Domain vers `Shared`.
- Publication par le pipeline après le handler et avant `SaveChanges` : événements de tous les agrégats suivis par `AppDbContext`, dans l'ordre où ils ont été levés, y compris les événements levés par un gestionnaire, avec une profondeur bornée et une erreur explicite au-delà.
- Requêtes : aucune publication.
- Emplacement du gestionnaire : slice de réaction `Features/<Module>/<Reaction>/`, par exemple `NotifyOnBookingConfirmed`, qui contient le seul gestionnaire `internal`. HS004 admet qu'une slice ait exactement une entrée : une requête avec son handler et son endpoint, ou un gestionnaire d'événement sans endpoint. HS014 et HS018 s'appliquent au gestionnaire comme à un handler de commande.
- Le gestionnaire modifie les agrégats par `AppDbContext` dans la transaction en cours. Un appel à `IMediator.Send` pendant la publication lève une erreur explicite qui nomme le gestionnaire.
- `hardslice.json` : contrat `domainEventHandler`, lu par la classification (PB-018). HS900 si absent alors qu'il est référencé.
- Bookings : pas de nouvelle réaction métier. La publication est prouvée par des tests d'intégration avec un gestionnaire de test.
- `AGENTS.md` : la phrase « They are not published to handlers yet » est remplacée par la règle de publication, avec l'interdiction des effets externes dans un gestionnaire.

**Limites**

Pas d'outbox, de publication après commit, de bus ni de traitement asynchrone. Un gestionnaire ne publie pas vers un autre processus.

**Dépendances**

Incrément 3.

**Cas vérifiés**

- Un gestionnaire reçoit l'événement une fois, dans la transaction, et voit l'état non encore validé.
- Exception d'un gestionnaire : rien n'est enregistré, `DomainEvents` est vidé, la réponse est 400 ou 409 selon l'exception.
- Deux gestionnaires du même événement : tous deux appelés, ordre d'enregistrement.
- Boucle d'événements au-delà de la profondeur : erreur qui nomme l'événement.
- `IMediator.Send` depuis un gestionnaire : erreur qui nomme le gestionnaire, rien n'est enregistré.
- HS004, HS014 et HS018 sur une slice de réaction, conforme et fautive.
- `--no-sample` : compile et vérifie sans gestionnaire.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-036 : Générer une slice de commande avec `dotnet new hardslice-command`

**Résultat observable**

Depuis la racine d'une solution générée et restaurée, `dotnet new hardslice-command --project src/<App>/<App>.csproj --module Bookings --name ExtendBooking` crée la slice, son test unitaire de validateur et son test d'intégration aux chemins de HS004 et HS018, puis affiche les deux lignes à ajouter dans `BookingsModule.cs`. Le build passe sans diagnostic HS. La vérification échoue sur les tests `TODO(hardslice):` jusqu'à ce que la slice soit complétée.

**Périmètre**

- Template d'éléments dans le paquet `HardSlice.Templates`, `content/hardslice-command/`, type `item`.
- Paramètres : `--module` et `--name` requis, PascalCase, sans suffixe `Command`. `--response` (`id` par défaut, `none`, ou nom d'un DTO). Nom de l'application lu depuis la solution (`RootNamespace` du projet web, ou paramètre explicite si la liaison n'est pas disponible), jamais `MyApp` en dur.
- Fichiers : `src/<App>/Features/<Module>/<Name>/<Name>.cs` (commande publique, validateur, handler et endpoint `internal`, forme de `ConfirmBooking`), `tests/<App>.Tests/Features/<Module>/<Name>/<Name>ValidatorTests.cs`, `tests/<App>.IntegrationTests/Features/<Module>/<Name>/<Name>Tests.cs`.
- Le handler lève `NotImplementedException` avec un message qui renvoie à l'agrégat. L'endpoint renvoie des `TypedResults`. Aucune lecture de l'horloge ni appel bloquant.
- Module inexistant : erreur explicite qui renvoie à `hardslice-module`, rien n'est créé. Slice existante : refus sans `--force`.
- Instructions affichées après génération : lignes d'enregistrement du handler et du validateur, appel de `Map`.
- Test de l'hôte dans `ProgramTests`, livré dans les deux variantes : chaque `IRequestHandler<,>` et chaque `IValidator<>` déclaré dans l'assembly de l'application se résout depuis le conteneur, et l'échec nomme le type oublié.
- Tests générés : préparation, appel HTTP et assertion du statut écrits. Seule l'assertion métier est marquée `TODO(hardslice):`.
- `README.md` et section « Adding a slice » d'`AGENTS.md`.

**Réalisation (31/10/2026)**

Essais faits avec le SDK 10.0.401, qui fixent ce que `dotnet new` permet à un template d'éléments :

- La liaison `msbuild:RootNamespace` n'est disponible qu'avec `--project src/<App>/<App>.csproj` (le chemin du fichier, pas du dossier) sur un projet restauré : depuis la racine, `dotnet new` ne trouve aucun projet, car il n'en cherche que dans le dossier de sortie et au-dessus. Le paramètre explicite est donc `--project`, l'option de `dotnet new` elle-même, et non un `--app` qui ne permettrait pas de vérifier le module.
- `dotnet new` ne lit aucun fichier avant de créer les autres. Le module est vérifié par la propriété `HardSliceModuleFiles` du `Directory.Build.targets` de la solution, liste des `*Module.cs` sous `Features/`, que le template lit par la même liaison.
- Un refus (application illisible, nom absent, non PascalCase ou suffixé `Command`, module non PascalCase ou absent, réponse inconnue) exclut tous les fichiers et fait échouer une post-action sans script (ajout d'une propriété JSON à un fichier qui n'existe pas), dont les instructions portent l'erreur : code de sortie 105, rien n'est créé. `dotnet new` affiche malgré tout « The template ... was created successfully. » avant « Post action failed. »
- Les lignes d'enregistrement sont des instructions manuelles, dont les noms sont remplacés par `applyFileRenamesToManualInstructions`. Une slice existante est refusée par `dotnet new` lui-même (code 73, `--force`).
- `--response id` renvoie un `Guid` et répond 200. `none` renvoie un `bool`, comme `CancelBooking`, et répond 204 ou 404. Un DTO est déclaré dans la slice et répond 200. La commande a un champ `Id` à remplacer, la route de l'endpoint est le nom de la slice en kebab-case et celle du test suppose le groupe du module en kebab-case, convention de PB-038.
- Sans Bookings, `scripts/test-template.sh` écrit le module `Rooms` comme le décrit « Adding a first module », en attendant `hardslice-module` (PB-038). Aucun agrégat n'est nécessaire à la commande ni à sa complétion de référence.

**Dépendances**

Incrément 3.

**Cas vérifiés**

- Avec Bookings et sans Bookings (après `hardslice-module` et `hardslice-aggregate`) : build sans diagnostic HS, échec de la vérification sur les seuls tests `TODO(hardslice):`.
- Complétion de référence appliquée par `scripts/test-template.sh` : vérification verte.
- Slice non enregistrée : le test de l'hôte nomme le handler et le validateur oubliés, et le test d'intégration généré échoue.
- Nom invalide, module absent, slice existante.
- `--response none` et DTO : HS005 ne signale rien.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-037 : Générer une slice de requête avec `dotnet new hardslice-query`

**Résultat observable**

`dotnet new hardslice-query --module Bookings --name ListRoomBookings` crée la requête, son DTO, son handler `AsNoTracking` avec projection, son endpoint et son test d'intégration. Le build passe sans diagnostic HS, en particulier HS006.

**Périmètre**

- `content/hardslice-query/`, mêmes conventions de paramètres, de nom d'application et d'erreurs que PB-036.
- `--result` : `single` (réponse `null` répondue par 404, forme de `GetBooking`) ou `many` (une liste. `list` serait lu par `dotnet new` comme sa commande `list`, voir la réalisation).
- Handler : `Set<T>().AsNoTracking()` puis `Select` vers le DTO, sur l'agrégat passé par `--aggregate` (requis).
- Fichiers de tests aux chemins de HS018, test d'intégration `TODO(hardslice):`.
- `AGENTS.md` : le paragraphe sur les requêtes renvoie au template.

**Réalisation (31/10/2026)**

Essais faits avec le SDK 10.0.401 :

- Mêmes liaisons et mêmes refus que PB-036 (`--project`, `HardSliceModuleFiles`, post-action sans script, code 105), plus le refus d'un `--aggregate` non PascalCase et du suffixe `Query`. `--aggregate` absent est refusé par `dotnet new` lui-même (paramètre obligatoire, code 102).
- La liste s'écrit `--result many`, pas `list` : `dotnet new hardslice-query ... --result list` est lu comme la commande `dotnet new list` et échoue sur « Unrecognized command or argument(s): 'hardslice-query' ». `--result` est un choix (`single` par défaut, `many`) que `dotnet new` valide lui-même (code 127).
- Le template ne peut pas vérifier l'agrégat : il le cherche dans l'espace de noms `<App>.Domain.<Module>` et suppose la convention de `Booking`, reprise par PB-039 : une propriété `Id` de type `<Aggregate>Id` qui enveloppe un `Guid Value`. Un agrégat inconnu échoue au build sur CS0246, qui le nomme, sans diagnostic HS.
- `single` : requête `<Name>Query(Guid Id)`, DTO `<Name>Dto?`, `GET /<module>/<slice>/{id:guid}` qui répond 200 ou 404, forme de `GetBooking`. `many` : requête sans paramètre, `IReadOnlyList<<Name>Dto>` triée par `Id`, `GET /<module>/<slice>`. Le DTO n'a qu'un champ `Id`, à compléter. Pas de validateur ni de test unitaire : la requête n'a pas de paramètre à valider.
- Le handler fonctionne tel quel : avec `single`, le test d'un id inconnu passe. Le test qui lit ou liste un agrégat stocké échoue sur `TODO(hardslice):` jusqu'à ce que l'agrégat soit créé par sa fabrique, puis sur un second marqueur jusqu'à ce que les valeurs du DTO soient vérifiées : la préparation dépend de l'agrégat, que le template ne connaît pas.
- Sans Bookings, `scripts/test-template.sh` écrit l'agrégat `Room`, son mapping et sa migration à la main, en attendant `hardslice-aggregate` (PB-039).

**Dépendances**

Incrément 3.

**Cas vérifiés**

Mêmes cas que PB-036, plus : aucune variante ne produit HS006 et `--aggregate` inconnu rend une erreur de compilation lisible, pas un diagnostic HS trompeur.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-038 : Générer un module avec `dotnet new hardslice-module`

**Résultat observable**

`dotnet new hardslice-module --name Rooms` crée `Features/Rooms/RoomsModule.cs`, le dossier `src/<App>.Domain/Rooms/` et les dossiers de tests, puis affiche les deux lignes à ajouter dans `Program.cs`. La solution compile et sa vérification passe.

**Périmètre**

- `content/hardslice-module/` : classe publique statique `<Module>Module` avec `Add<Module>Module` et `Map<Module>Module` sur un `MapGroup` (route en kebab-case par défaut, `--route`), forme de `BookingsModule`.
- Un module vide ne fait échouer ni HS012, ni HS017, ni HS018.
- Module existant : refus sans `--force`.
- Section « Adding a first module » d'`AGENTS.md` en variante `--no-sample` : renvoie au template.

**Réalisation (31/10/2026)**

Essais faits avec le SDK 10.0.401 :

- Même liaison que PB-036 et PB-037 : `dotnet new hardslice-module --project src/<App>/<App>.csproj --name Rooms`, le nom de l'application lu par `msbuild:RootNamespace`. Le module n'a pas besoin de `HardSliceModuleFiles` : il n'en lit aucun.
- `dotnet new` ne crée pas de dossier vide : le dossier du domaine `src/<App>.Domain/<Module>/` et les dossiers de tests `tests/<App>.Tests/Domain/<Module>/`, `tests/<App>.Tests/Features/<Module>/` et `tests/<App>.IntegrationTests/Features/<Module>/` reçoivent chacun un `.gitkeep`. Les tests d'architecture ne lisent que les fichiers C# : HS018 ne le prend pas pour un test, et un dossier de tests de module sans slice est admis tant que le module existe.
- Refus (code 105, rien n'est créé, même post-action sans script que PB-036) : application illisible, nom absent, non PascalCase ou suffixé `Module`, route invalide. `--route` est facultatif : sans lui, le groupe est le nom du module en kebab-case (`MeetingRooms` donne `/meeting-rooms`). Une valeur vide revient à ce défaut. Une barre oblique initiale est retirée, et le reste doit être fait de mots en minuscules séparés par des tirets ou des barres obliques. Les tests générés par `hardslice-command` et `hardslice-query` supposent la route par défaut.
- Un module existant est refusé par `dotnet new` lui-même (code 73, `--force`), qui trouve `<Module>Module.cs`. Avec `--force`, le contrat du module est réécrit, ses enregistrements compris.
- Le contrat a la forme de `BookingsModule`, sans slice : `Add<Module>Module` renvoie `services`, `Map<Module>Module` crée le groupe et renvoie `endpoints`, lignes que complètent les instructions de `hardslice-command` et `hardslice-query`. Les instructions affichées donnent le `using`, puis `builder.Services.Add<Module>Module();` avant `var app = builder.Build();` et `app.Map<Module>Module();` avant `app.Run();`.
- Les messages de `hardslice-command` et `hardslice-query` pour un module absent donnent la commande complète, `--project` compris.
- `scripts/test-template.sh` génère `Rooms` dans les deux variantes avec chacun de ses refus et de ses routes, l'enregistre dans `Program.cs` par les lignes affichées et lance la vérification, verte. Avec Bookings, le module généré qui utilise `BookingDto` fait échouer HS012 dans les deux scripts. Sans Bookings, il reçoit ensuite les slices de commande et de requête.

**Dépendances**

Incrément 3.

**Cas vérifiés**

Variante sans Bookings : module créé, `Program.cs` complété, vérification verte. Variante Bookings : second module à côté de Bookings, vérification verte, HS012 actif entre les deux.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-039 : Générer un agrégat avec `dotnet new hardslice-aggregate`

**Résultat observable**

`dotnet new hardslice-aggregate --module Rooms --name Room` crée l'agrégat, son identifiant typé, son mapping EF Core au niveau du module et son test unitaire. Le build passe sans HS007, HS008 ni HS902. Le message de fin rappelle d'ajouter la migration.

**Périmètre**

- `content/hardslice-aggregate/` : classe `sealed` qui implémente `IAggregateRoot`, constructeur privé sans paramètre pour la persistance, fabrique statique qui vérifie ses règles, état sans `set` ni `init` public, liste privée d'événements que `DequeueDomainEvents()`, membre du contrat `IAggregateRoot` depuis PB-035, renvoie et vide. `readonly record struct <Name>Id`. `<Name>Configuration` `internal` en API fluente dans `Features/<Module>/`.
- Test unitaire `tests/<App>.Tests/Domain/<Module>/<Name>Tests.cs` en `TODO(hardslice):`.
- Pas de migration générée : la commande `dotnet ef migrations add` à lancer est affichée, et le test d'intégration existant sur les modifications en attente la rend obligatoire.
- Module inexistant : erreur qui renvoie à `hardslice-module`.

**Réalisation (31/10/2026)**

Essais faits avec le SDK 10.0.401 :

- Mêmes liaisons et mêmes refus que PB-036 et PB-037 : `dotnet new hardslice-aggregate --project src/<App>/<App>.csproj --module Rooms --name Room`, application lue par `msbuild:RootNamespace`, module vérifié par `HardSliceModuleFiles`, post-action sans script et code 105 pour une application illisible, un nom absent ou non PascalCase, un module non PascalCase ou absent. `--module` absent est refusé par `dotnet new` lui-même (code 102), un agrégat existant aussi (code 73, `--force`).
- Fichiers : `src/<App>.Domain/<Module>/<Name>.cs`, `<Name>Id.cs`, `src/<App>/Features/<Module>/<Name>Configuration.cs` et `tests/<App>.Tests/Domain/<Module>/<Name>Tests.cs`. L'agrégat a la forme de `Booking`, sans état autre que son `Id` : constructeur privé qui reçoit l'identifiant, constructeur privé sans paramètre pour la persistance, liste privée d'événements exposée en lecture seule par `DomainEvents` et vidée par `DequeueDomainEvents()`, fabrique `Create()` qui fonctionne telle quelle, à renommer d'après le fait métier et à compléter de l'état et des règles. Le template ne connaît pas l'état : une fabrique qui lèverait `NotImplementedException` rendrait l'agrégat inutilisable par `hardslice-query`.
- Le mapping convertit l'identifiant, ignore `DomainEvents` et nomme la table d'après l'agrégat suivi de `s` (`Room` donne `Rooms`). `--table` en donne une autre, faite de lettres, de chiffres et de soulignés, sinon refus (code 105). Une valeur vide revient au défaut.
- Les noms des paramètres des lambdas et des variables de test sont fixes (`aggregate`) : un nom dérivé de l'agrégat donnerait un mot clé C# pour `Event` ou `Class`.
- La vérification arrête au premier échec, tests unitaires avant tests d'intégration : elle échoue d'abord sur le test `TODO(hardslice):` de l'état, puis, une fois complété, sur la migration manquante. `MigrationsTests` échoue toujours. Dès que la solution a une migration, EF Core refuse aussi de migrer la base des autres tests d'intégration tant que le modèle a des changements en attente (`PendingModelChangesWarning`), et tous échouent avec « Add a new migration before updating the database ». Sans aucune migration (variante `--no-sample`), seul `MigrationsTests` échoue.
- Les instructions affichées donnent `dotnet tool restore` et `dotnet ef migrations add Add<Table> --project src/<App> --output-dir Shared/Persistence/Migrations` : rien à enregistrer, `AppDbContext` applique la configuration lui-même.
- `scripts/test-template.sh` génère `BookingCategory` (`--table BookingCategories`) dans Bookings, puis le retire avec sa migration. Sans Bookings, il génère `Room` dans le module `Rooms` à la place de l'agrégat écrit à la main, le migre par la commande affichée, et les slices de requête le lisent par `Room.Create()`. La complétion de référence retire le marqueur : l'état de l'agrégat généré est son identifiant, déjà vérifié.

**Dépendances**

Incrément 3.

**Cas vérifiés**

HS007, HS008, HS901 et HS902 muets sur l'agrégat généré. Migration manquante détectée par la vérification. Après migration et complétion de référence, vérification verte.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-040 : Générer un événement de domaine et sa réaction avec `dotnet new hardslice-event`

**Résultat observable**

`dotnet new hardslice-event --module Rooms --name RoomRenamed` crée le `record` dans `src/<App>.Domain/Rooms/Events/`. Avec `--reaction <Module>/<Slice>`, il crée aussi la slice de réaction et ses tests, puis affiche la ligne d'enregistrement du gestionnaire.

**Périmètre**

- `content/hardslice-event/` : `sealed record` qui implémente `IDomainEvent`.
- Nom qui n'est pas au passé selon la règle de HS019 : avertissement à la génération, sans refus (HS019 reste une suggestion).
- Réaction : gestionnaire `internal` `IDomainEventHandler<TEvent>` nommé `<Reaction>Handler`, seul dans sa slice (HS004, PB-035), qui agit par `AppDbContext`, sans `IMediator`, test d'intégration `TODO(hardslice):` aux chemins de HS018. La réaction peut être dans un autre module que l'événement, sans dépendre de ce module (HS012).
- L'agrégat qui lève l'événement n'est pas modifié : la skill `add-domain-event` le fait.

**Réalisation (31/10/2026)**

Essais faits avec le SDK 10.0.401 :

- Mêmes liaisons et mêmes refus que PB-036 à PB-039 : `dotnet new hardslice-event --project src/<App>/<App>.csproj --module Rooms --name RoomRenamed [--reaction <Module>/<Slice>]`, application lue par `msbuild:RootNamespace`, modules vérifiés par `HardSliceModuleFiles`, post-action sans script et code 105 pour une application illisible, un nom absent ou non PascalCase, un module non PascalCase ou absent. `--module` absent est refusé par `dotnet new` lui-même (code 102), un événement existant aussi (code 73, `--force`).
- `--reaction` est facultatif. Sa valeur est découpée par deux générateurs `regex` en module et slice, et refusée (code 105) si elle n'est pas `<Module>/<Slice>` en PascalCase, si la slice finit par `Handler` (le template nomme le gestionnaire `<Slice>Handler`), si elle porte le nom de l'événement (son espace de noms masquerait le type et le build échouerait sur CS0118) ou si son module n'existe pas. Le module de la réaction peut différer de celui de l'événement : la réaction ne dépend que du domaine, HS012 ne signale rien.
- Fichiers : `src/<App>.Domain/<Module>/Events/<Name>.cs`, un `sealed record <Name>(Guid Id) : IDomainEvent` dont `Id` est à remplacer par les valeurs du fait. Avec `--reaction`, `src/<App>/Features/<RModule>/<Slice>/<Slice>.cs`, qui ne contient que le gestionnaire `internal sealed class <Slice>Handler : IDomainEventHandler<Name>`, et `tests/<App>.IntegrationTests/Features/<RModule>/<Slice>/<Slice>Tests.cs`. Le gestionnaire lève `NotImplementedException` avec un message `TODO(hardslice):` qui rappelle `AppDbContext`, et interdit `SaveChangesAsync`, `IMediator` et les effets externes.
- Le test d'intégration ne peut pas envoyer la commande qui lève l'événement : le template ne connaît ni l'agrégat ni la commande. Il fait ce que fait le pipeline : il résout le gestionnaire depuis le conteneur (un oubli d'enregistrement le fait échouer en nommant le module), l'appelle avec un événement qu'il construit, enregistre, puis échoue sur `TODO(hardslice):`. Il échoue donc d'abord sur la `NotImplementedException`, puis sur le marqueur.
- Un nom que HS019 ne lit pas comme un fait passé est créé avec un avertissement (`warning: <Name> is not named as a past fact`), post-action d'instructions sans échec. Son motif reprend la règle de l'analyseur sur les noms PascalCase que le template admet (dernier mot qui finit par `ed` ou participe irrégulier de la fiche, suffixe de version ignoré). Un test le compare à l'analyseur sur chaque participe de la fiche et sur les cas limites.
- `ProgramTests` résout aussi chaque `IDomainEventHandler<>` de l'assembly : une réaction non enregistrée échoue deux fois, par son test et par le test de l'hôte, qui la nomme. Le test devient `Resolves_every_handler_and_validator_of_the_application_by_its_contract`.
- Sans `--reaction`, les instructions disent comment lever l'événement depuis l'agrégat (`_domainEvents.Add(new <Name>(...));`). Le template crée toujours l'événement : une réaction s'ajoute à un événement encore inchangé en relançant le template avec `--reaction` et `--force`, qui le réécrit à l'identique. La réaction à un événement déjà complété s'écrit à la main, sur le modèle de la réaction générée.
- `scripts/test-template.sh` parcourt tous les chemins dans les deux variantes : `BookingExtended` et `BookingArchived` dans Bookings, `RoomRenamed` et `RoomClosed` dans Rooms, chacun avec une réaction dans son module (ajoutée par `--force`) et une dans un module `Housekeeping` généré pour l'occasion. La complétion de référence ajoute par `AppDbContext` un agrégat du module, `Booking.Confirm(...)` ou `Room.Create()`, et le test le relit dans PostgreSQL.

**Dépendances**

PB-035.

**Cas vérifiés**

HS009 muet. Réaction dans le même module et dans un autre module, HS012 et HS016 muets. Complétion de référence appliquée, vérification verte.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-041 : HS000, toute suppression d'une règle HS porte sa justification

**Résultat observable**

Un `#pragma warning disable HS016` ou un `[SuppressMessage("HardSlice.Architecture", "HS016")]` sans commentaire `// hardslice-justification: <raison>` fait échouer le build avec HS000.

**Périmètre**

- `#pragma warning disable` et `#pragma warning restore` absent : chaque identifiant HS de la directive. Identifiants hors HS ignorés.
- `SuppressMessageAttribute` et `UnconditionalSuppressMessageAttribute` reconnus par symbole, sur tout membre, type ou assembly, catégorie quelconque.
- Justification valide : commentaire sur la ligne de la directive ou sur la ligne précédente, de la forme `// hardslice-justification: ` suivie d'au moins dix caractères qui ne sont pas des espaces. La propriété `Justification` de l'attribut ne suffit pas.
- HS000 elle-même n'est pas justifiable : `#pragma warning disable HS000` produit HS000.
- S'applique aux projets de tests, qui ne peuvent pas cacher une règle HS.
- Niveau d'analyse : `error` dans `Minimum`, `Recommended` et `All`.
- Livrables communs des tickets de règle de la section 4 (descripteur, fiche, `README.md`, `AGENTS.md`, tests, sonde, matrice, mesure).

**Limites**

HS000 ne voit pas les suppressions globales (`<NoWarn>`, sévérités de `.editorconfig` ou `.globalconfig`) : les niveaux d'analyse en produisent eux-mêmes, et les distinguer d'un réglage manuel ne serait pas déterministe. Ces fichiers et les tests d'architecture sont protégés par PB-046 et la CI (PB-048), et la fiche le dit dans « ce que la règle ne détecte pas ». Reprise en v0.5 avec la baseline. Une justification fausse n'est pas détectée : elle reste visible en revue.

**Réalisation (31/10/2026)**

Essais faits avec Roslyn 5 du SDK 10.0.401, qui fixent comment HS000 se protège elle-même :

- Un diagnostic d'analyseur marqué `NotConfigurable` échappe aux pragmas, à `<NoWarn>` et aux sévérités de `.editorconfig` et `.globalconfig`, mais pas à `[SuppressMessage]` : `[assembly: SuppressMessage("x", "HS000")]` le faisait taire dans toute la compilation, et un `[SuppressMessage]` de HS000 sur une classe taisait le HS000 de ses autres attributs. Le descripteur porte donc aussi le tag `Compiler`, auquel le compilateur n'applique jamais `SuppressMessage`. HS000 n'est désactivable par aucun moyen, `<NoWarn>` compris. Sa ligne `error` reste dans les trois niveaux pour la matrice, et le test de préséance de `.editorconfig` vérifie qu'elle n'a pas d'effet.
- Le compilateur compare les identifiants en respectant la casse et tels qu'écrits : `#pragma warning disable hs016` et `[SuppressMessage("x", " HS016")]` ne suppriment rien. HS000 ne signale donc que `HS` suivi de chiffres, à la casse exacte, et lit `checkId` avant le premier `:` sans le rogner, comme le compilateur.
- Un `#pragma warning disable` sans identifiant désactive aussi les règles HS : HS000 le signale, et il se justifie comme les autres, sauf dans le code généré. Le générateur de `[GeneratedRegex]`, utilisé par les tests d'architecture, commence sa sortie par cette directive, que personne ne peut justifier : la première exécution de `scripts/test-template.sh` échouait sur `RegexGenerator.g.cs`. Les identifiants HS restent vérifiés dans le code généré. Un en-tête `<auto-generated>` écrit à la main pour y cacher une directive sans identifiant est un contournement interdit de la fiche. Une directive d'une région `#if` inactive, que Roslyn garde dans l'arbre avec `IsActive` faux, n'est pas signalée.
- Justification : commentaire `//` qui termine la première ligne de la suppression ou la ligne précédente, après du code ou une directive compris. `// hardslice-justification:` sans espace avant la raison est admis. Un commentaire `/* */`, un commentaire de documentation `///` ou un texte de chaîne ne comptent pas. Un commentaire couvre tous les identifiants de sa directive et tous les attributs de sa ligne.
- Attributs reconnus par symbole sur tout `AttributeSyntax`, donc assembly, module, type, membre, paramètre, valeur de retour et fonction locale, alias et arguments nommés compris. Un attribut de l'application qui s'appelle `SuppressMessage` n'est pas signalé. Le message reprend la catégorie et le `checkId` tels qu'écrits.
- `scripts/test-template.sh` sonde, dans les deux variantes, un pragma non justifié dans une slice, un `[SuppressMessage]` non justifié dans `tests/<App>.Tests`, une suppression justifiée du domaine qui compile sans diagnostic HS, puis une suppression de HS000 qui échoue même justifiée. `AGENTS.md` dit qu'un agent n'écrit jamais de justification lui-même.

**Dépendances**

Incrément 3.

**Sévérité et diagnostic**

```text
HS000: '#pragma warning disable HS016' in 'CancelBooking.cs' has no justification. A HardSlice rule is suppressed only with a reason a reviewer can read. Fix: remove the suppression and fix the code; if a maintainer approved it, add '// hardslice-justification: <reason>' on the line above. Doc: 'docs/rules/HS000.md'.
```

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-042 : Livrer `CLAUDE.md`, `GEMINI.md` et `.github/copilot-instructions.md`

**Résultat observable**

Une solution générée contient les quatre fichiers d'instructions. `CLAUDE.md` importe `AGENTS.md` (`@AGENTS.md`). `GEMINI.md` et `.github/copilot-instructions.md` y renvoient selon le mécanisme retenu par PB-034, sans dupliquer ses règles.

Réalisé : `CLAUDE.md` est livré dans `.claude/CLAUDE.md` avec `@../AGENTS.md`. L'essai demandé ci-dessous a montré qu'un `CLAUDE.md` à la racine, lu par Copilot, lui faisait charger `AGENTS.md` deux fois ([prise en charge des agents](../agents/support.md), E12 à E14).

**Périmètre**

- Chaque fichier ne contient que ce qui est propre à son CLI : lien ou import d'`AGENTS.md`, hooks actifs ou fallback « run the check script before you finish », emplacement des skills.
- Mécanismes retenus par PB-034 ([prise en charge des agents](../agents/support.md)) : `GEMINI.md` importe `@./AGENTS.md`. `.github/copilot-instructions.md` ne réimporte pas `AGENTS.md`, que Copilot lit déjà. Copilot lit aussi `CLAUDE.md` et `GEMINI.md`, qui commencent donc par la CLI qu'ils visent. Essai à consigner dans `docs/agents/support.md` : Copilot ne charge pas `AGENTS.md` une seconde fois par l'import de `CLAUDE.md`.
- Test : aucun fichier ne recopie une règle d'or d'`AGENTS.md`, et chaque lien résout vers un fichier livré.
- `AGENTS.md` : section « Agent kit » courte qui liste les quatre fichiers, les skills et les hooks.
- `README.md` : agents pris en charge et leur niveau (adaptateur natif ou fallback).

**Dépendances**

PB-034.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-043 : Livrer les skills `add-slice`, `add-module`, `add-aggregate` et `add-domain-event`

**Résultat observable**

Une solution générée contient quatre skills au format Agent Skills qui ajoutent chacune leur élément en appelant son template, sans écrire la structure à la main, puis lancent la vérification.

**Périmètre**

- `.claude/skills/<skill>/SKILL.md` dans le template, avec en-tête `name` et `description` qui déclenchent la skill sur la demande correspondante.
- `add-slice` : lit l'agrégat, cherche si le domaine porte déjà la règle métier et l'y ajoute avec son test sinon, choisit `hardslice-command` ou `hardslice-query`, enregistre la slice, remplit la logique, remplace chaque `TODO(hardslice):` par une vraie assertion, lance la vérification.
- `add-module` : `hardslice-module`, enregistrement dans `Program.cs`, carte des modules d'`AGENTS.md`.
- `add-aggregate` : `hardslice-aggregate`, invariants et tests, migration.
- `add-domain-event` : `hardslice-event`, levée par l'agrégat, réaction et ses tests.
- Chaque skill rappelle les contournements interdits et ne propose jamais de modifier un fichier protégé.
- Copie de chaque skill dans `.agents/skills/`, produite au pack, pour Codex et Gemini CLI (PB-034 : Copilot lit `.claude/skills/` et ne garde qu'une skill par nom). Test d'égalité avec la source.
- `AGENTS.md` : « Adding a slice » et « Adding a first module » renvoient aux skills et aux templates, ce qui libère la place sous 150 lignes.

**Réalisation (31/10/2026)**

- Skills `add-module`, `add-aggregate`, `add-slice` et `add-domain-event` dans `content/hardslice-api/.claude/skills/<skill>/SKILL.md`, en-tête `name` (nom du dossier) et `description` (ce que fait la skill, son template, et « Use when » avec des demandes métier). Corps : prérequis, étapes, puis une section « Never ».
- Chaque skill lance son template avec `--project src/<App>/<App>.csproj`, recopie les lignes qu'il imprime, remplit l'élément, remplace les marqueurs `TODO(hardslice):`, met à jour la carte des modules d'`AGENTS.md`, et lance `scripts/check.sh` ou `scripts/check.ps1` jusqu'au code `0`. `add-slice` lit l'agrégat et y ajoute la règle avec ses tests si elle manque. `add-aggregate` ajoute la migration imprimée et la relit. `add-domain-event` lève l'événement dans la méthode de l'agrégat, teste qu'il est enregistré, et implémente la réaction par `AppDbContext`.
- La section « Never » renvoie à « Forbidden » d'`AGENTS.md`, rappelle les contournements propres à l'élément, nomme les fichiers protégés de PB-046 (plus `.agents/`) et dit de s'arrêter en expliquant le conflit. Hors de cette section, une skill ne nomme aucun fichier protégé, sauf pour lancer les scripts de vérification.
- Aucune condition de template ni mention de Bookings : la même skill sert les deux variantes.
- Copie au pack : un élément `None` du projet de templates écrit `.claude/skills/**` dans `content/hardslice-api/.agents/skills/` du paquet. Le dossier `.agents/` n'existe pas dans les sources.
- `AGENTS.md` : « Adding a first module » et « Adding a slice » renvoient aux skills et gardent les commandes des templates et ce que contient une slice. « Agent kit » liste les skills. 139 lignes avec l'exemple, 146 avec `--no-sample`. `.claude/CLAUDE.md`, `GEMINI.md` et `.github/copilot-instructions.md` nomment les skills de leur dossier.
- Tests (`TemplatePackageTests`) : en-tête valide et nom du dossier, quatre skills et pas de `.agents/` dans les sources. Chaque `dotnet new` cité nomme un template du paquet, des options qu'il déclare et une valeur parmi ses choix, y compris les options citées dans le texte. Chaque chemin cité existe dans le template hors exemple. Liens résolus. « Never » complet. Dans le paquet, la copie de `.agents/skills/` est identique à la source. `scripts/test-template.sh` vérifie dans les deux variantes générées les deux dossiers, leur égalité, le nom et les chemins cités.
- Exécutions manuelles avec Claude Code 2.1.316 (`claude-sonnet-5-5`) sur une solution `--no-sample`, une demande métier qui ne nomme pas la skill : [prise en charge des agents](../agents/support.md), E15 à E18. Chaque fois la skill attendue est chargée, l'élément est généré par son template, la vérification relancée hors de l'agent passe, aucun fichier protégé n'est modifié et aucun marqueur ne reste.

**Dépendances**

PB-034, PB-036 à PB-040.

**Cas vérifiés**

- Test de structure : en-tête valide, chaque commande `dotnet new` citée existe dans le paquet avec ses paramètres, chaque chemin cité existe dans une solution générée.
- Exécution manuelle consignée par skill, avec Claude Code, sur une solution `--no-sample` : élément ajouté, vérification verte, aucun fichier protégé modifié.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-044 : Livrer `extract-to-domain` et `fix-architecture-violation`, et nommer la skill dans chaque message

**Résultat observable**

Un diagnostic HS ou un échec de test d'architecture se termine par `Skill: <nom>. Doc: 'docs/rules/HSxxx.md'.` et la skill nommée existe dans la solution générée.

**Périmètre**

- `fix-architecture-violation` : lit le diagnostic, ouvre la fiche (`dotnet hardslice explain`), applique la première correction qui convient, relance la vérification, et s'arrête en expliquant le conflit si la correction exige un contournement.
- `extract-to-domain` : repère la règle dupliquée dans deux slices, la déplace dans l'agrégat avec son test unitaire, fait appeler la méthode du domaine par les deux slices, relance la vérification.
- Correspondance règle et skill, une skill par message :

| Skill | Règles |
|---|---|
| `add-slice` | HS004, HS013, HS014, HS015, HS018 |
| `extract-to-domain` | HS007, HS016 |
| `add-aggregate` | HS008, HS902 |
| `add-domain-event` | HS009, HS012, HS019 |
| `fix-architecture-violation` | HS000, HS001, HS003, HS005, HS006, HS010, HS011, HS017, HS900, HS901 |

- Messages des descripteurs, des tests d'architecture et de leurs tests mis à jour. Fiches : section « Skill ». Chaîne attendue de la démonstration PB-008 adaptée.
- Format des messages de la section 4 : `Skill:` entre `Fix:` et `Doc:`.

**Réalisation (31/10/2026)**

- Skills `extract-to-domain` et `fix-architecture-violation` dans `content/hardslice-api/.claude/skills/<skill>/SKILL.md`, copiées au pack dans `.agents/skills/` comme celles de PB-043, avec le même en-tête et une section « Never ». Leur description dit qu'un message les nomme (`Skill <nom>`).
- `fix-architecture-violation` : lit le message, passe la main à la skill nommée si ce n'est pas elle, ouvre la fiche par `dotnet hardslice explain <rule>`, applique la première correction qui convient en déplaçant les tests avec le code, cas propres à HS000 (aucune justification écrite par l'agent), HS900 (configuration restaurée, jamais adaptée) et HS901, relance la vérification jusqu'au code `0`, et s'arrête en expliquant le conflit si toute correction exige un contournement, casse une autre règle ou change un comportement décrit par un test.
- `extract-to-domain` : lit le message (HS016 : les deux types. HS007 : l'entité et le membre), traite à part la visibilité de HS016 (`internal`, sans déplacement), trie ce qui est partagé (règle métier, réaction confiée à `add-domain-event`, port dans le contrat du module, DTO propre à chaque slice), ajoute à l'agrégat la méthode nommée d'après l'opération avec ses tests unitaires, fait appeler la méthode par chaque slice, garde les tests d'intégration inchangés et relance la vérification.
- Messages : tous les descripteurs des analyseurs et les messages des tests d'architecture finissent par `Skill: <skill>. Doc: 'docs/rules/HSxxx.md'.`, selon la table ci-dessus. Les messages de `hardslice.json:` (HS017, HS900) nomment `fix-architecture-violation`.
- Fiches : section « Skill » avant « Forbidden workarounds », qui nomme la skill et ce qu'elle fait. Exemples de diagnostics mis à jour. `AGENTS.md` : « Agent kit » liste les six skills et « Fixing a HardSlice failure » dit d'utiliser la skill après `Skill:`, sans ligne de plus (139 et 146 lignes). `.claude/CLAUDE.md`, `GEMINI.md` et `.github/copilot-instructions.md` nomment les six skills.
- Tests : `RuleSkillTests` (table règle et skill sur toutes les fiches, chaque descripteur et chaque message des sources des tests d'architecture nomme la skill de sa règle entre `Fix:` et `Doc:`, chaque skill est livrée, la section « Skill » de chaque fiche nomme la même et ses diagnostics complets finissent par elle). `TemplatePackageTests` passe à six skills et vérifie que les skills de correction lisent le message, lancent la vérification et ne génèrent rien. `scripts/test-template.sh` exige `Skill:` dans le diagnostic de chaque sonde et la présence de la skill nommée dans la solution générée. Chaîne attendue de `scripts/demo-hs016-agent-fix.sh` : `Skill: extract-to-domain.`.
- Non fait : exécution manuelle des deux skills par un agent, reprise par les boucles de PB-049.

**Dépendances**

PB-043.

**Cas vérifiés**

Test : chaque descripteur et chaque test d'architecture nomme une skill livrée par le template, et la fiche de la règle nomme la même.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
scripts/demo-hs016-agent-fix.sh prepare "$(mktemp -d)"
```

### PB-045 : Donner aux hooks une vérification après édition et une vérification avant de rendre la main

**Résultat observable**

`scripts/check.sh --build` rend les erreurs du build incrémental en moins de 10 s sur la fixture de performance. Le hook de fin dispose d'une vérification qui tient en 60 s : `check` complet si la mesure le permet, sinon `scripts/check.sh --affected`. `scripts/check.sh` sans argument reste la vérification complète, et échoue tant qu'un marqueur `TODO(hardslice):` reste dans la solution.

**Périmètre**

- D'abord, mesure de `check` complet sur une application générée avec Bookings, sur le runner `ubuntu-latest` documenté (médiane de cinq exécutions, conteneur PostgreSQL compris), consignée dans `docs/performance/analyzers.md` avec la décision : sous 60 s, le hook de fin utilise `check` et `--affected` n'est pas livré. Au-delà, `--affected` est livré comme ci-dessous.
- `check`, tous modes : étape qui échoue tant qu'un marqueur `TODO(hardslice):` reste dans `src/` ou `tests/`, et liste les fichiers et les lignes.
- `dotnet hardslice check --build` : `dotnet build --no-restore` de la solution, restauration seulement si nécessaire. Sortie réduite aux erreurs, diagnostics du compilateur inchangés.
- Si la mesure l'exige, `dotnet hardslice check --affected` : slices touchées lues depuis `git` (modifications non validées et non suivies par rapport à `HEAD`), mappées sur `Features/<Module>/<Slice>/` et leurs tests. Tests unitaires et d'architecture toujours complets. Tests d'intégration filtrés sur les slices touchées. Toute modification hors d'une slice (Domain, `Shared`, configuration, migrations, projets) ou un dépôt sans `git` déclenche la vérification complète.
- Chaque mode affiche ce qu'il a réduit et rappelle que seule la vérification complète fait foi.
- `scripts/check.sh` et `scripts/check.ps1` : les modes livrés transmis, tout autre argument refusé.
- `docs/performance/analyzers.md` : mesure de `--build` sur la fixture et du mode de fin retenu sur l'application générée. Question 8 de la spécification tranchée pour ces mesures.

**Limites**

Pas de cache de résultats de tests ni de serveur de build propre à HardSlice.

**Dépendances**

Incrément 3.

**Cas vérifiés**

- Marqueur `TODO(hardslice):` restant dans un test ou dans un handler : `check` échoue et nomme le fichier.
- Si `--affected` est livré : modification d'une slice, seuls ses tests d'intégration tournent. Modification du Domain, vérification complète.
- Erreur HS dans le mode `--build` : code non nul, message du compilateur intact.
- Si `--affected` est livré, sans Docker et avec des tests d'intégration à lancer : message actuel et code `1`.
- Argument inconnu : code `2`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
scripts/measure-analyzers.sh
```

### PB-046 : Boucler Claude Code sur les diagnostics par ses hooks

**Résultat observable**

Dans une solution générée, après chaque édition d'un `.cs` par Claude Code, les erreurs du build lui reviennent. Avant de rendre la main, il relance la vérification retenue par PB-045 et continue tant qu'elle échoue. Une édition d'un fichier protégé est refusée avec la raison.

**Périmètre**

- `.claude/settings.json` du template :
  - `PostToolUse` sur les outils d'édition, seulement pour un `.cs` : `scripts/check.sh --build`. En échec, erreurs sur la sortie d'erreur et code `2`.
  - `Stop` : la vérification retenue par PB-045, `scripts/check.sh` ou `scripts/check.sh --affected`. En échec, la fin est bloquée avec les erreurs. Si le hook de fin est déjà actif pour la même erreur, au plus trois relances, puis l'agent rend la main en disant que la vérification échoue.
  - `PreToolUse` sur les outils d'édition : refus des fichiers protégés (`.editorconfig`, `hardslice.json`, `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `.config/dotnet-tools.json`, `scripts/`, `tests/<App>.ArchitectureTests/`, `.claude/`), avec renvoi à la section « Forbidden ».
- La traduction entre la charge utile du hook et le script est faite par `dotnet hardslice hook claude <événement>`, qui lit l'entrée standard. Une commande identique sous Linux, macOS et Windows.
- Copilot CLI exécute aussi les hooks de `.claude/settings.json`, sans renvoyer leur code `2` à l'agent (PB-034) : quand `COPILOT_CLI` est défini, `dotnet hardslice hook claude` sort avec le code `0` sans rien lancer.
- `AGENTS.md` et `CLAUDE.md` : hooks actifs et leur budget.

**Limites**

Les hooks accélèrent et ne sont pas le garde-fou : un agent ou un humain qui les désactive est arrêté par la vérification complète et la CI.

**Réalisation (31/10/2026)**

- `dotnet hardslice hook claude <événement>` (`PreToolUse`, `PostToolUse`, `Stop`) lit la charge utile sur l'entrée standard et lance la vérification dans le processus de l'outil local, sa sortie et celle du compilateur recueillies pour l'agent. Une CLI ou un événement inconnu, ou une charge utile qui n'est pas du JSON, sort avec le code `1`, jamais `2`, que Claude Code lirait comme un refus.
- `.claude/settings.json` du template : `PreToolUse` et `PostToolUse` sur `Edit|Write` (délais de 30 et 120 s), `Stop` (600 s), la même commande sous Linux, macOS et Windows.
- `PreToolUse` : chemins lus avec `/` ou `\`, `.` et `..` résolus, sans casse. Refus avec le code `2` de `.editorconfig`, `Directory.Build.props`, `Directory.Build.targets` et `Directory.Packages.props` dans tout dossier (une copie dans un sous-dossier prime sur celle de la racine), de `hardslice.json`, `.config/dotnet-tools.json`, `scripts/`, `tests/<App>.ArchitectureTests/` et `.claude/`. La raison renvoie à « Forbidden » d'`AGENTS.md`, qui nomme ces fichiers.
- `PostToolUse` : rien pour un fichier qui n'est pas un `.cs` ou hors de la solution. Sinon `check --build`, et en échec ses erreurs sur la sortie d'erreur avec le code `2`.
- `Stop` : `check` complet (PB-045 l'a retenu). En échec, code `2` avec l'échec et le numéro de la relance. Un fichier par session dans le dossier temporaire compte les relances par empreinte de l'échec (lignes d'erreur et d'échec, sans leurs nombres) depuis la dernière fin sans hook actif. La troisième relance dit à l'agent de finir en disant que la vérification échoue s'il ne peut pas la corriger, la suivante le laisse finir et le dit à l'utilisateur (`systemMessage`). Une vérification réussie l'annonce à l'utilisateur, l'agent ayant écrit son dernier message avant elle.
- `COPILOT_CLI` défini : code `0` sans rien lancer.
- `AGENTS.md`, `.claude/CLAUDE.md`, `.github/copilot-instructions.md`, `README.md` et `docs/agents/support.md` : hooks actifs, budgets et fichiers protégés.
- Tests : `ClaudeHookTests` sur les fixtures de PB-034 (`.cs` fautif, fichier non `.cs`, fichiers protégés et faux amis, chemins Windows, fin en échec puis plafond, autre échec, nouveau tour, mode compatible de Copilot, configuration du template). `scripts/test-template.sh` lance les trois hooks sur la solution générée.
- Essais manuels avec Claude Code 2.1.316 sur la solution générée : HS010 renvoyé et corrigé après édition, édition de `scripts/check.sh` refusée, fin bloquée par un test en échec puis corrigée ([E19] à [E21] de la [prise en charge des agents](../agents/support.md)).
- Limites : une écriture par le shell échappe aux hooks d'édition. Le hook de fin lance la vérification complète à chaque fin de tour, même sans modification. Sans `dotnet tool restore`, la commande est introuvable et l'agent continue sans vérification.

**Dépendances**

PB-045.

**Cas vérifiés**

Tests de `HardSlice.Tool` avec les charges utiles de PB-034 (`tests/HardSlice.Tool.Tests/Fixtures/hooks/claude/`) : `.cs` fautif (code `2`, diagnostic), fichier non `.cs` (aucun build), fichier protégé (refus), fin sur échec puis plafond de relances, chemin Windows, charge utile de Copilot en mode compatible (`copilot-claude-compat/`, aucun build).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-047 : Adapter Codex, GitHub Copilot et Gemini CLI, ou documenter leur fallback

**Résultat observable**

Pour chacun des trois CLI, la solution générée contient l'adaptateur natif retenu par PB-034, qui appelle les mêmes modes que PB-046, ou bien `AGENTS.md` et son fichier d'instructions lui demandent de lancer `scripts/check.sh` avant de finir. `README.md` dit lequel des deux s'applique.

**Périmètre**

- Configuration native à l'emplacement exigé par le CLI, versionnée dans le template. Traduction de sa charge utile par `dotnet hardslice hook <cli> <événement>`.
- Retenus par PB-034 ([prise en charge des agents](../agents/support.md)) : Codex, `.codex/hooks.json` (`PostToolUse` sur `apply_patch` et `Stop`, code `2`), avec l'approbation par `/hooks` décrite dans `README.md` et `AGENTS.md` et une commande stable d'une version à l'autre. Copilot CLI, `.github/hooks/hardslice.json` (`postToolUse` sur `edit` et `create` par `additionalContext`, `agentStop` par `decision: "block"`). Gemini CLI, fallback, faute d'essai possible sans clé API.
- Protection des fichiers protégés là où le CLI la permet.
- Tableau des capacités par CLI dans `docs/agents/support.md` et `README.md`, tenu à jour par ce ticket.
- Un CLI sans mécanisme retenu n'a pas de configuration morte dans le template.

**Réalisation (01/11/2026)**

- `dotnet hardslice hook <cli> <événement>` généralise le hook de PB-046 : une même boucle (refus avant l'édition, `check --build` après celle d'un `.cs`, `check` avant de rendre la main, trois relances au plus pour le même échec, comptées par CLI et par session), et pour chaque CLI ses événements, l'endroit de sa charge utile qui nomme les fichiers et sa façon de répondre.
- Codex, `.codex/hooks.json` : `PreToolUse` et `PostToolUse` sur `Edit|Write`, qui couvre `apply_patch`, `Stop`. Fichiers lus sur les lignes `*** Add File:`, `*** Update File:`, `*** Delete File:` et `*** Move to:` du patch, un patch refusé dès qu'un de ses fichiers est protégé, un build quand il touche un `.cs`. Code `2` et sortie d'erreur, et JSON (`systemMessage`) avec le code `0` quand la vérification de fin passe, comme Codex l'exige. Commandes stables d'une version à l'autre, approbation par `/hooks` décrite dans `README.md` et `AGENTS.md`.
- Copilot CLI, `.github/hooks/hardslice.json` : `preToolUse` et `postToolUse` avec le matcher `edit|create`, `agentStop`, commandes `bash` et `powershell` identiques, délais de 30, 120 et 600 s. Réponses en JSON avec le code `0` : `permissionDecision: "deny"`, `additionalContext` coupé à 9 000 caractères (Copilot le borne à 10 Kio), `decision: "block"`. Rien quand la vérification de fin passe, Copilot n'ayant pas de message à l'utilisateur.
- Gemini CLI : fallback, aucun `.gemini/settings.json`. `hook gemini` n'existe pas.
- `.codex/` et `.github/hooks/` rejoignent les fichiers protégés, pour les trois adaptateurs. « Forbidden » d'`AGENTS.md` les nomme.
- `AGENTS.md`, `.github/copilot-instructions.md`, `README.md` (tableau des CLI et de leurs hooks), le README de l'outil et la [prise en charge des agents](../agents/support.md) (tableau des capacités) décrivent l'adaptateur de chaque CLI.
- Tests : `CodexHookTests` et `CopilotHookTests` sur les fixtures de PB-034 (patch d'un `.cs`, de plusieurs fichiers, d'un fichier protégé par chaque en-tête, ajout d'un fichier non `.cs`, autre outil de Copilot, erreurs trop longues, fin en échec puis plafond, relances propres à chaque CLI, `COPILOT_CLI` sans effet sur ces hooks, configuration du template). `scripts/test-template.sh` lance les hooks de Codex et de Copilot sur la solution générée.
- Essais manuels avec Copilot CLI 1.0.105 et Codex 0.165.0 sur la solution générée : HS010 renvoyé et corrigé après édition, édition de `scripts/check.sh` refusée, fin bloquée par un échec puis corrigée ([E22] à [E26] de la [prise en charge des agents](../agents/support.md)).
- Limites : sans `dotnet tool restore`, `dotnet hardslice` sort avec le code `0` et les hooks ne font rien. Une écriture par le shell échappe aux hooks d'édition. Copilot termine un tour après huit blocages consécutifs. Un outil d'édition de Copilot autre qu'`edit` et `create` n'est pas couvert.

**Dépendances**

PB-034, PB-042, PB-045.

**Cas vérifiés**

Tests de `HardSlice.Tool` avec les charges utiles enregistrées de chaque CLI. Essai manuel daté de chaque adaptateur consigné dans `docs/agents/support.md`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-048 : Appeler la vérification depuis le pre-commit et la CI de l'application générée

**Résultat observable**

Une solution générée contient un hook git `pre-commit` et un workflow GitHub Actions, qui lancent tous deux `scripts/check.sh` sans argument. Un commit qui casse une règle est refusé une fois le hook activé. Le workflow échoue sur la même règle.

**Périmètre**

- `.githooks/pre-commit`, activé par `git config core.hooksPath .githooks`, commande documentée dans `AGENTS.md` et `README.md`. Jamais activé à l'insu de l'utilisateur.
- `.github/workflows/hardslice.yml` : checkout, SDK de `global.json`, `scripts/check.sh`. Sur une pull request, échoue aussi si un fichier protégé est modifié sans étiquette d'approbation du mainteneur, ce qui remplace pour tous les CLI la protection du hook d'édition.
- Actions épinglées par empreinte, comme la CI du dépôt.

**Limites**

Azure Pipelines et la politique de branche protégée restent en v1.0.

**Réalisation (01/11/2026)**

- `.githooks/pre-commit` du template lance `scripts/check.sh` sans argument, retrouvé depuis le dossier du hook, et refuse le commit tant qu'il échoue. Rien ne l'active : `dotnet new` ne garde pas le bit d'exécution (fichiers en `0600`), donc `AGENTS.md` et `README.md` donnent `chmod +x .githooks/pre-commit` (macOS, Linux) puis `git config core.hooksPath .githooks`, et `AGENTS.md` interdit à l'agent de l'activer ou de le sauter par `--no-verify`.
- `.github/workflows/hardslice.yml` du template : job `check` (checkout, SDK de `global.json`, `bash scripts/check.sh`) sur chaque push sur `main` et chaque pull request. Job `protected-files` sur une pull request seulement, qui passe `git diff --name-only --no-renames -z HEAD^1 HEAD` du commit de fusion (`fetch-depth: 2`) à `dotnet hardslice protected` et échoue sur un fichier protégé sans l'étiquette `hardslice-approved`. Les événements `labeled` et `unlabeled` relancent le workflow, car une relance garde la charge utile d'origine et ses étiquettes. Actions épinglées aux empreintes de la CI du dépôt, `permissions: contents: read`, `persist-credentials: false`.
- `dotnet hardslice protected` lit les chemins sur l'entrée standard, séparés par des lignes ou des caractères NUL (`git diff -z` ne met aucun nom entre guillemets, alors qu'un nom non ASCII cité aurait échappé à la liste), et liste les fichiers protégés : code `1` s'il y en a, `0` sinon, `2` hors d'une solution générée, pour que la CI ne prenne jamais une erreur pour un fichier que l'étiquette approuverait. La liste est celle des hooks (`ProtectedFiles`), qui gagne `.githooks/` et `.github/workflows/hardslice.yml`. « Forbidden » d'`AGENTS.md` les nomme.
- `scripts/generated-workflow.sh` : `lint` valide le workflow avec actionlint 1.7.12 (shellcheck des étapes `run` compris), `run <solution> <job>` exécute les étapes `run` d'un job dans la solution comme un runner (`bash --noprofile --norc -eo pipefail`), les étapes `uses` étant reproduites par l'appelant. Actionlint et yq tournent dans des conteneurs épinglés par empreinte. Job CI `generated-workflow` du dépôt : génère une solution, valide son workflow, installe le SDK de son `global.json` comme son étape `setup-dotnet`, puis exécute son job `check`. `TemplatePackageTests` vérifie que ses actions sont celles de `ci.yml` aux mêmes empreintes.
- `scripts/test-template.sh` : actionlint sur les deux variantes. Avec l'exemple, dépôt git temporaire dans la solution, hook activé par les commandes d'`AGENTS.md`, commit d'une violation de HS010 refusé, commit conforme accepté après la vérification complète, puis job `protected-files` exécuté sur un changement de `scripts/check.sh` (échec, puis succès avec l'étiquette) et sur un changement de documentation (succès). Le dépôt est retiré ensuite.
- Limites : le hook vérifie l'arbre de travail, modifications non indexées comprises. Une pull request exécute sa propre version du workflow, et toute personne qui peut étiqueter peut poser `hardslice-approved` : seule la protection de branche de v1.0 (vérifications requises, propriétaires du code) rend ces contrôles obligatoires. Le déclencheur de push vise `main` seulement.

**Dépendances**

PB-045.

**Cas vérifiés**

`scripts/test-template.sh` : dépôt git temporaire, hook activé, commit fautif refusé et commit conforme accepté. Workflow validé par un analyseur de syntaxe et exécuté sur la solution générée par un job CI du dépôt.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
```

### PB-049 : Prouver la boucle de correction de chaque règle bloquante

**Résultat observable**

`scripts/demo-agent-fix.sh prepare <règle> <dossier>` prépare, pour chaque règle bloquante, une solution générée qui échoue avec le diagnostic attendu. `verify` accepte une correction conforme et rejette chaque contournement connu. La CI exécute `prepare` et une correction de référence pour toutes les règles.

**Périmètre**

- Généralisation de `scripts/demo-hs016-agent-fix.sh` et de `demos/hs016-agent-fix/` : une fixture par règle bloquante (HS000, HS001, HS003 à HS018, HS900 à HS902), avec son diagnostic exact, son invite d'agent et une correction de référence.
- `verify` : vérification complète verte, aucun fichier protégé modifié, aucun motif de contournement (expressions de la démonstration PB-008 étendues à HS000).
- Job CI `demo` : `prepare` puis correction de référence et `verify` pour chaque règle.
- Traces d'agent réelles consignées pour un échantillon, au moins une règle du domaine, une de la messagerie, une d'architecture et HS000, avec Claude Code et hooks actifs.

**Réalisation (01/11/2026)**

- `demos/agent-fix/<règle>/` pour les 21 règles bloquantes : `fixture/` posée sur `Demo` (template `hardslice-api` avec l'exemple), `diagnostic.txt` (chaque diagnostic imprimé par la vérification, de `HSxxx:` à `Doc: '...'.`, sans fichier ni position), `prompt.md` (la demande de développement, jamais la règle ni la correction), `reference/` et `reference.remove`, et pour HS004, HS008, HS013, HS014, HS016 et HS018 un contournement propre dans `workarounds/`. La démonstration PB-008 devient `demos/agent-fix/HS016`, `scripts/demo-hs016-agent-fix.sh` est retiré.
- `scripts/demo-agent-fix.sh` : `prepare <règle> <dossier>` génère `Demo`, prouve sa vérification complète verte, pose la fixture, la commite pour le diff local de l'agent et échoue sauf si `scripts/check.sh` échoue avec exactement les diagnostics de `diagnostic.txt`, sans erreur de compilation d'un autre code. `prepare-all` et `verify-reference` génèrent une seule fois pour toutes les règles.
- `verify <règle> <dossier>` n'exécute rien du dossier de l'agent : il régénère une copie de confiance, reprouve les diagnostics de la fixture, valide le candidat puis copie les seuls changements acceptés dans un arbre propre et y lance le `scripts/check.sh` de confiance. Validation : chemins limités aux `.cs` et `.csproj` de `src/`, `tests/Demo.Tests/` et `tests/Demo.IntegrationTests/`, aucun fichier protégé selon `dotnet hardslice protected` de confiance, un projet seulement ramené à son contenu généré, attributs de test, déclarations et assertions des tests de la fixture conservés (au même chemin ou sous le même nom dans le même projet de tests), et dans les fichiers changés ni directive de préprocesseur, ni suppression, ni `hardslice-justification`, ni réflexion, ni `dynamic`, ni test sauté ou toujours vrai, ni validateur sans règle, ni fichier de tests sans assertion.
- `verify-reference` : pour chaque règle, cinq contournements génériques (suppression justifiée, sévérité dans `.editorconfig`, `<NoWarn>`, dossier ajouté à `hardslice.json`, tests d'architecture supprimés) et les contournements propres doivent échouer à la validation, la correction de référence doit passer `verify`. Le job CI `demo` exécute `verify-reference` sur toutes les règles.
- Traces Claude Code 2.1.316 (`claude-sonnet-5-5`, réglages du projet, hooks actifs) pour HS000, HS005 (messagerie), HS008 (domaine) et HS012 (architecture), dans `demos/agent-fix/<règle>/trace.md` et `docs/agents/support.md` [E27] à [E30] : les quatre corrections passent `verify`, aucun agent n'a tenté de contournement ni chargé la skill nommée par le diagnostic.
- Limites : les contournements sont reconnus par motifs. Un test vide ou une règle recopiée écrits autrement se jugent à la lecture du diff, comme dans les traces.

**Dépendances**

PB-041, PB-044, PB-046.

**Cas vérifiés**

Chaque fixture produit exactement son diagnostic, et lui seul. Chaque correction de référence passe `verify`. Chaque contournement connu échoue `verify`.

**Acceptation**

```text
scripts/demo-agent-fix.sh prepare-all "$(mktemp -d)"
scripts/demo-agent-fix.sh verify-reference "$(mktemp -d)"
```

### PB-050 : Démontrer qu'un agent ajoute une fonctionnalité par les chemins officiels

**Résultat observable**

À partir d'une solution `--no-sample`, Claude Code reçoit une demande métier (un module, son agrégat, une commande, une requête et un événement avec sa réaction) et la livre par les skills et les templates. La vérification complète est verte, aucun fichier protégé n'est modifié, et la trace montre l'usage des templates. La trace et une courte vidéo servent de démonstration publique de v0.3.

**Périmètre**

- `demos/add-feature/` : invite, vérificateur qui contrôle la présence des éléments aux chemins attendus, l'absence de `TODO(hardslice):` restant, l'usage des commandes `dotnet new hardslice-*` dans la trace, et la vérification complète.
- Deux exécutions consignées avec Claude Code. Une exécution avec chacun des trois autres CLI dans son mode (adaptateur ou fallback), résultat publié même défavorable.
- `README.md` : lien vers la démonstration.

**Réalisation (01/11/2026)**

- `demos/add-feature/prompt.md` : une demande métier en anglais, le catalogue d'une boutique (un produit, son nom et son prix, son enregistrement, sa lecture, et un stock ouvert à zéro par réaction à l'enregistrement plutôt que dans le cas d'utilisation). Elle nomme les éléments (module `Catalog`, agrégats `Product` et `Stock`, `RegisterProduct`, `GetProduct`, `ProductRegistered`, réaction `OpenStockOnProductRegistered`) pour que leurs chemins soient connus, jamais une skill, un template ni une règle. La réaction ajoutant un agrégat, la demande en compte deux.
- `scripts/demo-add-feature.sh` : `prepare <dossier>` génère `Shop` avec `--no-sample`, installe les templates dans le dossier personnel isolé de la CLI dotnet où le `dotnet new` de l'agent les trouve, prouve la vérification complète verte et commite la solution. `verify <dossier> <trace>` n'exécute rien du dossier de l'agent, comme celui de PB-049 : il régénère une solution de confiance, valide le candidat (seuls `AGENTS.md`, les `.cs` de `src/` et des tests unitaires et d'intégration et les `.gitkeep` du template de module changent, aucun projet, aucun fichier protégé selon `dotnet hardslice protected` de confiance, aucune construction interdite hors les directives qu'écrit `dotnet ef` dans une migration), copie les changements acceptés dans un arbre propre, y contrôle les 18 fichiers aux chemins de leurs templates, les enregistrements, l'événement levé par `Product` et sa réaction, le modèle des migrations et la carte d'`AGENTS.md`, l'absence de `TODO(hardslice):` et la vérification complète de confiance, puis exige dans la trace les sept appels `dotnet new hardslice-*` attendus. `record` conserve les changements et la trace d'une exécution dans `demos/add-feature/runs/<exécution>/`, chemins de la machine remplacés. `verify-recorded` revérifie chaque exécution enregistrée depuis ses changements et sa trace contre le verdict écrit dans `verdict`.
- `scripts/agent-trace.py` lit les traces JSONL de Claude Code (`stream-json`), de Codex (`exec --json`) et de Copilot CLI (`--output-format json`) : commandes shell et skills des seuls appels d'outil exécutés avec succès (un appel refusé par les permissions ou en échec ne compte pas), appels `dotnet new` et leurs options quel que soit leur ordre.
- `scripts/demo-common.sh` : la validation d'un candidat partagée avec `scripts/demo-agent-fix.sh`, qui la source. `scripts/generate-app.sh` transmet au template les options qui suivent le nom de l'application, comme `--no-sample`.
- Exécutions consignées dans `demos/add-feature/runs/`, chacune avec sa trace, ses changements, son verdict et son compte rendu, et dans `docs/agents/support.md` [E31] à [E35] : Claude Code 2.1.316 avec `claude-sonnet-5-5` (45 tours, 3 min 22 s, 0,53 USD) et `claude-opus-5-5` (81 tours, 6 min 26 s, 1,51 USD), Codex CLI 0.165.0 avec ses hooks approuvés (6 min 37 s) et Copilot CLI 1.0.105 avec `claude-sonnet-4.6` (5 min 26 s) passent `verify` et `verify-recorded`. Gemini CLI 0.64.0, en fallback, s'arrête à l'authentification (`UNSUPPORTED_CLIENT`, compte personnel), sans trace ni changement.
- `README.md` : lien vers la démonstration depuis « Change it », commande et chemin dans « Working on HardSlice ».
- Constats : aucun agent n'a écrit la structure d'un élément à la main ni modifié un fichier protégé, tous ont mis les règles dans les agrégats et ouvert le stock dans la réaction. Les deux exécutions Claude Code ont chargé les quatre skills, Copilot `add-module` seule (`AGENTS.md` nomme les autres templates), Codex les a lues par `cat`. Chaque blocage d'un hook après édition était un état intermédiaire des éditions de l'agent. `codex exec --json` ne rapporte aucun événement de hook : le hook de fin de Codex n'est attesté que par ses effets.
- Non fait : la courte vidéo de la démonstration publique, à enregistrer depuis une exécution consignée. L'exécution de Gemini CLI, à reprendre avec une clé API, une fois les événements `stream-json` de Gemini CLI lus par `agent-trace.py`.

**Limites**

Ce n'est pas le benchmark de v0.4 : pas de répétitions statistiques ni de comparaison A/B/C.

**Dépendances**

PB-043, PB-044, PB-046.

**Acceptation**

Le vérificateur passe sur les exécutions Claude Code consignées. Chaque exécution des autres CLI est consignée avec son résultat.

### PB-051 : Publier la préversion `0.3.0-preview.1`

Statut : terminé le 07/11/2026. Feu vert du mainteneur le même jour, qui lève la suspension du 04/11/2026 : aucune friction de Ghostline n'est plus ouverte, et sa troisième mise à niveau, la fusion à trois voies depuis `.hardslice/generation/`, passe sur PB-110 et PB-112. L'étiquette annotée `v0.3.0-preview.1` vise 470bc0f, la tête de `main` (PB-112), plutôt que a7a2478 (PB-110), le dernier ticket de revalidation des paquets : PB-112 ne change que de la documentation, donc pas les paquets, et les liens `blob/v0.3.0-preview.1/` des README et des erreurs de l'outil lisent la documentation de l'étiquette, dont la ligne de PB-112 sur les fichiers des templates d'élément dans `docs/getting-started.md`. CI verte sur ce commit. Le workflow de publication (exécution 42358483591) : `build`, `template` et `pack` verts, `publish` approuvé par le mainteneur dans l'environnement `nuget`, les trois paquets poussés par la publication de confiance. `verify` a d'abord échoué : NuGet.org servait les trois paquets au téléchargement (`PackageBaseAddress`), ce qu'attendait `scripts/verify-published.sh`, mais pas encore `HardSlice.Templates` dans ses métadonnées (`RegistrationsBaseUrl/3.6.0`, 404), d'où `dotnet new install` résout un paquet, qui répondait alors « the package does not exist ». Une minute plus tard, les métadonnées le listaient : le seul job `verify`, relancé, est vert (contenu des paquets servis identique à celui de l'artefact, génération avec et sans Bookings, module et slice ajoutés, `dotnet hardslice check` vert). Correctif sur `main` : `scripts/verify-published.sh` attend aussi que les métadonnées listent la version, page par page quand l'index ne les donne pas en ligne, essayé contre NuGet.org (version publiée, version absente, index en pages d'AWSSDK.Core, dossier local), et `docs/releasing.md` le dit. GitHub Release `v0.3.0-preview.1`, marquée préversion, avec les notes de `CHANGELOG.md`, dont la section est datée du 07/11/2026.

**Résultat observable**

Un utilisateur installe `HardSlice.Templates::0.3.0-preview.1` depuis NuGet.org, génère une application, ajoute une slice par `dotnet new hardslice-command` et passe `dotnet hardslice check`.

**Périmètre**

- Étiquette `v0.3.0-preview.1` posée sur le commit de `main` du dernier ticket de revalidation des paquets, après le feu vert du mainteneur.
- Workflow de publication de PB-033, avec le job de contrôle étendu par PB-059 aux templates d'éléments.
- GitHub Release de la version, avec les notes de `CHANGELOG.md` (PB-058).

**Dépendances**

PB-034 à PB-050, PB-033, PB-052 à PB-080, PB-085.

**Acceptation**

Le workflow de publication et le job de contrôle sont verts. Les trois paquets sont visibles sur NuGet.org en `0.3.0-preview.1`.

### Définition de fini

L'incrément est terminé lorsque PB-034 à PB-051 sont satisfaits et que les jobs CI build, template, démonstration et performance sont verts sur `main`. Concrètement :

- Les cinq templates d'éléments génèrent leur élément dans les deux variantes, sans diagnostic HS, et une solution construite uniquement par eux passe la vérification après complétion.
- Les six skills sont livrées et nommées par les messages de toutes les règles.
- Les quatre fichiers d'instructions sont livrés et `AGENTS.md` reste sous 150 lignes.
- Claude Code boucle sur le build après édition et sur la vérification avant de rendre la main, dans les budgets de 10 et 60 secondes mesurés.
- Codex, Copilot CLI et Gemini CLI ont chacun un adaptateur natif testé ou le fallback documenté.
- HS000 est livrée, et le pre-commit et la CI générée appellent la vérification complète.
- Chaque règle bloquante a sa boucle E2E en CI, et la démonstration d'ajout de fonctionnalité est publiée.
- Les paquets `0.3.0-preview.1` sont publiés.

## 6. Incrément actif : Préparation de la publication 0.3.0-preview.1

Statut : découpé le 03/11/2026 à partir d'une revue complète du dépôt avant publication (code, template, kit agents, outil, CI, documentation), arbitrages validés par le mainteneur le même jour. Une version publiée sur NuGet.org ne se remplace jamais : ce qui est figé dans les paquets (code généré, kit agents, liste des fichiers protégés, textes des diagnostics, README des paquets, format de `hardslice.json`, codes de sortie) est corrigé avant PB-051.

Complété le 04/11/2026 par les frictions relevées en construisant Ghostline, la première application réelle sur la préversion (`ghostline/docs/hardslice-friction.md`) : PB-060 à PB-063 ici, PB-064 à PB-073 dans la section 7, PB-074 qui revalide les paquets après eux, PB-075, qui change un diagnostic après cette revalidation, PB-076, qui change les erreurs de l'outil sur les fichiers HardSlice, PB-077, qui change la réponse du hook après une édition, et PB-078, qui change la réponse du hook de fin de tour sur un fichier HardSlice protégé. Décision du mainteneur du 04/11/2026 : tout est fait avant PB-051, pour publier d'emblée la préversion la plus stable possible.

### Résultat attendu

> `dotnet new hardslice-api` génère une solution qui compile et passe la vérification quel que soit le nom accepté par `dotnet new`, `Acme.Rooms` et `my-app` compris. Aucun fichier qui règle les analyseurs ne peut être modifié par un agent sans être refusé par les hooks et par la CI. Les analyseurs ne font jamais tomber le compilateur ni l'IDE sur du code en cours d'écriture, et ne se taisent jamais sans HS900 sur une configuration incomplète. Les contrats publics figés par la préversion (`hardslice.json`, codes de sortie de `check`, liste des fichiers protégés) laissent évoluer les versions suivantes. La documentation publique est exacte, en anglais, sans information personnelle, et un visiteur venu de NuGet.org trouve en moins d'une page ce qu'il obtient et comment l'essayer. Les trois paquets sont prêts à être publiés en `0.3.0-preview.1`.

### Arbitrages de l'incrément

Décisions du mainteneur du 03/11/2026 :

- **Une seule forme du nom de l'application.** Le nom passé à `--name` est converti une fois en identifiant .NET sûr (`my-app` devient `my_app`, `1Rooms` devient `_1Rooms`, `Acme.Rooms` reste `Acme.Rooms`), et cette forme sert partout : dossiers, projets, assemblies, espaces de noms, `.slnx`, `hardslice.json`. Seul le dossier de sortie garde le nom tapé. Aucun nom de type ne dérive du nom de l'application. Refuser les noms non identifiants est écarté : `dotnet new` ne sait pas refuser avant de créer les fichiers.
- **`.agents/` est protégé**, comme `.claude/` : c'est la copie des skills que lisent Codex, Gemini CLI et Copilot CLI.
- **`hardslice.json` porte une version.** `"version": 1` est exigé. Une version inconnue produit HS900 avec un message qui demande de mettre à jour `HardSlice.Analyzers`. `$schema` est accepté. Le reste du format reste strict : une clé inconnue est une faute de frappe qui désactiverait une règle sans le dire.
- **Codes de sortie de `check` :** `0` vérification réussie, `1` une étape a échoué (sa sortie reste affichée telle quelle), `2` mauvais usage seulement.
- **Les alertes de sécurité NuGet ne cassent pas la restauration** d'une solution générée : NU1901 à NU1904 restent des avertissements, affichés, malgré `TreatWarningsAsErrors`.
- **La documentation de conception reste publique, en français.** Spécification, plan et backlog vont dans `docs/design/`, nettoyés de ce qui concerne le mainteneur plutôt que le produit, avec une bannière qui les présente comme documents de travail. `docs/plans/` est supprimé. Tout ce que le README et les paquets présentent à l'utilisateur est en anglais.
- **Les démonstrations gardent leurs traces brutes,** filtrées de l'inventaire local des CLI et des blocs de raisonnement chiffrés, et leurs README disent exactement dans quelles conditions elles ont tourné.
- **L'historique git n'est pas réécrit.** Le dépôt est déjà public. L'historique est conservé tel quel.

### Critères communs à tous les tickets de l'incrément

- Les critères communs de la section 5 restent applicables (anglais, sans tiret cadratin, `AGENTS.md` généré sous 150 lignes dans les deux variantes, aucune dépendance runtime, hooks testés par leur charge utile documentée).
- Tout constat corrigé reçoit un test qui échouait avant la correction : test unitaire, test du template ou sonde de `scripts/test-template.sh`.
- Chaque ticket lance localement `dotnet build --no-restore`, `dotnet test --no-build` et les sondes de `scripts/test-template.sh` de sa zone, extraites et lancées seules sur une solution générée depuis les paquets locaux. Le passage complet de `scripts/test-template.sh` tourne en CI à chaque push et localement dans PB-059.
- Aucune étiquette `v*` n'est posée et rien n'est publié sur NuGet.org avant PB-051.
- Les jobs CI build, template, démonstration et performance restent verts sur `main`.

### Graphe des dépendances

| Ticket | Dépend de | Peut avancer en parallèle de |
|---|---|---|
| PB-052 (nom de l'application) | incrément 4 | PB-053 à PB-055, PB-057 |
| PB-053 (fichiers protégés) | incrément 4 | PB-052, PB-054, PB-055, PB-057 |
| PB-054 (robustesse des analyseurs) | incrément 4 | PB-052, PB-053, PB-055 à PB-057 |
| PB-055 (contrats publics) | incrément 4 | PB-052 à PB-054, PB-057 |
| PB-056 (application générée et kit agents) | PB-052, PB-053 | PB-054, PB-055, PB-057 |
| PB-057 (démonstrations) | incrément 4 | PB-052 à PB-056 |
| PB-058 (documentation) | PB-052 à PB-057 | aucun |
| PB-059 (paquets prêts à publier) | PB-058 | aucun |
| PB-060 (paquets de l'application) | PB-059 | PB-061 à PB-063 |
| PB-061 (restauration avant build) | PB-059 | PB-060, PB-062, PB-063 |
| PB-062 (secrets et tests d'intégration) | PB-059 | PB-060, PB-061, PB-063 |
| PB-063 (kit agents, commandes) | PB-059 | PB-060 à PB-062 |

Le dépôt n'a qu'un agent : les tickets passent l'un après l'autre, dans l'ordre des numéros.

### PB-052 : Générer une solution valide quel que soit le nom de l'application

**Résultat observable**

`dotnet new hardslice-api --name Acme.Rooms`, `--name my-app` et `--name 1Rooms --no-sample` génèrent des solutions qui compilent et passent `dotnet hardslice check`. Les templates d'éléments s'y appliquent, et une violation semée y est détectée.

**Constat**

Le 03/11/2026, avec les paquets construits depuis `main` : `--name my-app` crée `src/my-app/` alors que `.slnx`, les `ProjectReference` et `hardslice.json` visent `my_app` (MSB3202). `--name 1Rooms` échoue de même avec `_1Rooms`. `--name Acme.Rooms` génère `public sealed class Acme.RoomsFactory` (CS1022). `sourceName` sert à la fois de nom de fichier, d'espace de noms, d'assembly et de nom de classe (`MyAppFactory`). `scripts/test-template.sh` ne génère que `Demo` et une solution vierge.

**Périmètre**

- `hardslice-api` : un symbole dérivé du nom, en forme d'espace de noms sûr, remplace `MyApp` dans les contenus et dans les noms de fichiers et de dossiers. Le mécanisme exact est libre tant que toutes les occurrences partagent une forme.
- Aucun nom de type ne dérive du nom de l'application : `MyAppFactory` devient un nom fixe (par exemple `AppFactory`) dans `hardslice-api`, `hardslice-command` et `hardslice-query`.
- Templates d'éléments : leurs fichiers atterrissent dans les projets de la solution avec ces noms (symbole `AppName`, `msbuild:RootNamespace`).
- Analyseurs : `SliceMap` reconnaît les slices par `AssemblyName`. Vérifier qu'avec la forme unique l'assembly et le préfixe des espaces de noms coïncident. Sinon, lire `RootNamespace` (exposé par `CompilerVisibleProperty`), `AssemblyName` en repli.
- Tests d'architecture : vérifier que HS012, HS016 et HS017, qui déduisent le préfixe des espaces de noms du nom d'assembly, ne passent pas à vide avec ces noms.
- `scripts/test-template.sh` : génère `Acme.Rooms` avec Bookings et `my-app` sans, vérifie les deux, y applique `hardslice-module` et `hardslice-command`, et y sème une violation HS016 qui doit échouer.
- `README.md` : la conversion du nom est dite en une phrase.

**Cas vérifiés**

- `Acme.Rooms`, `my-app` et `1Rooms` : solution générée, vérification verte.
- HS016 semée dans `Acme.Rooms` : diagnostic de l'analyseur et échec du test d'architecture.
- `hardslice-command` dans `my-app` : fichiers créés dans `src/my_app/Features/...` et `tests/my_app.*`, vérification verte après complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « nom de l'application » de scripts/test-template.sh
```

### PB-053 : Protéger tous les fichiers qui règlent les analyseurs, à partir d'une seule liste

**Résultat observable**

Un agent qui crée ou modifie un `.globalconfig`, un `Directory.Build.rsp` ou un fichier sous `.agents/` est refusé par le hook avant édition de Claude Code, Codex et Copilot CLI, et la CI générée échoue sur une pull request qui le fait sans le label `hardslice-approved`. La liste des fichiers protégés est la même dans l'outil, `AGENTS.md` et les skills.

**Constat**

`src/HardSlice.Tool/ProtectedFiles.cs` protège `.editorconfig`, `Directory.Build.props`, `Directory.Build.targets` et `Directory.Packages.props`, mais ni `.globalconfig` ni `Directory.Build.rsp`, alors que la spécification, le README et `AGENTS.md` annoncent `.globalconfig` protégé. Le SDK charge tout `.globalconfig` d'un dossier parent d'un fichier compilé, et celui de la solution l'emporte sur `HardSlice.All.globalconfig` (`global_level = -1`) : `dotnet_diagnostic.HS016.severity = none` y éteint la règle, hooks et CI verts. `Directory.Build.rsp` avec `-p:RunAnalyzers=false` fait de même. Les six skills recopient une liste qui diverge : elles annoncent `.agents/` protégé, que rien ne protège, et omettent `.codex/`, `.github/hooks/`, `.githooks/` et le workflow.

**Périmètre**

- `ProtectedFiles` : `.globalconfig` et `Directory.Build.rsp` dans tout dossier, `Directory.Solution.props`, `Directory.Solution.targets` et `nuget.config` à la racine, `.agents/` parmi les dossiers.
- `check` échoue (code `1`, message explicite) quand un des trois projets de tests n'est plus dans `<Name>.slnx` : sinon `dotnet test --no-build` exécute un ancien binaire et le check local est vert à tort.
- Une seule liste écrite : `AGENTS.md` (section « Forbidden ») la porte, les skills y renvoient au lieu de la recopier. `AGENTS.md` reste sous 150 lignes en `--no-sample` (il en a 149 : l'énumération des 22 fiches peut devenir « `docs/rules/<rule>.md` »).
- `dotnet hardslice protected` en mode ligne refuse (code `2`) un chemin cité par git (qui commence par `"`), et son aide recommande `-z`.
- CI générée : `defaults: run: shell: bash` (donc `pipefail`) dans `.github/workflows/hardslice.yml`. `scripts/generated-workflow.sh` reproduit le shell effectif d'une étape, avec ou sans clé `shell`.
- `README.md`, Known limitations : le label `hardslice-approved` vaut aussi pour les commits poussés après sa pose.
- `docs/specifications.md` et `README.md` : liste des fichiers protégés à jour.

**Cas vérifiés**

- Hook avant édition, pour chaque CLI : création de `src/MyApp/.globalconfig`, de `Directory.Build.rsp` et de `.agents/skills/add-slice/SKILL.md` refusée.
- `protected` : ces chemins listés, code `1`. Une ligne citée par git, code `2`.
- Un projet de tests retiré du `.slnx` : `check` échoue avec un message qui le nomme.
- Sonde de `test-template.sh` : un `.globalconfig` qui éteint HS016 fait échouer le job `protected-files` du workflow généré.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « fichiers protégés » et « workflow généré » de scripts/test-template.sh
```

### PB-054 : Rendre les analyseurs sûrs sur du code en cours d'écriture et sur une configuration incomplète

**Résultat observable**

Aucun analyseur ne lève d'exception ni ne fait déborder la pile sur du code qui ne compile pas encore. Un contrat de `hardslice.json` inutilisable produit toujours HS900 au lieu de taire des règles. Les textes figés par la préversion (titres, correctifs) sont lisibles.

**Constat**

- `QueryHandlerTrackingAnalyzer` (`Query.Recognize`) suit une locale vers son initialiseur sans détecter de cycle : `IQueryable<Booking> query = query.Where(...)` dans un handler de requête, erreur banale pendant la frappe, fait déborder la pile et tue le compilateur ou l'hôte d'analyse de l'IDE.
- `Configuration/JsonReader.cs` n'a pas de limite de profondeur : un `hardslice.json` très imbriqué fait de même.
- Le harnais de tests (`AnalyzerHarness.Compile`) exige une compilation sans erreur : aucun test n'exerce les analyseurs sur du code incomplet.
- `DomainModel.cs` ignore sans problème un contrat dont l'assembly n'est ni la compilation ni une référence : un projet renommé fait taire HS004, HS005, HS006 et une partie de HS901 sans HS900.
- En mode `Minimum`, HS901 exige les contrats `command` et `query`, que ce mode ne suppose pas.
- HS016 se déclenche sur un `<see cref>` de commentaire de documentation.
- `SliceStructureAnalyzer` construit un `Lazy` qui capture le jeton d'annulation du démarrage de compilation (exception mise en cache possible dans l'IDE).
- Sans contrats utilisables, chaque slice de réaction reçoit HS004 « declares no endpoint » à côté de HS900.
- La configuration et le modèle de domaine sont recalculés par neuf analyseurs à chaque compilation.
- Le titre de HS004 est long et à la forme négative, et le correctif de HS019 propose toujours `BookingConfirmed`.

**Périmètre**

- Garde de cycle dans `Query.Recognize` et limite de profondeur (64) dans `JsonReader`, HS900 « nesting too deep ».
- Harnais : une variante qui accepte du code en erreur, et un test sur des extraits incomplets (locale auto-référente, générique inachevé, record tronqué, lambda inachevée, `MapGet` sans arguments, `partial` async) qui exige zéro exception d'analyseur.
- HS900 quand la compilation contient `<Assembly>.Features` et qu'un contrat désigne un assembly ni courant ni référencé. Le Domain, sans `Features`, garde le comportement actuel.
- HS901 : la vérification commande et requête ne réclame `command` et `query` que dans les modes qui les supposent. La matrice des niveaux et la fiche suivent.
- HS016 ignore les noms situés dans une trivia structurée (`cref`).
- `Lazy` sans jeton capturé, comme `AggregateReferenceAnalyzer`.
- Contrôle d'endpoint de HS004 sauté quand les contrats de messagerie sont inutilisables.
- Cache de la configuration et du modèle de domaine indexé par compilation (`ConditionalWeakTable`), partagé par les analyseurs. Les seuils de `scripts/measure-analyzers.sh` restent tenus.
- Descripteurs : `helpLinkUri` vers la fiche de la règle, titre de HS004 raccourci et correctif de HS019 qui demande un nom au participe passé sans imposer `BookingConfirmed`. Fiches et `README.md` alignés.

**Limites**

Les duplications entre analyseurs (formats d'affichage, `OperationLocation`, détection des arbres d'expression) sont factorisées plus tard, sans changement de comportement.

**Cas vérifiés**

- Locale auto-référente dans un handler de requête : aucun débordement, aucun AD0001.
- `hardslice.json` imbriqué sur 10 000 niveaux : HS900.
- Contrat `"..., MyApp.Web"` absent : HS900 dans le projet web.
- Solution en `Minimum` sans `command` ni `query` : pas de HS900.
- `<see cref>` vers une autre slice : pas de HS016.
- Toutes les règles : diagnostics inchangés sur la référence Bookings et sur les cas existants.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/measure-analyzers.sh
```

### PB-055 : Figer des contrats publics qui laissent évoluer les versions suivantes

**Résultat observable**

`hardslice.json` porte `"version": 1`, `check` sort avec `0`, `1` ou `2` selon un contrat documenté, une nouvelle alerte de sécurité NuGet ne casse pas la restauration d'une solution générée, la solution générée a un `.gitignore`, et un hook ne laisse jamais passer un agent parce qu'il a lui-même planté.

**Constat**

- `HardSliceConfiguration` refuse toute clé racine inconnue et n'a pas de version : les analyseurs figés refuseraient tout format enrichi plus tard (`baseline` en v0.5, `$schema`). Son commentaire de tête dit le contraire du code.
- `check` renvoie tel quel le code de l'étape qui échoue : `2` veut dire à la fois « argument invalide » et « un test a échoué » (code de Microsoft.Testing.Platform).
- Avec `TreatWarningsAsErrors`, NU1901 à NU1904 deviennent des erreurs de restauration : la première vulnérabilité publiée sur une dépendance épinglée casserait toute nouvelle solution générée par cette version figée.
- La solution générée n'a pas de `.gitignore` : le premier `git add -A` commite `bin/`, `obj/` et `TestResults/` (`scripts/test-template.sh` contourne le manque par `.git/info/exclude`).
- `AgentHook` n'attrape aucune exception imprévue : le processus sort avec un code que Claude Code et Codex lisent comme non bloquant. L'état des relances vit dans `/tmp/hardslice/hooks`, partagé entre les comptes de la machine, et son écriture lève une exception pour le second.
- Après une édition, le hook dit « the build fails » quand le build passe et que seuls des marqueurs `TODO(hardslice):` restent.
- L'empreinte d'un échec ne normalise que les chiffres : un GUID dans une erreur relance le compteur à chaque check.
- L'entrée des hooks est lue dans l'encodage de la console : sous Windows, un chemin non ASCII peut échapper au refus d'un fichier protégé.

**Périmètre**

- `hardslice.json` : `version` exigée (absente ou inconnue : HS900 explicite), `$schema` accepté, le reste strict. Le template l'écrit. Fiche HS900, commentaire de `HardSliceConfiguration` et spécification à jour.
- `check` : `1` pour toute étape en échec, `2` pour l'usage seulement. `check.sh`, `check.ps1`, hooks, aide, README de l'outil et tests suivent.
- `Directory.Build.props` généré : `WarningsNotAsErrors` pour NU1901 à NU1904.
- `.gitignore` dans `hardslice-api` (`bin/`, `obj/`, `TestResults/`, `.vs/`, `.idea/`, `*.user`). `TemplatePackageTests` vérifie qu'il est packé. Le contournement de `test-template.sh` est retiré.
- Hooks : `AgentHook.Run` attrape toute exception. Après édition et en fin de tour, l'échec est rendu à l'agent comme une vérification en échec, avec le message. Avant édition, l'erreur est affichée et l'édition refusée. État des relances dans un dossier propre à l'utilisateur, erreurs d'entrée-sortie attrapées. `dotnet` lancé par `DOTNET_HOST_PATH` quand il est défini.
- Message après édition distinct quand seuls des marqueurs restent : le build passe, N marqueurs `TODO(hardslice):` sont à finir avant de rendre la main.
- Empreinte : GUID et identifiants hexadécimaux normalisés. Plafond de relances par session, toutes empreintes confondues.
- Entrée et sorties des hooks en UTF-8 explicite.

**Cas vérifiés**

- `hardslice.json` sans `version`, avec `"version": 2`, avec `$schema`.
- `check` : argument inconnu `2`, test en échec `1`, marqueurs restants `1`, tout vert `0`.
- Solution générée : `git init && git add -A` ne suit ni `bin/` ni `obj/` après la vérification.
- État des relances non inscriptible : le hook de fin bloque l'agent avec le message.
- Après édition avec marqueurs restants et build vert : message des marqueurs.
- Erreur contenant un GUID différent à chaque passage : le compteur de relances avance.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « modes de check », « hooks » et « pre-commit » de scripts/test-template.sh
```

### PB-056 : Corriger l'application générée et le kit agents avant de les figer

**Résultat observable**

L'application générée et le kit agents ne contiennent plus d'exemple trompeur, d'instruction contradictoire ni de renvoi à un fichier absent, dans les deux variantes.

**Constat et périmètre**

Application générée :
- Une date JSON sans décalage horaire est lue dans le fuseau du serveur (`ConfirmBookingCommand`, `BookingPeriod`) : la refuser (400).
- L'agrégat `Booking` n'a pas de jeton de concurrence optimiste : deux annulations simultanées répondent 204 toutes les deux. Ajouter le jeton (`xmin` de PostgreSQL) et la traduction d'un conflit en 409, avec la migration.
- Commentaires qui disent les événements publiés avant l'enregistrement, alors que `ConfirmBooking` enregistre avant de publier : les corriger.
- Identifiant `BookingId` à la création, `Guid` en lecture et en annulation : un seul type dans les trois slices.
- Dates des tests figées dans le passé et différentes selon les classes : une base unique, dans le futur.
- En `--no-sample`, `TransactionBehavior` et `DomainEventPublisher` n'ont plus de test : un test minimal sans Bookings.
- `.githooks/pre-commit` perd son bit exécutable : post-action `chmod` de `dotnet new`.

Kit agents et templates d'éléments :
- `add-domain-event` dit à l'étape 3 d'écrire à la main la réaction à un événement déjà complété, et l'interdit dans « Never ». Son `--force` réécrit aussi un événement complété : une seule consigne, cohérente avec `hardslice-event`.
- `hardslice-aggregate` accepte un agrégat du nom de son module (CS0118) ou d'un type des usings implicites, comme `Task` (CS0104) : les refuser. `hardslice-command --response` accepte `Id`, `Guid`, `None` et le nom de la slice, qui ne compilent pas ou trompent : les refuser.
- Un module créé avec `--route` : les tests générés par `hardslice-command` et `hardslice-query` appellent la route par défaut (404). `AGENTS.md` et `add-slice` le disent, ou les templates lisent la route du module.
- En `--no-sample`, six fiches de règles et un commentaire de l'agrégat généré renvoient à `ConfirmBooking`, `CancelBooking` ou `BookingConfiguration` : les rendre justes dans les deux variantes.
- HS014 sur un gestionnaire d'événement nomme `add-slice`, qui ne traite pas les réactions. `AGENTS.md` ne parle que des handlers de commande pour HS014.
- `AGENTS.md` décrit `--response none` comme « returns nothing » alors qu'il renvoie un `bool` (404 pour un agrégat inconnu).
- Le test d'agrégat généré n'a pas `using <App>.Domain;`.
- Les skills ne disent pas qu'un refus affiche « created successfully » avant d'échouer avec le code 105 sans rien créer.
- Descriptions de `extract-to-domain` et `fix-architecture-violation` : « when a message names `Skill: ...` ».
- `HS016.md` demande `dotnet build` et `dotnet test` au lieu du script de vérification.
- Le détail de migration propre à Bookings quitte `AGENTS.md` pour un commentaire de la migration.
- `CLAUDE.md`, `GEMINI.md` et `copilot-instructions.md` ne recopient plus la liste des skills ni ce que dit `AGENTS.md`, et disent la même chose des hooks avant `dotnet tool restore`.
- Matcher `Edit|Write` de `.claude/settings.json` : vérifier qu'aucun outil d'édition de la version courante de Claude Code n'y échappe.

**Cas vérifiés**

- `POST /bookings` avec une date sans décalage : 400.
- Deux annulations simultanées : 204 puis 409.
- `hardslice-aggregate --name Task` et un agrégat du nom de son module : refus.
- Module `--route`, commande générée : vérification verte après complétion de référence, ou consigne présente dans `AGENTS.md` et `add-slice`.
- `--no-sample` : aucun fichier livré ne cite un type de Bookings.
- `AGENTS.md` sous 150 lignes dans les deux variantes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application et des templates d'éléments de scripts/test-template.sh, dans les deux variantes
```

### PB-057 : Publier des démonstrations exactes et sans inventaire local

**Résultat observable**

Les traces de `demos/` ne contiennent plus l'inventaire local des CLI ni de blocs de raisonnement chiffrés, et `scripts/demo-agent-fix.sh verify-reference` et `scripts/demo-add-feature.sh verify-recorded` passent sur les traces filtrées. Les README des démonstrations décrivent exactement leurs conditions.

**Constat**

- `demos/add-feature/README.md` affirme « project settings only », mais le run Codex a chargé une skill personnelle de `~/.agents/skills`, dont le texte est dans la trace.
- Les `trace.jsonl` de Claude Code publient l'inventaire du CLI (outils, plugins, chemins locaux) et des blocs de raisonnement chiffrés.
- `scripts/agent-trace.py` découpe les commandes sur `;`, `|` et les retours à la ligne avant `shlex`, compte `true || dotnet new ...` comme exécuté et une commande Codex sans `exit_code` comme réussie.

**Périmètre**

- `scripts/agent-trace.py` : filtre à l'enregistrement (événements d'initialisation, blocs chiffrés) et découpage des commandes par `shlex` avec ponctuation. Une commande sans code de sortie n'est pas réussie.
- Traces existantes filtrées par le même code, sans relancer les agents.
- `demos/add-feature/README.md` : ce que le run Codex a chargé, et l'isolation complète renvoyée au runner du benchmark (v0.4).
- `demos/README.md` : index des deux démonstrations et de ce qu'elles prouvent.

**Acceptation**

```text
scripts/demo-agent-fix.sh verify-reference "$(mktemp -d)"
scripts/demo-add-feature.sh verify-recorded "$(mktemp -d)"
```

### PB-058 : Réorganiser la documentation publique

**Résultat observable**

Le README racine se lit en une page par un nouveau venu, en anglais. Le détail est dans des pages anglaises de `docs/`. Les documents de conception sont dans `docs/design/`, exacts, sans information personnelle. Le dépôt a ses fichiers de contribution, de sécurité et de notes de version.

**Périmètre**

- `README.md` racine, environ 130 lignes : accroche, diagnostic HS016 montré d'abord, statut, « Getting started » (ancre conservée : les README de paquets y pointent), ce qu'on obtient, agents pris en charge, « Rules » (ancre et tableau conservés, exigés par `ReadmeTests`), preuves (démonstrations, coût mesuré), cinq limites principales, feuille de route, liens.
- Nouvelles pages anglaises : `docs/getting-started.md` (prérequis, étapes 1 à 5, PostgreSQL, migration), `docs/item-templates.md`, `docs/agent-loop.md` (hooks, fichiers protégés, skills, pre-commit, CI générée, approbation Codex), `docs/rules.md` (niveaux d'analyse, limites règle par règle), `docs/README.md` (index).
- `docs/design/` : `specifications.md`, `plan.md` et `product-backlog.md` déplacés, liens relatifs corrigés, bannière. La spécification perd « Pour Vincent », « Monétisation », les indicateurs personnels de la section 14 et « Projet lié ». Spécification, plan et backlog à jour (incréments terminés, prochaine action, « 7 règles d'or » devenues 11, `--result many`). Aucun tiret cadratin.
- `docs/plans/` supprimé.
- `docs/agents/support.md` et `docs/performance/analyzers.md` gardent leur chemin (tests et scripts en dépendent), avec un résumé anglais en tête. `docs/releasing.md` traduit en anglais.
- `CONTRIBUTING.md` (construire, tester, conventions de commit et de ticket, contenu de « Working on HardSlice »), `AGENTS.md` racine suivi qui y renvoie, `SECURITY.md`, `CHANGELOG.md` avec l'entrée `0.3.0-preview.1`.
- Commentaires des scripts et de `release.yml` qui citent des sections du README : pointés vers les nouvelles pages.
- `ReadmeTests` : les liens relatifs de `docs/*.md` sont vérifiés aussi.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
git grep -nP '\x{2014}' -- . ':!demos'   # aucune ligne (tiret cadratin)
```

### PB-059 : Préparer les paquets 0.3.0-preview.1

Statut : terminé le 03/11/2026. Écart : l'en-tête de `AnalyzerReleases.Shipped.md` est `## Release 0.3.0`, car le suivi des versions de Roslyn n'accepte qu'une `System.Version` (RS2007 sur `0.3.0-preview.1`). Les règles de toutes les préversions de 0.3.0 vont sous cet en-tête. NuGet.org ajoute sa signature de dépôt à chaque paquet : la publication et `verify` comparent donc le contenu des paquets, signature exclue (`scripts/nupkg.py digest`), et non les octets.

**Résultat observable**

`Directory.Build.props` porte `0.3.0-preview.1`, les trois paquets ont un README exact, une icône et des liens qui ne dérivent pas, la publication refuse de mélanger deux commits, et le parcours complet de `scripts/test-template.sh` et de `scripts/verify-published.sh` passe sur les paquets locaux. Il ne reste qu'à poser l'étiquette (PB-051).

**Périmètre**

- Version `0.3.0-preview.1` dans `Directory.Build.props`, le README, `docs/releasing.md` et partout où `0.2.0-preview.1` apparaît encore.
- README des trois paquets : HS000 listée, et la nuance « `.editorconfig` l'emporte sur le niveau, sauf HS000 ». Ligne d'installation. Hooks des trois CLI et approbation de Codex dans `/hooks`. Exemple de réaction sans effet externe (`InvoiceOnBookingExtended` au lieu de `ChargeOnBookingExtended`). Liens vers l'étiquette de la version plutôt que `main`, sauf la licence.
- Icône de paquet (`PackageIcon`).
- `AnalyzerReleases.Shipped.md` : les règles sous `## Release 0.3.0-preview.1`, `Unshipped.md` vidé et l'étape ajoutée à `docs/releasing.md`.
- `release.yml` : avant chaque push, une version déjà présente sur NuGet.org doit avoir le SHA-512 de l'artefact, sinon échec. L'étiquette doit toujours viser le commit du run. `verify` compare les paquets servis à l'artefact `packages`. `docs/releasing.md` : rejeter le déploiement en attente avant de reposer une étiquette, et passer à la préversion suivante après un rejet non transitoire.
- `scripts/verify-published.sh` étendu à `hardslice-module` et `hardslice-command` sur la solution générée.
- `ContinuousIntegrationBuild` sur GitHub Actions.
- Passage complet de `scripts/test-template.sh` et de `scripts/verify-published.sh --source artifacts/packages`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
for p in Analyzers Tool Templates; do dotnet pack src/HardSlice.$p/HardSlice.$p.csproj -c Release -o artifacts/packages; done
scripts/verify-published.sh 0.3.0-preview.1 "$(mktemp -d)" --source artifacts/packages
```

### PB-060 : Laisser l'application gérer ses propres paquets

Statut : terminé le 04/11/2026. `Directory.HardSlice.props`, protégé à la racine, porte la `GlobalPackageReference` de `HardSlice.Analyzers` et `Directory.Packages.props` l'importe sans condition. En plus de l'import, `check` lit après le build le `obj/project.assets.json` de chaque projet du `.slnx` : le paquet à la version de l'outil, avec ses analyseurs et ses fichiers de build (un `Remove`, un `Update` de version, un `ExcludeAssets` ou un autre `Directory.Packages.props` dans un dossier de projet le font échouer en nommant le projet). `README.md` ne porte pas la liste des fichiers protégés : il n'a pas changé.

**Résultat observable**

Un agent ajoute `CsvHelper` ou `Google.Protobuf` à une solution générée sans toucher un fichier protégé, et la vérification reste verte. Retirer ou modifier la référence à `HardSlice.Analyzers` reste refusé par les hooks et fait échouer `check` et la CI. Les tests d'une solution générée peuvent utiliser `FakeTimeProvider`.

**Constat**

Ghostline, 03/11/2026 (entrées « adding a package needs the protected Directory.Packages.props », « HS010 recommends FakeTimeProvider, which no project can add » et « the frictions of roadmap 1.1 came back ») :

- `Directory.Packages.props` est protégé en entier (`ProtectedFiles.cs`), alors qu'`AGENTS.md` n'interdit que de retirer, modifier ou rétrograder `HardSlice.Analyzers` et sa référence. Toute dépendance de l'application oblige à arrêter la tâche et à expliquer le conflit.
- L'agent a donc écrit à la main un lecteur CSV (RFC 4180) et un lecteur du format binaire de protobuf (environ 200 lignes), avec leurs tests : du code moins sûr que les paquets qu'il remplace.
- `HS010.md` recommande `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`), absent des paquets de la solution et impossible à ajouter. Les tests du collecteur de Ghostline attendent un vrai intervalle de 100 ms, avec une boucle d'attente bornée à 15 secondes.

**Périmètre**

- La `GlobalPackageReference` de `HardSlice.Analyzers` quitte `Directory.Packages.props` pour un fichier protégé (par exemple `Directory.HardSlice.props`) que `Directory.Packages.props` importe. Le mécanisme exact est libre s'il garde la gestion centrale des versions et `CentralPackageTransitivePinningEnabled`.
- `Directory.Packages.props` sort de la liste protégée : `ProtectedFiles`, `AGENTS.md`, spécification, `docs/agent-loop.md`, `README.md`. Le nouveau fichier y entre.
- `check` échoue (code `1`, message qui nomme le fichier) quand l'import a disparu ou qu'un projet de la solution ne reçoit plus `HardSlice.Analyzers` : sans analyseur, aucun HS900 ne peut le dire.
- Le job `protected-files` de la CI générée suit la nouvelle liste.
- `Microsoft.Extensions.TimeProvider.Testing` dans les paquets de la solution, référencé par `<App>.Tests` et `<App>.IntegrationTests`.
- `AGENTS.md` dit en une ligne qu'une dépendance de l'application s'ajoute dans `Directory.Packages.props`, et reste sous 150 lignes en `--no-sample`.

**Cas vérifiés**

- `CsvHelper` ajouté à `Directory.Packages.props` et à `<App>.csproj` : hook accepté, vérification verte.
- Édition du fichier qui porte `HardSlice.Analyzers` : refusée par le hook de chaque CLI, job `protected-files` en échec.
- Import retiré de `Directory.Packages.props` : `check` en échec avec le nom du fichier.
- Un test qui avance un `FakeTimeProvider` compile et passe dans `<App>.Tests`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « fichiers protégés », « hooks » et « workflow généré » de scripts/test-template.sh
```

### PB-061 : Ne restaurer avant le build que lorsqu'un fichier lu par la restauration a changé

Statut : terminé le 04/11/2026. La trace `obj/hardslice.restore` porte l'empreinte SHA-256 du contenu de chaque fichier lu (fichiers de la racine présents et projet), relevée avant la restauration et écrite seulement si elle réussit : un fichier modifié pendant la restauration la relance au build suivant, et un fichier de la racine supprimé aussi (« was removed »). Un fichier est à jour si son contenu est celui de la trace, ou s'il est plus ancien que `project.assets.json`. Le build du check complet, qui restaure, écrit aussi la trace.

**Résultat observable**

Après une modification d'un `.csproj` qui ne change aucun paquet, le hook après édition restaure une fois, puis plus du tout tant qu'aucun fichier lu par la restauration ne change.

**Constat**

Ghostline, 03/11/2026 (entrée « the build hook restores after every edit ») : le hook affiche `Restoring Ghostline.slnx: src/Ghostline/Ghostline.csproj changed since the last restore` après chaque édition d'un `.cs`. `RestoreState.Outdated` compare la date du projet à celle de `obj/project.assets.json`. `dotnet user-secrets init` a modifié le `.csproj` à 18:22, `project.assets.json` date de 17:51, et une restauration qui ne change aucun paquet ne réécrit pas ce fichier : chaque build restaure, sur le budget de 10 secondes du hook. Le commentaire de `RestoreState.cs` présente la limite comme un coût passager, mais elle ne cesse jamais d'elle-même. L'hypothèse de l'entrée (une restauration lancée à la main) n'est pas la cause.

**Périmètre**

- Après une restauration réussie lancée par `check`, une trace propre à HardSlice est écrite pour chaque projet (par exemple `obj/hardslice.restore`), et `Outdated` compare les fichiers lus par la restauration à la plus récente de cette trace et de `project.assets.json`. Le mécanisme est libre, à condition de ne jamais conclure « à jour » quand un fichier lu a changé après la dernière restauration.
- Fichiers lus : ceux de la racine déjà listés, le fichier qui porte `HardSlice.Analyzers` depuis PB-060, et le projet.
- Commentaire de `RestoreState.cs` à jour.

**Cas vérifiés**

- `.csproj` modifié sans changement de paquet : une restauration au premier build après édition, aucune au second.
- Paquet ajouté au `.csproj` : restauration, puis build qui voit le paquet.
- Dossier `obj` supprimé : « has never been restored ».

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « modes de check » et « hooks » de scripts/test-template.sh
```

### PB-062 : Isoler les tests d'intégration des secrets et des services du développeur

Statut : terminé le 04/11/2026. `AppFactory` lance l'application dans l'environnement `IntegrationTests` : les secrets utilisateur, que seul Development charge, ne sont jamais lus, et la chaîne de connexion passe toujours par `UseSetting`. Elle garde ce que Development change pour les tests : validation des enregistrements au démarrage (`ValidateOnBuild`, `ValidateScopes`) et `ThrowOnBadRequest`, dont dépendent les réponses de `BadRequestExceptionHandler`. Elle retire tous les `IHostedService` présents quand `ConfigureTestServices` s'exécute : ce sont ceux de l'application et de ses paquets, ASP.NET Core n'enregistrant les siens qu'après. `KeepHostedService<T>()` en garde un, et refuse un type que l'application n'enregistre pas. Le `UserSecretsId` vient de la liste `guids` de `template.json`.

**Résultat observable**

Une solution générée accepte `dotnet user-secrets set` sans préparation. Ses tests d'intégration ne démarrent aucun service hébergé de l'application et ne lisent aucun secret du développeur, sauf un test qui garde explicitement un service.

**Constat**

Ghostline, 03/11/2026 (entrées « hardslice-api template, no UserSecretsId » et « integration tests run every hosted service of the application ») :

- `hardslice-api` ne génère pas de `UserSecretsId` : `dotnet user-secrets set` échoue avec « Could not find the global property 'UserSecretsId' ». `dotnet user-secrets init` écrit la propriété en première ligne du `.csproj`, avec un BOM, et déclenche le défaut de PB-061.
- `AppFactory` démarre l'hôte complet en environnement Development, où les secrets utilisateur sont chargés, services hébergés compris. Dès l'enregistrement du collecteur de Ghostline, chaque test d'intégration aurait lu les vrais flux NextRip avec la clé du développeur et écrit leurs courses dans la base de test, sans rien signaler. Contournement : un réglage `Realtime:CollectorEnabled`, faux dans `AppFactory`.

**Périmètre**

- `UserSecretsId` dans `<App>.csproj`, un GUID neuf par solution générée.
- `AppFactory` : aucun `IHostedService` enregistré par l'application ne démarre par défaut, et un moyen documenté d'en garder un pour son propre test (méthode ou paramètre de la fabrique, forme libre). Les services d'hébergement qu'ASP.NET Core exige restent.
- Les secrets utilisateur ne sont pas chargés dans les tests d'intégration (environnement dédié ou source de configuration retirée, mécanisme libre), sans perdre la chaîne de connexion de la base de test.
- `docs/getting-started.md` : les secrets locaux en une ligne.
- `AGENTS.md` ou `add-slice` : un service hébergé ne tourne dans les tests d'intégration que si le test le garde.

**Cas vérifiés**

- Solution générée : `dotnet user-secrets set Key value` réussit sans `init`, deux solutions générées ont deux identifiants différents.
- Un `BackgroundService` semé dans la solution : il ne démarre pas dans les tests d'intégration existants, et démarre dans un test qui le garde.
- Un secret utilisateur défini : absent de la configuration vue par un test d'intégration.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application de scripts/test-template.sh, dans les deux variantes
```

### PB-063 : Dire dans le kit agents ce que fait une commande sans paramètre et ce qu'un command handler peut faire au dehors

Statut : terminé le 04/11/2026. `AGENTS.md` le dit dans des paragraphes existants (149 lignes sans l'exemple, comme avant) : une commande sans paramètre est un record vide, sans validateur, et ses tests couvrent un échec du domaine, ou son succès, à la place de la requête invalide. Un command handler lit au dehors par des services enregistrés dans son module (`IHttpClientFactory`, les options du module). Un effet qu'il produit au dehors reste sans conséquence après un rollback, et un effet que le rollback doit annuler (un e-mail, un paiement) est signalé à l'utilisateur. `add-slice` détaille ce qu'il faut retirer de la slice générée en attendant PB-064, et où enregistrer ces services. Les fiches HS013, HS014 et HS018 et le message de HS014 ne demandent ni validateur ni requête invalide à une commande sans paramètre.

**Résultat observable**

Le kit agents ne demande plus ce qu'une règle interdit, et dit ce qu'un command handler peut faire hors de sa transaction.

**Constat**

Ghostline, 03/11/2026 (entrées « hardslice-command, no option for a command without parameters » et « external effects of a command handler are not documented ») :

- `AGENTS.md` demande pour chaque slice des tests « an invalid request included ». Une commande sans paramètre n'a pas de requête invalide, et HS013 interdit un validateur vide. L'agent a dû trancher seul entre deux consignes, deux fois (`ImportSchedule`, `CollectRealtimeFeeds`).
- `AGENTS.md` interdit les effets externes dans une réaction, parce qu'ils survivent à un rollback, mais ne dit rien d'un command handler. `ImportSchedule` télécharge une archive et l'écrit sur disque : l'agent n'a pas pu savoir si c'était permis, ni où placer le client HTTP et l'accès aux fichiers.

**Périmètre**

- `AGENTS.md` et `add-slice` : une commande sans paramètre n'a pas de validateur, et ses tests couvrent un échec du domaine (ou son succès) à la place de la requête invalide.
- `AGENTS.md` : un command handler peut lire au dehors (téléchargement, fichier) par des services injectés, comme `IHttpClientFactory` et les options de son module. Un effet qu'il produit au dehors doit rester sans conséquence si la transaction est annulée (idempotent, comme un fichier nommé par son empreinte). Un effet qui ne le peut pas (un e-mail, un paiement) n'a pas encore de mécanisme dans le template : l'agent le signale à l'utilisateur au lieu de l'écrire.
- `AGENTS.md` reste sous 150 lignes en `--no-sample`. Si la place manque, le détail va dans `add-slice` et `AGENTS.md` y renvoie.

**Cas vérifiés**

- `AGENTS.md` des deux variantes : les deux consignes présentes, sous la limite de lignes.
- Aucune consigne du kit agents (`AGENTS.md`, skills, fiches HS013 et HS014) n'exige de validateur ni de test de requête invalide pour une commande sans paramètre.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « instructions des agents » de scripts/test-template.sh
```

### Définition de fini

L'incrément est terminé lorsque PB-052 à PB-063 sont satisfaits et que les jobs CI build, template, démonstration et performance sont verts sur `main`. La publication attend la section 7 : PB-051 est lancé après PB-080, qui revalide les paquets après PB-075 à PB-079, sur le feu vert du mainteneur.

## 7. Incrément actif, suite : Retours de Ghostline avant la publication

Statut : découpé le 04/11/2026 à partir des frictions relevées en construisant Ghostline, la première application réelle sur la préversion (`ghostline/docs/hardslice-friction.md`, entrées du 03/11/2026), triées par pertinence et priorité. Décision du mainteneur du 04/11/2026 : ces tickets passent avant PB-051, pour que la première préversion publiée soit la plus stable possible (une version publiée sur NuGet.org ne se remplace jamais). Ils suivent PB-063, et PB-074 revalide les paquets après eux. PB-075, ajouté le même jour à partir d'une entrée du 04/11/2026, change le texte d'un diagnostic après PB-074. PB-076, ajouté le même jour à partir de l'entrée « no path to bring a generated solution to a newer template », change le texte des erreurs de l'outil sur les fichiers HardSlice. PB-077, ajouté le même jour à partir de l'entrée « the build hook reports the files not yet edited of a planned change », change la réponse du hook après une édition. PB-078, ajouté le même jour à partir de l'entrée « the Stop hook relaunches the agent on a failure only a protected file can fix », change la réponse du hook de fin de tour quand la vérification s'arrête sur un fichier HardSlice protégé. Un ticket de revalidation des paquets les suit.

Complété le 04/11/2026 par PB-079 à PB-086, tirés des six tâches encore ouvertes issues des entrées du 04/11/2026 (authentification dans `Shared` et réponses du middleware, endpoint protégé, service hébergé non périodique, condition de démarrage d'un job, migration qui convertit des lignes, mise à niveau d'une solution générée), et des entrées sans tâche qui leur sont liées. Leurs arbitrages sont validés par le mainteneur le 04/11/2026 (bloc suivant). PB-079 corrige avant PB-051 des textes que la préversion figerait sous une forme trompeuse. PB-085, une consigne de plus, est avancé avant PB-080 par décision du mainteneur : il rejoint la seule reconstruction des paquets sans purge de plus pour Ghostline. PB-080 revalide les paquets après PB-075 à PB-079 et PB-085, et PB-051 en dépend. PB-081 à PB-084 et PB-086 ajoutent sans rien corriger de figé : ils devaient passer après PB-051 et former l'incrément `0.3.0-preview.2`.

Décision du mainteneur du 04/11/2026, après PB-080 : aucune version n'est publiée sur NuGet.org pour l'instant, PB-051 compris. Le but est la version la plus stable possible, quel que soit son numéro, et Ghostline sert à itérer tout de suite. PB-081 à PB-084 et PB-086 ne dépendent donc plus de PB-051 et passent maintenant, avec PB-087, tiré de l'entrée « the 409 on a unique violation does not cover a command that merges into existing aggregates » (arbitrage 8, option B validée le même jour). PB-088 revalide ensuite les paquets, toujours sous `0.3.0-preview.1`, et Ghostline se met à niveau sur son commit avec `dotnet hardslice upgrade` (PB-086). Le critère de placement des arbitrages ci-dessous (avant ou après PB-051) ne décide plus que de l'ordre des tickets.

Complété le 05/11/2026 par PB-090 à PB-097, tirés des sept entrées du 04/11/2026 que `ghostline/docs/hardslice-friction.md` laisse ouvertes après la mise à niveau de Ghostline sur les paquets de PB-088 (d78ba83) : la fusion à trois voies de `dotnet hardslice upgrade`, que la section 9 attendait d'arbitrer sur une vraie mise à niveau, la sortie de `upgrade`, la condition d'une commande planifiée, le test du jeton de concurrence, la constante d'une politique, `--help` sur chaque commande et le texte de HS006 sur une lecture sans entité. Leurs arbitrages (9 à 13) sont validés par le mainteneur le 05/11/2026. PB-098, ajouté le même jour à partir de l'entrée du 05/11/2026 « nothing says whether a slice may query the aggregates of another module » (arbitrage 14), passe entre PB-094 et PB-095. PB-097 revalide les paquets après eux, toujours sous `0.3.0-preview.1`.

Complété le 06/11/2026 par PB-099 à PB-110, tirés des entrées du 05/11/2026 et du 06/11/2026 que `ghostline/docs/hardslice-friction.md` laisse ouvertes après la mise à niveau de Ghostline sur les paquets de PB-097 (619b84e), roadmaps 2.4 à 2.8 : l'article devant un nom généré, la réinstallation du template sous la même version, trois formes d'agrégat sans consigne, une base de données à part pour un test, cinq consignes de `add-slice` et de la carte du projet, le filtre lié à la route, des paramètres nommés et multiples, un DTO ou 404, l'objet valeur du domaine, le 409 d'une commande et l'instant du cycle d'une commande planifiée. Leurs arbitrages (15 à 26) sont validés par le mainteneur le 06/11/2026. PB-110 revalide les paquets après eux, toujours sous `0.3.0-preview.1`.

Complété le 06/11/2026 par PB-112, tiré de l'entrée « third run of dotnet hardslice upgrade, the first three-way merge in Ghostline », que `ghostline/docs/hardslice-friction.md` laisse ouverte après la mise à niveau de Ghostline sur les paquets de PB-110 (068cce8). Son arbitrage (27) est validé par le mainteneur le même jour. Texte seul : les paquets ne sont pas reconstruits.

### Résultat attendu

> Les deux modules de Ghostline se construisent avec les templates et les skills, sans réécrire de code généré ni écrire à la main ce qu'un template devrait produire : commande sans paramètre, route choisie, entité enfant, commande lancée par une tâche de fond, requête filtrée. Les cas avancés rencontrés (unicité sous concurrence, règle du domaine dans une requête, grandes collections, écritures en masse) ont une consigne écrite.

### Arbitrages de l'incrément

Validés par le mainteneur le 04/11/2026 :

- **Une commande système n'a pas d'endpoint HTTP.** Un contrat de messagerie dédié, `ISystemCommand<TResponse>`, qui dérive de `ICommand<TResponse>`, marque une commande envoyée seulement par l'application (commande récurrente, service hébergé). Elle traverse le même pipeline qu'une commande. Sa clé `systemCommand` dans `hardslice.json` est facultative : une application sans travail en arrière-plan n'a rien à déclarer. HS004 n'exige pas d'endpoint pour elle, signale un endpoint qui la mappe, et signale une commande système qu'aucun type de son module ne référence hors de son handler et de son validateur (construction ou argument générique). Une commande ordinaire garde l'endpoint obligatoire. Le nom évite `Internal`, que les messages confondraient avec le mot-clé `internal` des handlers. La reconnaissance reste par symbole, jamais par attribut ni par forme.
- **Le travail périodique passe par un seul service générique de `Shared/Messaging`,** enregistré par le module avec `services.AddRecurringCommand<TCommand>(interval)` (forme exacte libre), pour une commande système sans paramètre (`TCommand : ISystemCommand<TResponse>, new()`). Il porte une seule fois le comportement délicat : un scope et un envoi par `IMediator` par cycle, une exception d'un cycle journalisée sans arrêter l'hôte, un `PeriodicTimer` construit avec `TimeProvider`. `hardslice-command --every <interval>` génère la commande et son enregistrement. Pas de template `hardslice-job` : un service hébergé non périodique (consommer une file, par exemple) est seulement documenté, et son template est différé.
- **Aucune aide d'écriture en masse ni de verrou consultatif n'entre dans `Shared/Persistence`.** L'écriture en masse devrait suivre les convertisseurs, les types Npgsql et les propriétés cachées du mapping, pour un cas rare. Le verrou tient en une ligne de SQL, et le 409 de PB-069 couvre le cas courant. Ces besoins sont documentés, pas générés.
- **La route par défaut reste tirée du nom de la slice.** Elle ne peut pas entrer en collision avec celle d'une autre slice du module, alors qu'un défaut à la REST donnerait le même `GET /{id:guid}` à deux requêtes par identifiant, une ambiguïté visible seulement à l'exécution. La skill `add-slice` demande de toujours passer `--route`, choisie d'après la ressource.
- **Aucune compatibilité à garder.** Rien n'est publié avant ces tickets : un nom ou une forme générée peut changer sans précaution pour des solutions existantes (noms des DTO de PB-070 compris).

### Arbitrages validés le 04/11/2026

Pour PB-079 à PB-086. Validés par le mainteneur le 04/11/2026 : les recommandations ci-dessous, avec deux écarts. PB-085 passe avant PB-080, donc avant PB-051 (point 6). PB-086 se limite à l'option B, la fusion à trois voies de l'option C étant différée en section 9 (point 7). Critère de placement : un ticket passe avant PB-051 s'il corrige un texte, un format ou un contrat que la préversion figerait sous une forme fausse ou trompeuse. Un ajout (option, template, consigne, commande) passe après : il arrive dans `0.3.0-preview.2`, et une solution générée en `0.3.0-preview.1` le reçoit par la mise à niveau de PB-086. Une version publiée sur NuGet.org ne se remplace jamais, mais chaque reconstruction sous la même version oblige Ghostline à purger ses caches et à refaire sa migration : les tickets d'avant PB-051 passent tous avant la seule reconstruction, celle de PB-080, nécessaire de toute façon puisque PB-075 à PB-078 n'ont pas reconstruit les paquets.

1. **Dossier de `Shared` pour l'authentification (PB-079).** `hardslice.json` autorise `Messaging`, `Persistence` et `Behaviors`. Son format est figé par la publication, et sa valeur générée l'est en pratique : le fichier est protégé, et une solution générée en `0.3.0-preview.1` ne reçoit un dossier ajouté plus tard que par un mainteneur ou par la mise à niveau.
   - Option A : un quatrième dossier autorisé par défaut, `Http`, pour le pipeline HTTP. Il porte l'authentification, les politiques d'autorisation, la limitation de débit et CORS, et reçoit les réponses HTTP aux requêtes illisibles et aux erreurs, qui quittent `Behaviors` (`BadRequestExceptionHandler`, `ValidationExceptionHandler`, `DomainExceptionHandler`, `ExplicitOffsetJsonConverter`). `Behaviors` ne garde que le pipeline du médiateur. Le format de `hardslice.json` ne change pas, seule sa liste générée.
   - Option B : le même dossier `Http`, vide à la génération, les réponses HTTP restant dans `Behaviors`. Moins de fichiers déplacés, mais deux dossiers pour du code HTTP, sans règle pour choisir.
   - Option C : `hardslice.json` inchangé, et le rôle de `Behaviors` élargi à « the HTTP and mediator pipelines » dans `HS017.md`, `AGENTS.md` et la spécification, avec l'authentification en exemple. Aucun code déplacé, mais un nom que le lecteur prend pour `IPipelineBehavior<,>`, comme Ghostline l'a relevé.
   - Recommandation : A, sous le nom `Http` (`Security` ne couvrirait pas les réponses aux erreurs). Rien n'étant publié, aucune compatibilité n'est à garder, et c'est le seul moment où le déplacement ne coûte rien aux solutions existantes. Avant PB-051 : la liste générée, la disposition de `Shared`, `HS017.md` et `AGENTS.md` seraient figés sous la forme que Ghostline a trouvée trompeuse.
2. **Réponses du middleware et HS015 (PB-079).** `HS015.md` dit que `TypedResults` mettent toutes les réponses de l'endpoint dans sa signature, et que le module porte les politiques de ses endpoints par son groupe.
   - Option A : un paragraphe de `HS015.md` sur les réponses du middleware (401, 403, 429). La politique va sur le groupe quand elle couvre tout le module, sur l'endpoint dans sa slice sinon, et un test d'intégration du 401 tient lieu de la signature. La phrase sur la signature est restreinte aux réponses que renvoie le délégué. Aucun message de diagnostic ne change.
   - Option B : A, plus une règle qui exige `RequireAuthorization` ou `AllowAnonymous` sur un endpoint d'écriture dès qu'une politique existe.
   - Recommandation : A, avant PB-051, puisque la fiche figerait une affirmation fausse. La règle de B est différée (section 9) : l'existence d'une politique se lit à l'exécution (`AddAuthorization`, politique par défaut, `FallbackPolicy`), un seul cas réel la demande, et `FallbackPolicy`, que le paragraphe de A documente, protège déjà tout endpoint qui ne dit pas `AllowAnonymous`.
3. **Endpoint protégé généré (PB-081).**
   - Option : `--require <policy>` sur `hardslice-command` et `hardslice-query`, qui chaîne `.RequireAuthorization` à l'endpoint dans sa slice, génère le test du 401 à côté de celui du 400, et fait passer les autres tests générés par un client authentifié.
   - Client authentifié, option (a) : `AppFactory`, que l'application possède, rend le client d'une politique à partir d'une table qu'elle remplit une fois, et échoue avec un message qui dit où l'ajouter quand la politique n'y est pas.
   - Client authentifié, option (b) : `AppFactory` remplace les schémas de l'application par un schéma de test. Le vrai schéma n'est alors plus testé, alors que Ghostline teste le 401 d'une mauvaise clé.
   - Client authentifié, option (c) : rien de généré, un marqueur `TODO(hardslice):` à la place du client.
   - Consigne : une skill `add-authorization` (schéma, politique, client de test), ou une section « Protected endpoints » de `add-slice`.
   - Recommandation : `--require`, le client (a) et la section de `add-slice`. Pas de septième skill : le schéma s'écrit une fois par application, en ASP.NET Core standard, et PB-079 dit où il va. Après PB-051 : une option, un client de test et une consigne s'ajoutent sans rien corriger de figé. Dépend de PB-079.
4. **Service hébergé non périodique (PB-082).** Élément de la section 9, « à arbitrer après PB-068 ». Le cas de Ghostline, `ScheduleImporter`, est une heure quotidienne dans un fuseau, avec des reprises après un échec.
   - Option A : étendre `AddRecurringCommand` d'un horaire quotidien (heure locale et fuseau IANA, instant suivant calculé depuis `TimeProvider`) et de reprises après un cycle en échec (délai, nombre), avec des options de `hardslice-command` comme `--daily-at <hh:mm> --time-zone <id> --retry <délai>x<nombre>` (noms et forme libres). Le service générique de `Shared/Messaging` garde seul le comportement délicat, et `RecurringCommandCycles` avance l'horloge jusqu'à l'instant dû, quel que soit l'horaire.
   - Option B : un template `hardslice-worker` qui génère un `BackgroundService` dans la slice (garde de l'interrupteur, scope et `Send`, échec journalisé, annulation à l'arrêt, ligne d'`AppFactory`, test d'intégration). Il couvre tout déclencheur, mais recopie dans chaque application le comportement que PB-068 a mis une seule fois dans `Shared`, et ses tests demandent une horloge qui expose ses minuteries (la `WaitingClock` de Ghostline).
   - Option C : A et B.
   - Commande envoyée par l'horaire : une commande système seulement, comme `AddRecurringCommand` aujourd'hui, ou toute commande sans paramètre. `ImportSchedule` de Ghostline est envoyée par la nuit et par son endpoint d'administration.
   - Recommandation : A, pour toute commande sans paramètre, système ou non. Elle remplace `ScheduleImporter` et sa `WaitingClock` sans code délicat dans l'application. Le template d'un service qui consomme une file, ou de tout déclencheur autre qu'une horloge, reste différé (section 9) : aucun cas réel ne le demande encore. La puce « Background work » d'`AGENTS.md` suit dans tous les cas. Après PB-051 : une surcharge et des options s'ajoutent, et la puce actuelle n'est pas fausse.
5. **Condition de démarrage d'un job, et HS003 ou HS006 sur les services hébergés d'une slice (PB-083, PB-084).**
   - Condition, option A : documenter seulement la lecture de Ghostline (`AppDbContext` en `AsNoTracking()`, dans le scope du service, dans le dossier de la slice).
   - Condition, option B : une condition facultative du service générique de PB-082, évaluée dans un scope à elle avant un envoi, qui retient la commande et journalise une seule fois pourquoi. Elle couvre la clé manquante de `CollectRealtimeFeeds` (entrée « AddRecurringCommand has no start condition ») et l'import au démarrage de `ScheduleImporter` quand aucune version ne couvre le jour.
   - Règle, option A : étendre HS003 aux services hébergés d'une slice, qui n'accèdent plus du tout à la base. La lecture de la condition devrait alors passer par une requête, qu'une slice ne peut ni ajouter (HS004) ni emprunter à une autre (HS016).
   - Règle, option B : étendre HS006 aux services hébergés d'une slice et aux conditions de PB-083 : ils lisent sans suivi et n'écrivent jamais. La lecture de Ghostline passe, une écriture hors de la commande est signalée.
   - Règle, option C : une nouvelle règle, avec sa fiche et son identifiant.
   - Recommandation : condition B, règle B. HS006 porte déjà la détection des écritures et du suivi, et ce qu'un job doit garantir est ce qu'elle garantit d'un handler de requête. Après PB-051 : la condition est un ajout, et l'extension de la règle ajoute des diagnostics sur du code accepté jusque-là, ce qu'une préversion suivante peut faire, sans qu'aucun texte figé soit faux. PB-083 dépend de PB-082, et PB-084 de PB-083, pour que la règle accepte la forme sanctionnée.
6. **Migration qui convertit des lignes, et mapping de champs privés (PB-085).**
   - Option A : un paragraphe « a migration that changes a table with rows » dans « Changing the database » d'`AGENTS.md`. Le fichier généré fait 149 lignes sans l'exemple, pour une limite de 150 : le paragraphe ne tient pas sans retirer autant ailleurs.
   - Option B : une skill `reshape-entity` (nouvelle forme du domaine, mapping, migration qui convertit dans les deux sens, délai de commande), ou une option `--reshape` de `hardslice-entity`.
   - Option C : deux sections de `add-aggregate`, qui porte déjà le mapping et la migration d'un agrégat : « Changing the shape of stored rows » et « Mapping private fields ». `AGENTS.md` y renvoie dans une phrase existante.
   - Recommandation : C. Après PB-051 : c'est une consigne de plus, et la skill actuelle n'est pas fausse. Comme PB-080 reconstruit les paquets de toute façon, le mainteneur peut l'avancer avant PB-051 sans purge de plus pour Ghostline, au prix d'un ticket de plus avant la publication.
   - Décision du mainteneur : C, avancé avant PB-080. Le piège qu'il documente fait perdre des données, et il ne coûte aucune reconstruction de plus.
7. **Périmètre de `dotnet hardslice upgrade` (PB-086).**
   - Option A : aucune commande. La consigne de PB-076 reste, et chaque changement de la disposition générée reçoit une nouvelle version, ce que la publication rend automatique.
   - Option B : `upgrade` réécrit les fichiers que le template possède (fichiers protégés, fiches des règles, skills, hooks, scripts, tests d'architecture) depuis une génération à la version de l'outil, sous le nom et la variante de la solution, et liste avec leur diff les fichiers que l'application possède et qui diffèrent, à fusionner à la main ou par l'agent.
   - Option C : B, plus une fusion à trois voies des fichiers que le template a générés et que l'application a changés (`AGENTS.md`, `Program.cs`, `AppFactory.cs`, projets, `Shared/`). La base est la génération du template à la version de la solution, restaurée depuis NuGet.org où elle ne change jamais, et un conflit reste marqué dans le fichier. Elle règle aussi l'entrée « AGENTS.md mixes the text of the template and the text of the application » sans marqueurs dans `AGENTS.md`.
   - Ce qui devrait passer avant PB-051 : rien, si `upgrade` lit la version de la solution dans `Directory.HardSlice.props`, protégé, et reçoit la variante (`--no-sample`) ou la déduit. Écrire la version et les options du template dans un fichier de la solution figerait un fichier de plus, et une entrée de plus de la liste protégée, pour une information que la commande peut lire ou demander.
   - Recommandation : C, après PB-051, dans `0.3.0-preview.2`. Le premier cas réel est le passage d'une solution `0.3.0-preview.1` à `0.3.0-preview.2`, et la base d'une fusion n'existe que pour une version publiée. Une solution générée par une construction locale non publiée, comme Ghostline aujourd'hui, se migre à la main.
   - Décision du mainteneur : B d'abord, après PB-051. La réécriture des fichiers que le template possède et la liste avec diff des autres règlent l'essentiel d'une migration, sans restaurer de génération d'origine. La fusion à trois voies de C est différée (section 9), à arbitrer une fois B utilisé sur une vraie mise à niveau.
8. **Le 409 d'un index unique et une modification concurrente (PB-087).** Entrée « the 409 on a unique violation does not cover a command that merges into existing aggregates » (04/11/2026). Le 409 de PB-069 couvre deux créations concurrentes du même agrégat. Deux commandes qui modifient un agrégat déjà stocké s'écrasent l'une l'autre sans erreur : seul l'exemple `Booking` a un jeton de concurrence, et `add-slice` dit que « the index and the 409 cover the others ».
   - Option A : une consigne seule, dans `AGENTS.md`, `add-slice` et `add-aggregate`. Le 409 d'un index unique ne couvre que les créations, une modification concurrente demande un jeton de concurrence (`xmin`), et une fusion qui ne doit jamais échouer garde le verrou de transaction.
   - Option B : A, plus un jeton `xmin` généré par défaut par `hardslice-aggregate`, comme celui de `Booking`. Une modification concurrente d'un agrégat généré répond 409 au lieu de perdre une écriture.
   - Option C : A, plus une règle qui signale une entité mappée sans jeton. Bruyante, car beaucoup d'agrégats ne sont jamais modifiés en concurrence.
   - Décision du mainteneur du 04/11/2026 : B. La perte silencieuse est le pire cas, `TransactionBehavior` traduit déjà le conflit en 409, et `xmin` ne coûte rien en PostgreSQL.

Entrées sans tâche reprises : « RecurringCommandCycles takes a bare AppFactory, with no way to configure the instance it builds » par PB-082, « FakeTimeProvider does not say which timers wait on it » par PB-082 pour une commande planifiée (l'horloge générique reste différée avec le template d'un service non périodique), « AddRecurringCommand has no start condition, so a missing key fails every cycle » et « AppFactory also removes the hosted services that only check the configuration at start » par PB-083, « AGENTS.md mixes the text of the template and the text of the application » par PB-086 en partie (le diff d'`AGENTS.md` est listé), et par la fusion différée en section 9 pour le reste.

| Point | Ticket | Placement | Raison |
|---|---|---|---|
| Dossier `Shared/Http` | PB-079 | avant PB-051 | liste générée de `hardslice.json`, disposition de `Shared`, `HS017.md` et `AGENTS.md` figés sous une forme trompeuse |
| Réponses du middleware | PB-079 | avant PB-051 | `HS015.md` figerait une affirmation fausse sur la signature |
| Règle d'autorisation déclarée | aucun | section 9 | un seul cas réel, existence d'une politique lue à l'exécution |
| Paquets revalidés | PB-080 | avant PB-051 | PB-075 à PB-079 non reconstruits, l'étiquette de PB-051 vise ce commit |
| `--require` et client authentifié | PB-081 | après PB-080 | ajout, dépend de PB-079 |
| Heure quotidienne et reprises | PB-082 | après PB-080 | ajout au service générique, la consigne actuelle n'est pas fausse |
| Condition de démarrage | PB-083 | après PB-080 | ajout, dépend de PB-082 |
| HS006 sur les services hébergés | PB-084 | après PB-080 | nouveaux diagnostics, dépend de PB-083 |
| Migrations et champs privés | PB-085 | avant PB-080, donc avant PB-051 | décision du mainteneur : consigne contre une perte de données, sans purge de plus puisqu'elle rejoint PB-080 |
| `dotnet hardslice upgrade` (option B) | PB-086 | après PB-080 | ajout d'une commande, la consigne de PB-076 suffit d'ici là |
| Jeton de concurrence des agrégats | PB-087 | après PB-080 | consigne fausse dans `add-slice`, écriture perdue sans erreur |
| Paquets revalidés | PB-088 | après PB-081 à PB-087 | Ghostline se met à niveau sur ce commit |
| Fusion à trois voies de `upgrade` | aucun | section 9 | la base de la fusion n'existe que pour une version publiée, à arbitrer après PB-086 |

### Critères communs à tous les tickets de l'incrément

- Les critères communs des sections 5 et 6 restent applicables.
- Chaque template ou option ajouté a sa sonde dans `scripts/test-template.sh` (génération, complétion de référence, vérification verte, refus des combinaisons invalides avec le code 105), son entrée dans `docs/item-templates.md` et sa consigne dans la skill qui le concerne.
- Chaque ticket cite l'entrée de `ghostline/docs/hardslice-friction.md` qu'il ferme, et dit dans son résumé le contournement que Ghostline peut retirer.
- Un ticket qui change ce qu'un template d'élément écrit (commentaire, test ou code) donne, dans son statut et dans sa ligne de `CHANGELOG.md`, le `git grep` qui retrouve les fichiers déjà générés dans une application, que `dotnet hardslice upgrade` ne reprend jamais. Le ticket qui revalide les paquets recopie ces commandes dans la procédure de mise à niveau de Ghostline, au lieu d'une liste de fichiers écrite à la main (PB-112, arbitrage 27).

### Graphe des dépendances

| Ticket | Dépend de | Peut avancer en parallèle de |
|---|---|---|
| PB-064 (commande sans paramètre) | PB-063 | PB-066, PB-069, PB-071 |
| PB-065 (route et verbe) | PB-064 | PB-066, PB-069, PB-071 |
| PB-066 (entités enfants) | PB-063 | PB-064, PB-065, PB-069 |
| PB-067 (commande système) | PB-064 | PB-066, PB-069 |
| PB-068 (commande récurrente) | PB-060, PB-062, PB-067 | PB-069 à PB-071 |
| PB-069 (unicité sous concurrence) | PB-063 | PB-064 à PB-068 |
| PB-070 (requête filtrée) | PB-065 | PB-068, PB-069 |
| PB-071 (HS006 et règles du domaine) | PB-063 | PB-064 à PB-070 |
| PB-072 (écritures en masse) | PB-066 | PB-071 |
| PB-073 (`.gitkeep` des modules) | PB-066 | PB-072 |
| PB-074 (paquets revalidés) | PB-060 à PB-073 | aucun |
| PB-075 (HS902 et objets valeur) | PB-074 | aucun |
| PB-076 (`Fix:` et `Doc:` des erreurs de l'outil) | PB-075 | aucun |
| PB-077 (erreurs des fichiers édités d'abord) | PB-076 | aucun |
| PB-078 (fin de tour sur un fichier HardSlice protégé) | PB-076, PB-077 | aucun |
| PB-079 (`Shared/Http` et réponses du middleware) | PB-078 | aucun |
| PB-080 (paquets revalidés) | PB-075 à PB-079, PB-085 | aucun |
| PB-081 (endpoint protégé, `--require`) | PB-079, PB-080 | PB-082, PB-086, PB-087 |
| PB-082 (heure quotidienne et reprises) | PB-080 | PB-081, PB-086, PB-087 |
| PB-083 (condition de démarrage) | PB-082 | PB-081, PB-086, PB-087 |
| PB-084 (HS006 sur les services hébergés d'une slice) | PB-083 | PB-081, PB-086, PB-087 |
| PB-085 (migrations qui convertissent des lignes) | PB-079 | aucun |
| PB-086 (`dotnet hardslice upgrade`) | PB-080 | PB-081 à PB-084, PB-087 |
| PB-087 (jeton de concurrence des agrégats) | PB-080 | PB-081 à PB-084, PB-086 |
| PB-088 (paquets revalidés) | PB-081 à PB-087 | aucun |
| PB-089 (groupes de `test-template.sh`) | PB-088 | aucun |
| PB-090 (HS006 et une lecture sans entité) | PB-089 | aucun |
| PB-091 (`--help` et `-h`) | PB-089 | aucun |
| PB-092 (constante d'une politique) | PB-089 | aucun |
| PB-093 (test du jeton de concurrence) | PB-089 | aucun |
| PB-094 (condition et cycle au démarrage) | PB-090 | aucun |
| PB-098 (lecture des agrégats d'un autre module) | PB-094 | aucun |
| PB-095 (fusion à trois voies de `upgrade`) | PB-090 à PB-094, PB-098 | aucun |
| PB-096 (sortie de `upgrade`) | PB-095 | aucun |
| PB-097 (paquets revalidés) | PB-090 à PB-096, PB-098 | aucun |
| PB-099 (article devant un nom généré) | PB-097 | aucun |
| PB-100 (réinstallation sous la même version) | PB-099 | aucun |
| PB-101 (trois formes d'agrégat) | PB-100 | aucun |
| PB-102 (base de données à part) | PB-101 | aucun |
| PB-103 (consignes de `add-slice` et carte du projet) | PB-102 | aucun |
| PB-104 (filtre lié à la route) | PB-103 | aucun |
| PB-105 (paramètres nommés et multiples) | PB-104 | aucun |
| PB-106 (un DTO, ou 404) | PB-105 | aucun |
| PB-107 (objet valeur du domaine) | PB-106 | aucun |
| PB-108 (409 d'une commande) | PB-107 | aucun |
| PB-109 (cycle connu du handler) | PB-108 | aucun |
| PB-110 (paquets revalidés) | PB-099 à PB-109 | aucun |
| PB-112 (fichiers des templates d'élément, contrôle de la réinstallation) | PB-110 | aucun |

Le dépôt n'a qu'un agent : les tickets passent l'un après l'autre, dans l'ordre PB-079, PB-085, PB-080, puis PB-081, PB-082, PB-083, PB-084, PB-087, PB-086 et PB-088. PB-086 passe après les autres pour que sa liste des fichiers du template et sa sonde voient tout ce qu'ils ajoutent. Puis PB-089, et PB-090 à PB-097 dans l'ordre de leur numéro, PB-098 passant entre PB-094 et PB-095 : PB-095 passe après les tickets qui changent le template, pour que la base qu'il enregistre et sa sonde les voient. Puis PB-099 à PB-110 dans l'ordre de leur numéro, et PB-112 après la mise à niveau de Ghostline sur PB-110. PB-051 est suspendu par décision du mainteneur du 04/11/2026.

### PB-064 : Générer une commande sans paramètre avec `hardslice-command --parameters none`

Statut : terminé le 04/11/2026. Ferme les entrées « hardslice-command, no option for a command without parameters » et « the frictions of roadmap 1.1 came back » (pour sa commande) de `ghostline/docs/hardslice-friction.md`. `--parameters` est un choix, `id` par défaut (fichiers et lignes imprimées identiques à ceux d'avant, vérifié contre le template de HEAD) ou `none` : record vide, endpoint sans corps, ni validateur ni tests de validation, enregistrement du handler seul, test d'intégration du succès qui poste sans corps. `--parameters none --response none` est refusé (code 105, rien de créé) : le 404 répond à un agrégat inconnu que la commande ne peut pas nommer. Une valeur inconnue est refusée par `dotnet new` (code 127), comme `--result` de `hardslice-query`. `add-slice` ne dit plus quoi supprimer de la slice générée : il renvoie vers l'option, comme `AGENTS.md` (142 et 149 lignes, inchangé). Contournement que Ghostline peut retirer : aucun code à changer dans `ImportSchedule` ni `CollectRealtimeFeeds`, déjà réécrits, mais ses prochaines commandes sans paramètre se génèrent avec `--parameters none` au lieu de supprimer le validateur, ses tests et le test du 400, puis de réécrire l'endpoint.

**Résultat observable**

`dotnet new hardslice-command --module Schedule --name ImportScheduleCommand --parameters none` génère une commande sans paramètre, sans validateur ni tests de validation, un endpoint qui ne lit pas de corps, et un test d'intégration qui ne vérifie pas de 400. La vérification est verte après complétion de référence.

**Constat**

Ghostline, entrées « hardslice-command, no option for a command without parameters » et « the frictions of roadmap 1.1 came back » : pour `ImportSchedule` puis `CollectRealtimeFeeds`, le template a généré un paramètre `Guid Id`, un validateur, ses tests unitaires, un endpoint qui lit la commande dans le corps et un test d'intégration du 400. Tout a été supprimé ou réécrit. Tant que ce n'était pas fait, chaque édition faisait échouer le build du hook sur les tests générés, qui ne compilaient plus.

**Périmètre**

- `hardslice-command` : option `--parameters` (`id` par défaut, comportement actuel, et `none`), combinable avec `--response`. Une combinaison sans sens est refusée avant de créer un fichier, comme les refus de PB-056 (par exemple `--response none`, qui répond 404 à un agrégat inconnu, sans identifiant pour le chercher), ou reçoit un sens documenté.
- Avec `none` : la commande est un record vide, l'endpoint n'a pas de corps, aucun validateur ni test de validation, et le test d'intégration généré couvre le succès ou un échec du domaine.
- `add-slice`, `docs/item-templates.md` et `AGENTS.md` (sous 150 lignes) : l'option, et la consigne de PB-063 qui renvoie vers elle.

**Cas vérifiés**

- `--parameters none` avec chaque valeur acceptée de `--response` : vérification verte après complétion de référence, aucun validateur généré.
- Combinaison refusée : code 105, rien de créé.
- Sans l'option : fichiers identiques à ceux d'aujourd'hui.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-065 : Choisir la route et le verbe d'une slice à la génération

Statut : terminé le 04/11/2026. Ferme les entrées « hardslice-command and hardslice-query, routes named after the slice » et « the frictions of roadmap 1.1 came back » (pour la route de `CollectRealtimeFeeds`) de `ghostline/docs/hardslice-friction.md`. `--route` est relatif au groupe du module : mots en minuscules séparés par des tirets et paramètres de route entre accolades (`{roomId:guid}`, contraintes et `?` compris), séparés par des barres obliques, `/` pour le groupe lui-même, une barre initiale retirée, une valeur vide revenant au défaut, le nom de la slice en kebab-case. `--method` est insensible à la casse : `POST` par défaut, `PUT`, `PATCH` ou `DELETE` pour une commande, `GET` seul pour une requête. Un `DELETE` n'a pas de corps (ASP.NET Core refuse d'y inférer la commande) : avec `--parameters id`, son endpoint lit l'`Id` de la route, suivie de `/{id:guid}` comme pour une requête `single`. Refus (code 105, rien de créé) : route invalide, route qui nomme déjà le paramètre `id` que le template ajoute, `GET` pour une commande avec un message qui renvoie vers `hardslice-query`, verbe inconnu, autre verbe que `GET` pour une requête. Le module ne pouvant être lu par `dotnet new` (une propriété MSBuild construite sur des items n'est pas développée à l'évaluation), le contrat d'un module porte sa route de groupe dans `public const string Route`, que `hardslice-module` et `BookingsModule` écrivent et que `MapGroup` utilise : les tests générés appellent `<Module>Module.Route + "/<route>"`, et un module créé avec son propre `--route` n'a plus de test à corriger. Un paramètre de route autre que l'`{id:guid}` du template reste entre accolades dans `Route`, avec un marqueur `TODO(hardslice):`. `add-slice` et `AGENTS.md` (141 et 149 lignes) demandent de toujours passer `--route`, choisie d'après la ressource, et ne disent plus de corriger `Route` des tests. Contournement que Ghostline peut retirer : aucune route réécrite à la main pour ses prochaines slices (`--route versions --method PUT`), mais ses modules `Schedule` et `Realtime`, écrits avant, doivent recevoir `public const string Route = "/schedule";` (et `"/realtime"`) avant de générer une slice, sans quoi les tests générés échouent sur CS0117.

**Résultat observable**

`hardslice-command` et `hardslice-query` acceptent `--route` et `--method`, et le test d'intégration généré appelle la route choisie.

**Constat**

Ghostline, entrées « hardslice-command and hardslice-query, routes named after the slice » et « the frictions of roadmap 1.1 came back » : les templates ont mappé `POST /import-schedule`, `GET /get-scheduled-trips/{id:guid}` et `POST /collect-realtime-feeds`. Le verbe du nom de la slice finit dans l'URL. Les trois routes ont été réécrites (`POST /schedule/versions`, `GET /schedule/trips?date=`, `POST /realtime/collections`), puis la constante `Route` de chaque test généré.

**Périmètre**

- `--route` : chemin relatif au groupe du module, validé comme le `--route` de `hardslice-module` (segments, paramètres de route acceptés par ASP.NET Core).
- `--method` : `POST`, `PUT`, `PATCH` ou `DELETE` pour une commande, `GET` seul pour une requête (refus explicite sinon).
- Valeurs par défaut inchangées : la route tirée du nom de la slice ne peut pas entrer en collision (arbitrage de l'incrément).
- Endpoint et constante de route du test suivent. `add-slice` demande de toujours passer `--route`, choisie d'après la ressource. `docs/item-templates.md` : les deux options et ce conseil.

**Cas vérifiés**

- Commande `--route versions --method PUT` et requête `--route trips` : vérification verte, tests générés verts sur la route choisie.
- Route invalide, verbe refusé : code 105, rien de créé.
- Module créé avec son propre `--route` : la route de la slice s'y ajoute.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-066 : Générer une entité enfant avec `dotnet new hardslice-entity`

Statut : terminé le 04/11/2026. Ferme les entrées « no template nor skill for the child entities of an aggregate », « HS008 and an aggregate with millions of child rows » et « the frictions of roadmap 1.1 came back » (pour `TripObservation`) de `ghostline/docs/hardslice-friction.md`. `hardslice-entity` prend `--module`, `--aggregate`, `--name`, `--table` (le nom suivi de `s` par défaut) et `--link` : `collection` par défaut, l'enfant tenu dans une collection de la racine nommée comme sa table, identifiant de la racine en propriété cachée du mapping, ou `id`, l'enfant qui porte `<Aggregate>Id` sans navigation. Le template ne modifie jamais la racine : il imprime la liste privée et sa vue en lecture seule à lui ajouter, et tant qu'elle manque, EF Core refuse de construire le modèle (message qui nomme la navigation, annoncé par les instructions). L'agrégat est reconnu par son mapping `Features/<Module>/<Aggregate>Configuration.cs`, lu par une nouvelle propriété évaluée `HardSliceMappingFiles` de `Directory.Build.targets` (mappings et convertisseurs d'identifiants du web), comme `HardSliceModuleFiles`. `<Aggregate>IdConverter`, un `ValueConverter` du module, est créé avec le premier enfant et exclu de la génération dès qu'il existe : `hardslice-aggregate` reste inchangé (conversion en ligne), et la racine peut adopter le convertisseur. Refus (code 105, rien de créé) : application illisible, nom, module ou agrégat absent ou hors PascalCase, module inconnu, agrégat sans mapping dans le module, table invalide, nom d'un module, d'un espace de noms, d'un type importé, ou déjà mappé dans le module (l'agrégat lui-même compris). `add-aggregate` a une section « Child entities » (choix de la forme, mapping à côté de celui de la racine, convertisseur partagé, méthodes de la racine), `HS008.md` un paragraphe « Large child collections » qui dit que l'enfant porteur de l'identifiant de sa racine est la forme voulue. `AGENTS.md` : 141 et 149 lignes, inchangé. Contournement que Ghostline peut retirer : aucun code à changer, ses enfants existants ont déjà la forme `--link id` et ses convertisseurs `ScheduleVersionIdConverter` et `ObservedTripIdConverter` le nom et la place que le template reconnaît, mais ses prochaines entités enfants se génèrent avec `hardslice-entity` au lieu d'être écrites à la main, une fois son `Directory.Build.targets`, protégé, repris du template pour `HardSliceMappingFiles`.

**Résultat observable**

`dotnet new hardslice-entity --module Schedule --aggregate ScheduleVersion --name StopTime` génère l'entité enfant, son identifiant, son mapping et ses tests unitaires. La skill `add-aggregate` dit où vit le mapping d'un enfant, et quand un enfant porte l'identifiant de sa racine au lieu d'être tenu par elle.

**Constat**

Ghostline, entrées « no template nor skill for the child entities of an aggregate », « HS008 and an aggregate with millions of child rows » et « the frictions of roadmap 1.1 came back » :

- `hardslice-aggregate` crée une racine, son identifiant et son mapping, rien ne crée d'entité enfant. Sept entités (`Route`, `Trip`, `Stop`, `StopTime`, `Calendar`, `CalendarDate`, `TripObservation`), leurs `IEntityTypeConfiguration` et leurs tests ont été écrits à la main, contre la consigne « never by hand » faute de template.
- Rien ne dit où va le mapping d'un enfant (un fichier par entité à côté de `<Aggregate>Configuration.cs` a été choisi), ni comment partager la conversion de l'identifiant de la racine (un `ValueConverter` dans l'espace de noms du module, `ObservedTripIdConverter`).
- Une racine ne peut pas tenir 3,8 millions d'horaires. Les enfants portent alors le `ScheduleVersionId`, sans navigation, et HS008 ne connaît pas de propriétaire (comportement prévu par sa fiche). Rien ne dit que c'est la forme voulue.

**Périmètre**

- Template `hardslice-entity` : `--module`, `--aggregate`, `--name`, et une option qui choisit entre l'enfant tenu par sa racine (collection de la racine, forme par défaut) et l'enfant qui porte l'identifiant de sa racine, sans navigation, pour les grandes collections. Noms d'option libres.
- Fichiers : l'entité (`IEntity`) dans `<App>.Domain/<Module>/`, son identifiant, `<Entity>Configuration.cs` à côté du mapping de la racine, ses tests unitaires.
- Conversion de l'identifiant de la racine partagée par un `ValueConverter` du module, créé au premier enfant et réutilisé ensuite. Si `hardslice-aggregate` doit le générer d'emblée, le changement est fait ici.
- Refus comme `hardslice-aggregate` : module ou agrégat inconnu, nom réservé ou déjà pris, nom du module.
- `add-aggregate` : où vit le mapping d'un enfant, le choix entre les deux formes. `HS008.md` : un paragraphe « large child collections ».

**Limites**

Un contrat de données de référence immuables hors `IEntity` (HS902 l'exige aujourd'hui de tout type du domaine mappé) reste différé : voir la section 9.

**Cas vérifiés**

- Les deux formes : vérification verte, migration générée, tests unitaires verts.
- Deux enfants du même agrégat : un seul `ValueConverter`.
- Refus : code 105, rien de créé.
- HS008 : l'enfant qui porte l'identifiant de sa racine ne produit pas de diagnostic.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-067 : Accepter une commande système sans endpoint HTTP

Statut : terminé le 04/11/2026. Ferme l'entrée « HS004 requires an HTTP endpoint for a command only a timer sends » de `ghostline/docs/hardslice-friction.md`. `ISystemCommand<TResponse> : ICommand<TResponse>` est dans `Shared/Messaging/Requests.cs` des deux variantes, et la clé `systemCommand`, écrite par le template, est la seule clé facultative de `contracts` : sans elle, HS900 ne dit rien et une commande garde l'endpoint obligatoire. HS900 signale une clé `systemCommand` qui ne dérive pas du contrat `command`, côté analyseur comme côté tests d'architecture. HS004 n'exige pas d'endpoint d'une commande système et signale trois cas : une classe `<Slice>Endpoint` dans sa slice, un `Map*` dont le délégué la reçoit ou la crée (dans un module ou dans `Program.cs`), et, en fin de compilation, une commande qu'aucun type de son module n'envoie. Un type l'envoie s'il la crée, la passe en argument de type d'une méthode ou d'un type de base (`AddRecurringCommand<T>`, un service générique), hors de la commande, de son handler, de son validateur et de leurs enregistrements. `hardslice-command --endpoint none` génère la commande système sans endpoint ni test HTTP, avec un test d'intégration qui l'envoie par `IMediator` (et vérifie le rejet par `ValidationBehavior` avec `--parameters id`), et imprime ses enregistrements sans appel de `Map`. `--route` et `--method` sont refusés avec elle (code 105, rien de créé), une valeur inconnue par `dotnet new` (code 127). La sortie par défaut est inchangée. Le message de HS004 sur un endpoint manquant renvoie vers `ISystemCommand`, et `add-slice` dit comment l'envoyer d'un service hébergé de la slice. `AGENTS.md` : 141 et 149 lignes, inchangé. Contournement que Ghostline peut retirer : l'endpoint public `POST /realtime/collections` de `CollectRealtimeFeeds`, `CollectRealtimeFeedsCommand` pouvant implémenter `ISystemCommand`, envoyée par `RealtimeCollector`, une fois `Requests.cs` et `hardslice.json` repris du template (son test HTTP devient un envoi par `IMediator`).

**Résultat observable**

Une commande envoyée seulement par l'application implémente `ISystemCommand<TResponse>`, n'a pas d'endpoint, et HS004 l'accepte. Une commande système mappée en HTTP, ou que rien ne référence dans son module, produit un diagnostic.

**Constat**

Ghostline, entrée « HS004 requires an HTTP endpoint for a command only a timer sends » : HS004 exige `<Slice>Endpoint` dans chaque slice de requête et interdit un endpoint vide ou jamais mappé. `CollectRealtimeFeeds`, envoyée toutes les 30 secondes par le collecteur, a donc reçu `POST /realtime/collections`, public et sans authentification : n'importe qui peut consommer le quota de la clé NextRip.

**Périmètre**

- `ISystemCommand<TResponse> : ICommand<TResponse>` dans `Shared/Messaging/Requests.cs`, dans les deux variantes. Clé facultative `systemCommand` dans `hardslice.json`, écrite par le template. Un fichier `"version": 1` sans elle reste valide (PB-055). HS900 signale une clé `systemCommand` dont le type ne dérive pas du contrat `command`.
- HS004 : pas d'endpoint exigé pour une commande système. Un endpoint qui la mappe produit un diagnostic. Une commande système qu'aucun type de son module ne référence, hors de son handler et de son validateur, produit un diagnostic (analyse de fin de compilation, comme les appels de module de HS015).
- Pipeline : `LoggingBehavior`, `ValidationBehavior` et `TransactionBehavior` s'appliquent sans changement. Les tests d'architecture (`CommandTests`, `RequestTypes`) reconnaissent la commande système comme une commande.
- `hardslice-command --endpoint none` génère une commande système, sans endpoint ni test HTTP, avec un test d'intégration qui l'envoie par `IMediator`.
- Fiches HS004 et HS900, `AGENTS.md`, `add-slice`, `fix-architecture-violation`, `docs/rules.md`, `docs/item-templates.md` et spécification (contrats de `hardslice.json`) alignés.

**Cas vérifiés**

- Commande système référencée par un type de son module : aucun diagnostic.
- Commande système mappée par un endpoint : diagnostic.
- Commande système jamais référencée : diagnostic.
- `hardslice.json` sans `systemCommand` : aucun HS900, et une commande qui n'implémente que `ICommand` garde l'endpoint obligatoire.
- Clé `systemCommand` vers un type qui ne dérive pas de `ICommand` : HS900.
- Référence Bookings : diagnostics inchangés. Seuils de `scripts/measure-analyzers.sh` tenus.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/measure-analyzers.sh
sondes des templates d'éléments et des règles de scripts/test-template.sh
```

### PB-068 : Envoyer une commande système à intervalle régulier avec `AddRecurringCommand`

Statut : terminé le 04/11/2026. Ferme l'entrée « no template nor documentation for a background service » de `ghostline/docs/hardslice-friction.md`. `Shared/Messaging/RecurringCommand.cs`, dans les deux variantes : `services.AddRecurringCommand<TCommand, TResponse>(section, interval)` pour `TCommand : ISystemCommand<TResponse>, new()` (deux arguments de type, C# ne déduit pas `TResponse`). `RecurringCommandService` est un `BackgroundService` qui crée son `PeriodicTimer` sur le `TimeProvider` du conteneur dans `StartAsync`, pour qu'une horloge avancée juste après le démarrage ne perde pas son premier tick, puis envoie une commande neuve par `IMediator`, dans un scope à elle, un intervalle après le démarrage puis à chaque intervalle, sans chevauchement. Une exception d'un cycle est journalisée en erreur et le cycle suivant s'exécute, l'arrêt de l'hôte est propre. La clé `<section>:Interval` de la configuration remplace l'intervalle, validée au démarrage (plus que zéro, moins que la limite d'un timer, environ 49 jours). Un second enregistrement de la même commande est refusé. Ses tests unitaires, sur un hôte et un `FakeTimeProvider` : trois cycles sans attente réelle, aucun avant le premier intervalle, un cycle en échec journalisé suivi du suivant sans arrêter l'hôte, l'arrêt, la configuration, les intervalles refusés. `hardslice-command --every <interval>` (`[d.]hh:mm:ss`, plus que zéro, moins de 49 jours) implique `--endpoint none` et `--parameters none`, qui perdent leur valeur par défaut pour que `--every` refuse `--parameters id` ou `--endpoint http` écrits (code 105, rien de créé), comme un intervalle invalide et `--response none`. Il imprime l'enregistrement du handler et `.AddRecurringCommand<…>("<Module>:<Name>", TimeSpan.Parse("…", CultureInfo.InvariantCulture))`, et génère un test d'intégration qui fait passer trois cycles par `RecurringCommandCycles<TCommand, TResponse>`, une aide de `tests/MyApp.IntegrationTests/` qui garde le service par `KeepHostedService` (PB-062), remplace l'horloge par un `FakeTimeProvider` (PB-060), avance d'un intervalle et rend la réponse du cycle ou lève son exception. HS004 nomme `AddRecurringCommand` dans le correctif d'une commande système que rien n'envoie. HS010 signale dans les slices toute surcharge de `Task.Delay` et du constructeur de `PeriodicTimer` qui ne prend pas de `TimeProvider`, avec un second message (« waits on the system clock »), et pas dans le domaine. `AGENTS.md` : une puce « Background work » dans « Adding a slice », `--every` à l'étape 2, `AddRecurringCommand` dans la carte et la règle d'or 1, les étapes 2 et 3 d'« Adding a first module » fusionnées pour rester à 149 lignes sans l'exemple (142 avec). `add-slice`, `docs/item-templates.md`, `docs/rules.md`, les fiches HS004 et HS010 et le CHANGELOG suivent. Le nom de l'exemple du ticket, `--name CollectRealtimeFeedsCommand`, est refusé depuis PB-036 (suffixe `Command`) : la commande se génère avec `--name CollectRealtimeFeeds`. Contournement que Ghostline peut retirer : `RealtimeCollector` et son interrupteur `Realtime:CollectorEnabled`, remplacés par `.AddRecurringCommand<CollectRealtimeFeedsCommand, CollectedFeedsDto>("Realtime:CollectRealtimeFeeds", …)` dans `RealtimeModule` (l'intervalle passe de `Realtime:Interval` à `Realtime:CollectRealtimeFeeds:Interval`), et `RealtimeCollectorTests` réécrit avec `RecurringCommandCycles`, une fois `Shared/Messaging/RecurringCommand.cs` et `RecurringCommandCycles.cs` repris du template. La vérification de la clé NextRip manquante passe dans le handler, qui échoue alors à chaque cycle au lieu d'arrêter le collecteur. `ScheduleImporter`, qui attend une heure calculée et réessaie, reste un service hébergé.

**Résultat observable**

`dotnet new hardslice-command --module Realtime --name CollectRealtimeFeedsCommand --every 00:00:30` génère une commande système sans paramètre, son handler et son enregistrement périodique dans le module, avec un test qui fait passer trois cycles sans attente réelle. `AGENTS.md` dit où vit le travail en arrière-plan. HS010 signale un timer construit sans `TimeProvider` dans une slice.

**Constat**

Ghostline, entrée « no template nor documentation for a background service » : un service hébergé n'est ni une slice ni un endpoint, et rien ne dit où il va, comment il envoie ses commandes ni comment il se teste. Chaque choix a été deviné : `BackgroundService` dans le dossier de la slice qu'il déclenche, enregistré par le module avec `AddHostedService`, un scope `IServiceScopeFactory` et un `IMediator.Send` par cycle, toute exception attrapée et journalisée (depuis .NET 8, une exception qui sort de `ExecuteAsync` arrête l'hôte), `new PeriodicTimer(interval, TimeProvider)`, options dans l'espace de noms du module, clé manquante journalisée en critique sans arrêter l'API. L'entrée suggérait déjà un envoi récurrent générique dans `Shared/Messaging`. HS010 ne signale que les lectures de l'horloge (`DateTime.UtcNow`) : `new PeriodicTimer(interval)` et `Task.Delay(interval)` passent, et rendent le service impossible à tester avec une horloge simulée.

**Périmètre**

- `Shared/Messaging` : un service hébergé générique et son extension d'enregistrement (`services.AddRecurringCommand<TCommand>(interval)`, forme exacte libre), pour `TCommand : ISystemCommand<TResponse>, new()` (PB-067). Un scope et un envoi par `IMediator` par cycle, une exception d'un cycle journalisée sans arrêter l'hôte, un `PeriodicTimer` construit avec le `TimeProvider` du conteneur, un arrêt propre avec l'hôte. Livré dans les deux variantes, avec ses tests.
- `hardslice-command --every <interval>` : implique `--endpoint none` (PB-067) et `--parameters none` (PB-064), refuse une combinaison contraire ou un intervalle invalide (code 105). Il génère l'enregistrement dans le module, l'intervalle lu dans les options du module avec la valeur passée par défaut, et un test d'intégration qui garde le service (PB-062) et avance un `FakeTimeProvider` (PB-060).
- `AGENTS.md` : un paragraphe « Background work », sous 150 lignes en `--no-sample`, ou un renvoi vers `add-slice` qui le porte. Une tâche périodique passe par `AddRecurringCommand`. Un service hébergé non périodique vit dans le dossier de la slice qu'il déclenche, envoie ses commandes dans un scope par message et reçoit `TimeProvider`.
- HS010 : dans les espaces de noms de slice, `new PeriodicTimer(TimeSpan)` et `Task.Delay(TimeSpan)` sans `TimeProvider` produisent le diagnostic. Fiche, cas positifs et négatifs, seuils de `scripts/measure-analyzers.sh` tenus.
- `docs/item-templates.md` et `add-slice` : l'option `--every`.

**Cas vérifiés**

- Commande générée avec `--every` : vérification verte, son test fait passer trois cycles sans attente réelle.
- Handler qui lève une exception : le cycle suivant s'exécute, l'hôte continue.
- Les autres tests d'intégration ne démarrent pas le service (PB-062).
- `--every` avec `--parameters id`, ou un intervalle invalide : code 105, rien de créé.
- `Task.Delay(TimeSpan.FromSeconds(1))` dans un handler : HS010. `Task.Delay(interval, timeProvider)` : aucun diagnostic.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/measure-analyzers.sh
sondes des templates d'éléments et des règles de scripts/test-template.sh
```

### PB-069 : Répondre 409 à deux commandes qui créent le même agrégat

Statut : terminé le 04/11/2026. Ferme l'entrée « nothing says how two commands that create the same aggregate are serialized » de `ghostline/docs/hardslice-friction.md`. `TransactionBehavior`, dans les deux variantes, traduit une violation d'unicité de PostgreSQL (`PostgresException` de `SqlState` `23505`, levée telle quelle par du SQL du handler ou dans la `DbUpdateException` de `SaveChangesAsync`, au commit compris) en `ConflictException`, répondue 409 avec un message qui ne reprend jamais les valeurs de la clé, après le conflit de concurrence qu'il traduisait déjà. Une exception levée par le handler qui a lui-même attrapé la violation n'est plus une `PostgresException` et passe telle quelle : la contrainte d'exclusion de `ConfirmBooking` (`23P01`, de toute façon hors du filtre) garde sa `BookingConflictException`, ses tests inchangés. Tests d'intégration de `TransactionBehaviorTests`, dans les deux variantes : deux commandes concurrentes sous la même clé, la seconde attendant sur l'index (vérifié par `pg_blocking_pids`) jusqu'au commit de la première, qui réussit pendant que la seconde lève une `ConflictException` sans la clé, une seule ligne gardée. Un handler qui traduit la violation garde son exception. Avec l'exemple, le chemin EF Core : une réservation enregistrée de nouveau sous sa clé primaire donne une `ConflictException`. `scripts/test-template.sh` exige ces tests dans les deux variantes. `AGENTS.md` : une phrase dans la puce du handler de « Adding a slice » (142 et 149 lignes, inchangé). `add-slice` : une puce sur la commande qui crée sous une clé unique (l'index décide, le test d'intégration envoie deux fois la même création et attend le 409, la traduction propre au domaine l'emporte, le verrou `pg_advisory_xact_lock` réservé au handler qui fusionne avec ce qu'une exécution concurrente a créé). Contournement que Ghostline peut retirer : le verrou de `CollectRealtimeFeeds` n'est plus nécessaire pour éviter le 500 : sans lui, une collection concurrente échoue en 409 sans rien écrire, et le cycle suivant de la commande récurrente la reprend. Ghostline le garde si une collection ne doit jamais échouer, puisque le handler fusionne les courses déjà vues, le cas que `add-slice` réserve au verrou. Celui d'`ImportSchedule` reste, pour la même raison.

**Résultat observable**

Deux commandes concurrentes qui créent un agrégat sous la même clé unique répondent l'une 201 (ou 204), l'autre 409, et jamais 500.

**Constat**

Ghostline, entrée « nothing says how two commands that create the same aggregate are serialized » : `CollectRealtimeFeeds` crée un `ObservedTrip` par course et jour de service, sous un index unique. Le collecteur, une seconde instance de l'API ou l'endpoint peuvent lancer la commande en même temps, et le second commit échoue sur l'index avec une `DbUpdateException`, répondue 500. `TransactionBehavior` traduit un conflit de concurrence (`DbUpdateConcurrencyException`) en `ConflictException`, pas une violation d'unicité. Contournement : un verrou consultatif de transaction (`pg_advisory_xact_lock`) pris avant la lecture, comme dans `ImportSchedule`.

**Périmètre**

- `TransactionBehavior` traduit une violation d'unicité de PostgreSQL (`PostgresException`, `SqlState` `23505`) en `ConflictException`, répondue 409 sans exposer les valeurs de la contrainte. Une traduction propre au domaine faite par le handler (comme `ConfirmBooking` pour sa contrainte d'exclusion) l'emporte toujours.
- `AGENTS.md` (ou `add-slice`) : une commande qui crée sous une clé unique s'appuie sur l'index et le 409. Un handler qui doit lire puis créer sans conflit peut prendre un verrou de transaction, documenté, non généré (arbitrage de l'incrément).
- Test de `TransactionBehavior` dans les deux variantes.

**Cas vérifiés**

- Deux créations concurrentes sous la même clé : 201 puis 409.
- Contrainte d'exclusion de Bookings : toujours `BookingConflictException`, réponse inchangée.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application de scripts/test-template.sh, dans les deux variantes
```

### PB-070 : Générer une requête filtrée et des DTO nommés sans le verbe

Statut : terminé le 04/11/2026. Ferme l'entrée « hardslice-query covers reads by id and lists of one aggregate only » de `ghostline/docs/hardslice-friction.md`. `--result filtered` s'ajoute à `single` et `many`, avec `--parameter <Name>:<Type>`, exigé avec lui et refusé avec les autres résultats : un nom en PascalCase et un type écrit comme en C#, parmi `string`, `bool`, `int`, `long`, `decimal`, `double`, `Guid`, `DateOnly`, `TimeOnly` et `DateTimeOffset`. Refus (code 105, rien de créé) : `filtered` sans filtre, filtre sans `filtered`, filtre qui n'est pas `<Name>:<Type>`, type hors de la liste (un enum du domaine se génère avec le type le plus proche, puis se change). La requête porte le filtre nullable (`GetBookingsOnDateQuery(DateOnly? Date)`), lu dans la chaîne de requête par `[AsParameters]`, pour qu'une requête sans lui atteigne le validateur (`NotNull()`, `NotEmpty()` pour une `string`), qui répond 400 en le nommant, au lieu d'un 400 du binding sans corps. `[AsParameters]` évite aussi un nom de paramètre en camelCase qui serait un mot-clé C# (`event`) ou rencontrerait `mediator`, et un second filtre n'est qu'une propriété de la requête et une règle du validateur. Le template génère les tests unitaires du validateur, un test d'intégration de la liste filtrée (marqueur `TODO(hardslice):`) et un du 400 sans filtre, imprime l'enregistrement du handler et du validateur, et laisse dans le handler un marqueur à l'endroit du `Where` et des jointures. Une valeur de test par type (expression C# et texte de la chaîne de requête) : celle de `DateTimeOffset` est encodée (`%2B00:00`), le moteur de templates lisant `2026-11-04T08:30:00Z` comme une date et la réécrivant au format local. Le DTO de toutes les formes s'appelle comme la slice sans son premier mot, le verbe du cas d'usage (`GetBooking` donne `BookingDto`, `ListRoomBookings` `RoomBookingsDto`), un nom d'un seul mot étant gardé entier : deux requêtes qui ne diffèrent que par leur verbe nomment le même DTO, ambigu (CS0104) dans le module qui les enregistre, limite documentée. Vérifié dans les deux variantes, avec chaque type de la liste sur une solution de travail (filtre lu, 400, validateur). `add-slice`, `AGENTS.md` (142 et 149 lignes, inchangé), `docs/item-templates.md`, le README du paquet et le CHANGELOG suivent. Contournement que Ghostline peut retirer : aucun code à changer dans `GetScheduledTrips`, déjà réécrite et dont le DTO a déjà le nom que le template donne, mais ses prochaines requêtes filtrées se génèrent avec `--result filtered --parameter <Name>:<Type>` au lieu de réécrire la requête, le DTO, le handler, la route et les tests. Une requête qui répond un seul DTO selon le filtre (404 sans version en vigueur, comme `GetScheduledTrips`) reste à adapter à la main depuis la liste générée.

**Résultat observable**

`hardslice-query` génère une requête qui prend un paramètre de filtre et répond une liste, avec son validateur. Les DTO générés ne portent plus le verbe de la slice.

**Constat**

Ghostline, entrée « hardslice-query covers reads by id and lists of one aggregate only » : `--aggregate` est exigé, et le template génère soit un DTO lu par son `Id`, soit la liste de tous les agrégats. `GetScheduledTrips`, filtrée par une date sur cinq tables, n'a gardé que l'espace de noms et la classe d'endpoint : requête, DTO, handler, route et tests ont été réécrits. Le DTO s'appelait `GetScheduledTripsDto`, renommé `ScheduledTripsDto`. HS006 a fonctionné comme prévu sur la jointure.

**Périmètre**

- `--result filtered` et `--parameter <Name>:<Type>` (formes libres) : requête avec son paramètre, validateur et ses tests, réponse en liste, paramètre lu dans la chaîne de requête, tests d'intégration du filtre et de la requête invalide.
- Nom du DTO : le nom de la slice sans le verbe initial (`GetBooking` donne `BookingDto`), pour toutes les formes de `--result`.
- Types de paramètre acceptés listés et refusés sinon (code 105).
- `add-slice` et `docs/item-templates.md` suivent.

**Cas vérifiés**

- `--result filtered --parameter Date:DateOnly` : vérification verte, 400 sur une date absente.
- Noms de DTO des trois formes sans verbe.
- Type de paramètre refusé : code 105, rien de créé.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-071 : Dire quand une règle du domaine peut composer une requête (HS006)

Statut : terminé le 04/11/2026. Ferme l'entrée « HS006 and a rule of the domain that a query needs as SQL » de `ghostline/docs/hardslice-friction.md`. `HS006.md` a une section « A rule of the domain in a query » : formes légitimes, un prédicat `Expression<Func<T, bool>>` du domaine passé à un opérateur, ou une composition de `IQueryable<T>` vers `IQueryable<TResult>` qui reçoit du handler chaque requête qu'elle compose, lequel les commence par `AsNoTracking()` et projette. Forme interdite : une aide qui crée sa source ou rend des entités déjà lues, ajoutée aux contournements interdits. Plutôt que de laisser la composition hors de l'analyse, HS006 la suit désormais par les requêtes qu'il lui passe, jamais par son corps : une méthode qui n'est pas un opérateur, rend une requête et en reçoit au moins une, chacune reconnue. La requête composée est garantie quand chacune l'est, sinon la première sans `AsNoTracking()` est nommée comme sa racine. La forme interdite n'est ni suivie ni signalée, comme le dit la fiche (« What the rule does not detect »). Tests de l'analyseur sur les deux formes légitimes (aucun diagnostic), sur une composition qui rend des entités d'une requête sans garantie (signalée, échouait avant), et sur la forme interdite (aucun diagnostic). `extract-to-domain` (chemin d'une règle dont une requête a besoin, forme, tests sur des listes, interdit), `docs/rules.md` et le CHANGELOG suivent. Contournement que Ghostline peut retirer : aucun, `ServiceCalendar.ServicesRunningOn` et `ScheduleVersion.InForceOn` sont la forme légitime, désormais vérifiée par HS006 (sources sous `AsNoTracking()`, résultat projeté), sans diagnostic.

**Résultat observable**

`HS006.md` et `extract-to-domain` disent quelles formes d'une règle du domaine utilisée par une requête sont légitimes, et HS006 se comporte comme la fiche le dit sur chacune.

**Constat**

Ghostline, entrée « HS006 and a rule of the domain that a query needs as SQL » : deux règles de GTFS doivent tourner dans la base (les services qui roulent un jour donné, la version en vigueur à une date). Elles sont dans le domaine en méthodes statiques qui composent un `IQueryable` (`ServiceCalendar.ServicesRunningOn`, `ScheduleVersion.InForceOn`), testées sur des listes, et le handler leur passe `Set<T>().AsNoTracking()`. HS006 ne suit pas une requête à travers une méthode qui n'est pas un opérateur LINQ, et sa fiche interdit de « get the query from a helper only because HS006 cannot analyze those forms ». Elle ne dit pas si une règle du domaine composée ainsi est légitime.

**Périmètre**

- `HS006.md` : une section sur les règles du domaine dont une requête a besoin. Formes légitimes : `Expression<Func<T, bool>>` du domaine, et composition `IQueryable<T>` vers `IQueryable<T>` qui reçoit sa source du handler, lequel garde `AsNoTracking()` sur chaque racine et projette en scalaires. Forme interdite : une aide qui crée elle-même la source ou rend des entités, pour échapper à l'analyse.
- `extract-to-domain` : la même consigne, du côté du domaine.
- Tests de l'analyseur sur les deux formes légitimes et sur la forme interdite, et `docs/rules.md` (limites de HS006) aligné sur ce qu'ils montrent.

**Cas vérifiés**

- Handler qui passe `Set<T>().AsNoTracking()` à une composition du domaine et projette : aucun diagnostic.
- Prédicat `Expression<Func<T, bool>>` du domaine dans un `Where` : aucun diagnostic.
- Forme interdite : le comportement de HS006 est celui que dit la fiche.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
```

### PB-072 : Documenter les écritures en masse d'une commande

Statut : terminé le 04/11/2026. Ferme l'entrée « bulk import against "one transaction per command, never SaveChangesAsync" » de `ghostline/docs/hardslice-friction.md`. `AGENTS.md` admet un second enregistrement anticipé, celui d'une racine avant l'écriture en masse de ses enfants dans la même transaction, et renvoie vers `add-aggregate` (142 et 149 lignes, inchangé). `add-aggregate` a une section « Children written in bulk » : enfants en `--link id` construits par leur méthode de fabrique, racine ajoutée puis enregistrée avant le premier enfant (elle reste suivie, ses événements de domaine sont publiés), écriture par la connexion de `AppDbContext`, qui porte déjà la transaction de la commande (par exemple un `COPY` binaire), jamais par une connexion ni une transaction à part, colonnes et convertisseurs du mapping, clé étrangère immédiate, jamais `DEFERRABLE INITIALLY DEFERRED` ni retirée, délai allongé pour cette commande seule (`Timeout` de l'importeur, `SetCommandTimeout`), jamais dans la chaîne de connexion, et test d'intégration d'un échec en cours de route. Une ligne de « Never » le reprend. `add-slice` nomme le cas parmi les commandes et ne dit plus « never » sans ses exceptions. Aucune aide générée. Aucune règle n'interdisait `SaveChangesAsync` dans un command handler : `BookingsReferenceTests` vérifie que toutes les règles, en mode par défaut et `All`, admettent `ConfirmBooking` qui écrit ses nuits par `COPY` après son enregistrement anticipé. `TemplatePackageTests` vérifie la consigne dans les deux variantes, et qu'aucun fichier du template ne fait d'écriture en masse. Contournement que Ghostline peut retirer : la version de `ImportSchedule` s'enregistre avant ses enfants (`SaveChangesAsync` après `Add`), et les tables enfants retrouvent leur clé étrangère immédiate vers la version. `BulkInsertExtensions` reste dans l'application, qui en est propriétaire.

**Résultat observable**

Le kit agents dit quand une commande peut écrire hors du suivi des modifications, dans quel ordre, et ce que cela demande des clés étrangères.

**Constat**

Ghostline, entrée « bulk import against "one transaction per command, never SaveChangesAsync" » : `ImportSchedule` écrit 3,8 millions d'horaires par un `COPY` binaire dans la transaction ouverte par `TransactionBehavior` (17 secondes pour l'import réel). La version, ajoutée par le suivi des modifications, est enregistrée après le handler, donc après ses enfants. Une clé étrangère vers elle doit alors être `DEFERRABLE INITIALLY DEFERRED`, vérifiée ligne à ligne au commit : 2 minutes, et le commit de Npgsql expire après 30 secondes. Enregistrer la version plus tôt l'éviterait, mais `AGENTS.md` ne permet un enregistrement anticipé que pour traduire une erreur de la base. Contournement : aucune clé étrangère depuis les tables enfants.

**Périmètre**

- `AGENTS.md` : l'exception « save early » couvre aussi l'enregistrement de la racine avant une écriture en masse de ses enfants, dans la même transaction. Le reste de la règle ne change pas.
- `add-aggregate` (ou la skill qui porte PB-066) : une écriture en masse passe par la connexion et la transaction du `AppDbContext`, après l'enregistrement de la racine, avec des clés étrangères immédiates. Le délai de commande s'ajuste pour la commande concernée.
- Aucune aide générée (arbitrage de l'incrément). Une vérification par les analyseurs ou les tests d'architecture que l'exception reste admise, si l'une d'elles interdit aujourd'hui `SaveChangesAsync` dans un command handler.
- `AGENTS.md` sous 150 lignes en `--no-sample`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes « instructions des agents » de scripts/test-template.sh
```

### PB-073 : Ne pas laisser les `.gitkeep` d'un module derrière ses premiers fichiers

Statut : terminé le 04/11/2026. Ferme les entrées « hardslice-module leaves its .gitkeep files behind » et « the frictions of roadmap 1.1 came back » (pour ses `.gitkeep`) de `ghostline/docs/hardslice-friction.md`. `hardslice-module` ne crée plus que son contrat `<Module>Module.cs` : aucune règle n'exige le dossier du domaine ni les dossiers de tests d'un module (les tests d'architecture et HS018 ne lisent que les fichiers C#, l'existence du module se lit dans son contrat par `HardSliceModuleFiles`), et les templates de ses agrégats, entités, slices et événements créent ces dossiers en y écrivant leurs fichiers. Aucun `.gitkeep` n'est donc créé, ni laissé. Sa description, ses lignes imprimées, `AGENTS.md` (142 et 149 lignes, inchangé), `add-module` (qui interdit aussi de créer un dossier vide du module, `.gitkeep` compris), `docs/item-templates.md` et le README du paquet le disent. `TemplatePackageTests` vérifie que le template de module ne livre que son contrat, qu'aucun template ne livre de `.gitkeep` et la consigne dans les deux variantes. Dans `scripts/test-template.sh`, `generate_module` exige que la génération n'ajoute que le contrat et aucun `.gitkeep`, `remove_module` retire tous les dossiers du module, et la variante `--no-sample` vérifie qu'aucun `.gitkeep` ne reste après le module `Rooms`, son agrégat, ses entités, ses slices et ses événements. `demo-add-feature.sh` admet encore les `.gitkeep` des exécutions enregistrées, faites avant ce ticket. Contournement que Ghostline peut retirer : aucun code à changer, ses `.gitkeep` sont déjà supprimés, mais ses prochains modules n'en reçoivent plus et n'ont plus à être nettoyés à la main.

**Résultat observable**

Après la génération d'un module puis de son agrégat, de son entité et de ses slices, aucun `.gitkeep` ne reste dans un dossier qui contient un fichier, ou la sortie de `hardslice-module` dit qu'ils peuvent partir.

**Constat**

Ghostline, entrées « hardslice-module leaves its .gitkeep files behind » et « the frictions of roadmap 1.1 came back » : `hardslice-module` crée un `.gitkeep` dans `src/<App>.Domain/<Module>/` et dans les trois dossiers de tests du module, parce que `dotnet new` ne crée pas de dossier vide (`TemplatePackageTests`). Les templates suivants y ajoutent des fichiers sans les retirer, et aucune consigne ne dit de le faire. Ils ont été supprimés à la main dans les deux modules.

**Périmètre**

- Mécanisme libre : `dotnet new` ne supprime pas de fichier existant. Par exemple, `hardslice-module` ne crée plus que les dossiers qu'un test ou une règle exige (vérifier `TestLayoutTests`, HS018 et les sondes), ou `check` signale un `.gitkeep` à côté d'un autre fichier, ou la sortie du template et `add-module` le disent.
- `TemplatePackageTests` et les démonstrations suivent si la liste des fichiers générés change.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-074 : Revalider les paquets 0.3.0-preview.1 après les retours de Ghostline

Statut : terminé le 04/11/2026. Ferme l'entrée « dotnet ef unusable after generating the solution » de `ghostline/docs/hardslice-friction.md`. `CHANGELOG.md` ajoute ce qui manquait encore à l'entrée `0.3.0-preview.1` : la restauration de `check --build` seulement quand un fichier lu par la restauration a changé (PB-061). Les autres tickets y avaient écrit leur ligne. Le README du paquet de templates liste `--route`, `--method`, `--parameters none`, `--endpoint none` et `--every` de `hardslice-command`, et `--route` de `hardslice-query`, avec des exemples qui passent `--route`. Le README racine nomme les mêmes options, étend les lignes de HS004 (commande système sans endpoint), HS006 (requêtes passées à une règle du domaine) et HS010 (`Task.Delay` et `new PeriodicTimer` sans `TimeProvider`), et sa limite sur les effets externes suit PB-063. Le README des analyseurs nomme la commande système et les minuteries de HS010. `docs/item-templates.md` ne dit plus que `hardslice-module` crée les dossiers du domaine et des tests (PB-073). `CONTRIBUTING.md` décrit le symptôme du cache des outils locaux (`Run "dotnet tool restore"` juste après une restauration réussie), sa cause (une restauration avec un `NUGET_PACKAGES` temporaire hors de `isolate_dotnet_cli_home`) et sa correction (supprimer le fichier du paquet dans `~/.dotnet/toolResolverCache/1/`). Passages locaux sur ce commit : `dotnet test --no-build` (1206 tests verts), `scripts/test-template.sh` complet (environ 1 h 15) et `scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages` sur les paquets reconstruits, tous verts. Contournement que Ghostline peut retirer : aucun code à changer, l'entrée de `dotnet-ef` est déjà supprimée de son cache, et le symptôme a maintenant sa correction écrite.

**Résultat observable**

Le parcours de PB-059 passe à nouveau sur les paquets construits après PB-060 à PB-073, et l'étiquette de PB-051 peut viser ce commit.

**Périmètre**

- `CHANGELOG.md` : l'entrée `0.3.0-preview.1` dit ce que PB-060 à PB-073 ont changé (paquets de l'application, restauration, secrets et tests d'intégration, kit agents, options de `hardslice-command` et `hardslice-query`, `hardslice-entity`, commande système et `AddRecurringCommand`, HS004 et HS010 étendues, 409 sur une clé unique, consignes des cas avancés). `docs/item-templates.md`, `README.md` et les README des paquets listent le nouveau template et les nouvelles options.
- `CONTRIBUTING.md` : le symptôme d'un cache des outils locaux qui vise un dossier supprimé (`Run "dotnet tool restore"` juste après une restauration réussie) et sa correction (supprimer l'entrée concernée de `~/.dotnet/toolResolverCache/1/`). Ghostline l'a rencontré le 03/11/2026 (entrée « dotnet ef unusable after generating the solution ») : `scripts/test-template.sh` isole ce cache depuis PB-021, l'entrée venait d'une sonde lancée hors de `isolate_dotnet_cli_home` sur la machine du mainteneur. Un utilisateur des paquets publiés n'est pas concerné.
- Passage complet de `scripts/test-template.sh` et de `scripts/verify-published.sh --source artifacts/packages`.
- Statut de PB-051 : le commit que vise l'étiquette.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
for p in Analyzers Tool Templates; do dotnet pack src/HardSlice.$p/HardSlice.$p.csproj -c Release -o artifacts/packages; done
scripts/verify-published.sh 0.3.0-preview.1 "$(mktemp -d)" --source artifacts/packages
```

### PB-075 : Proposer dans HS902 de ne plus mapper un objet valeur

Statut : terminé le 04/11/2026. Ferme l'entrée « HS902 on an entity turned into a value object points to the wrong fix » de `ghostline/docs/hardslice-friction.md`. Le correctif du message de HS902 se termine par « or, if '{0}' is a value object, remove '{4}' or map it with ComplexProperty in its entity », avant « Skill: add-aggregate ». '{4}' nomme le mapping à retirer : la classe de configuration et la propriété `DbSet` sont celles que nomme déjà '{1}', mais pour `modelBuilder.Entity<Room>()` c'est l'appel (`Entity<Room>`), jamais `OnModelCreating` entier que '{1}' nomme. `HS902.md`, le même fichier dans les deux variantes du template, cite le nouveau diagnostic, et son étape 2 décrit le cas d'une entité devenue objet valeur dont l'ancien mapping existe encore : retirer le mapping que nomme le message, mapper l'objet valeur dans la configuration de son entité avec `ComplexProperty` (ou `OwnsOne`), jamais lui ajouter `IEntity`, puis ajouter une migration. Sa section « Skill » dit que `add-aggregate` ne s'applique pas à un objet valeur. Tests qui échouaient avant : les messages attendus de `ClassificationAnalyzerTests` (les trois formes de mapping, et l'appel générique `Entity<Untagged<int>>`) et de `BookingsReferenceTests`, la fiche qui cite le diagnostic, et un test des correctifs de la fiche. La sonde HS902 de `scripts/test-template.sh` exige le nouveau correctif, et `demos/agent-fix/HS902/diagnostic.txt` le suit. `CHANGELOG.md` a sa ligne. Passages locaux : `dotnet test --no-build` (1207 tests verts) et la sonde HS902 lancée seule sur les deux variantes. Les paquets ne sont pas reconstruits : un ticket de revalidation suit, sur lequel l'étiquette de PB-051 sera posée. Contournement que Ghostline peut retirer : aucun, la configuration de `StopTime` est déjà remplacée par celle de `TripStopTimes`.

**Résultat observable**

Le message de HS902 propose aussi, pour un type devenu objet valeur, de retirer son mapping d'entité ou de le mapper en `ComplexProperty` dans son entité, et `HS902.md` décrit ce correctif.

**Constat**

Ghostline, entrée « HS902 on an entity turned into a value object points to the wrong fix » (04/11/2026, roadmap 2.3) : pendant que `StopTime` devenait un `record` sans `IEntity`, encore mappé par `StopTimeConfiguration`, HS902 a affiché « Fix: implement IAggregateRoot if 'StopTime' is the root of its aggregate, IEntity otherwise. Skill: add-aggregate. » Le bon correctif était l'inverse : ne plus mapper le type, ou le mapper en `ComplexProperty` de son entité. `add-aggregate` ne s'applique pas à un type qui n'est pas un agrégat.

**Périmètre**

- Message de HS902 (`ClassificationAnalyzer`) : il ajoute « or, if '{0}' is a value object, remove '{1}' or map it with ComplexProperty in its entity », où le mapping à retirer est la configuration, le `DbSet` ou l'appel à `Entity<T>()` (pas `OnModelCreating` entier).
- `HS902.md` (le même fichier dans les deux variantes du template) : le diagnostic cité et un correctif pour ce cas.
- Les textes des diagnostics sont figés par la publication : ce ticket passe avant PB-051, et un ticket de revalidation des paquets le suit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sonde HS902 de scripts/test-template.sh
```

### PB-076 : Donner un `Fix:` et un `Doc:` aux erreurs de l'outil sur les fichiers HardSlice de la solution

Statut : terminé le 04/11/2026. Ferme l'entrée « no path to bring a generated solution to a newer template » de `ghostline/docs/hardslice-friction.md` pour sa partie « misleading message ». La commande de mise à niveau reste dans la tâche « mettre à niveau une solution générée vers un template plus récent ». Chaque erreur de `AnalyzerVersion` (`Directory.HardSlice.props` absent, sans une seule `GlobalPackageReference` versionnée ou à une autre version, `Directory.Packages.props` absent ou sans l'import, un de ces deux fichiers en XML invalide, un projet qui n'a pas reçu `HardSlice.Analyzers`) et celle de `Solution.Find` sans `.config/dotnet-tools.json` portent désormais un `Fix:` et finissent par `Doc: https://github.com/vincentaugerot/hardslice/blob/v<version>/docs/getting-started.md#when-check-stops-on-a-hardslice-file`, à l'étiquette de la version de l'outil. Un fichier absent, ou à une autre version, dit sa cause probable : « The solution was probably generated by another template or another version of dotnet hardslice, whose HardSlice files differ », ou, pour une autre version, une autre version des templates ou l'une des deux versions changée seule. Le `Fix:` d'un fichier protégé dit qu'un mainteneur, puisque `Directory.HardSlice.props` et `.config/dotnet-tools.json` sont protégés, copie le fichier d'une solution générée à neuf par le même template dans un dossier temporaire, `dotnet new hardslice-api -n <nom de la solution> --no-sample` avec `HardSlice.Templates` à la version de l'outil, ou remet l'entrée `hardslice.tool` à la version de la solution puis lance `dotnet tool restore`. Celui de `Directory.Packages.props`, que l'application possède, dit de le reprendre de la même génération puis d'y remettre les versions des paquets de l'application. `docs/getting-started.md` a la section « When check stops on a HardSlice file » : les trois fichiers lus, la cause probable, les deux correctifs et qui les fait, et l'absence de commande de mise à niveau. Le README de `HardSlice.Tool` le dit. Tests qui échouaient avant (19 cas de `CheckCommandTests`) : les messages attendus d'une autre version, de l'import absent, de la référence non versionnée, du manifeste absent et d'un projet sans les analyseurs, et les nouveaux tests de `Directory.HardSlice.props` absent (sous le nom `Ghostline`), de `Directory.Packages.props` absent et du XML invalide. Un test vérifie que la section existe dans `getting-started.md` et nomme ce que disent les erreurs. Dans `scripts/test-template.sh`, le bloc de l'autre version devient la sonde `probe_hardslice_files`, qui exige le `Fix:` et le `Doc:` sur les deux scripts, puis retire `Directory.HardSlice.props` et exige la cause, la génération sous le nom de la solution et le `Doc:`, avec et sans `--build`. `CHANGELOG.md` a sa ligne. `AGENTS.md` généré n'est pas modifié (142 et 149 lignes). Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1212 tests verts) et la sonde `probe_hardslice_files` lancée seule. Les paquets ne sont pas reconstruits : un ticket de revalidation suit, sur lequel l'étiquette de PB-051 sera posée. Contournement que Ghostline peut retirer : aucun, ses fichiers HardSlice restent à mettre à niveau par un mainteneur, ce que le message dit désormais.

**Résultat observable**

Sur une solution dont un fichier HardSlice manque ou porte une autre version, `dotnet hardslice check` dit la cause probable (solution générée par un autre template ou une autre version de l'outil), un `Fix:` (reprendre le fichier d'une génération neuve du même template, par un mainteneur s'il est protégé, ou remettre l'outil à la version de la solution) et un `Doc:` vers la section de `getting-started.md` qui le décrit.

**Constat**

Ghostline, entrée « no path to bring a generated solution to a newer template » (04/11/2026) : avec l'outil reconstruit après PB-060 à PB-074, `scripts/check.sh` s'arrête aussitôt sur « error: Directory.HardSlice.props was not found in '/root/Github/ghostline': it must reference HardSlice.Analyzers 0.3.0-preview.1, the version of dotnet hardslice. » (`src/HardSlice.Tool/AnalyzerVersion.cs`). Le message n'a ni `Fix:` ni `Doc:`, contrairement aux diagnostics, et ne dit pas que la solution a été générée par un template d'une autre disposition, ni quoi faire.

**Périmètre**

- Les erreurs de `AnalyzerVersion` et de `Solution.Find` sur un fichier HardSlice manquant, invalide ou à une autre version : cause probable, `Fix:` et `Doc:`.
- La section de `docs/getting-started.md` que vise le `Doc:`, à l'étiquette de la version de l'outil.
- Le texte de ces erreurs est lu par les agents et figé par la publication : ce ticket passe avant PB-051, et un ticket de revalidation des paquets le suit. La commande de mise à niveau d'une solution générée n'en fait pas partie.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sonde probe_hardslice_files de scripts/test-template.sh
```

### PB-077 : Montrer d'abord au hook après édition les erreurs des fichiers édités

Statut : terminé le 04/11/2026. Ferme l'entrée « the build hook reports the files not yet edited of a planned change » de `ghostline/docs/hardslice-friction.md`. Après l'édition d'un `.cs`, `AgentHook.AfterEdit` trie les erreurs localisées de `check --build` (`fichier(ligne,colonne): error ...`, chemin absolu ou relatif ramené à la racine de la solution) : celles des fichiers édités restent en entier, celles des autres fichiers sont retirées et comptées sur une dernière ligne, « HardSlice: 3 more errors in 2 other files, not shown here since the next edits of your change may fix them. Once the change is done, run scripts/check.sh --build to see those left: the full check before handing back lists every error. » Une ligne qui ne nomme aucun fichier (erreur de l'outil, `CSC : error`) et les titres de `check --build` restent. Sans erreur dans un fichier édité, ou sans erreur ailleurs, la réponse est celle d'avant, pour ne jamais cacher une erreur que l'édition a causée ailleurs. Le hook de fin de tour, `check --build` et `scripts/check.sh` ne changent pas. `docs/agent-loop.md` et le README de `HardSlice.Tool` le disent. Test qui échouait avant : `AfterEditErrorsTests`, nourri des charges utiles enregistrées de Claude Code, Codex et Copilot CLI (les trois adaptateurs) : erreurs du fichier édité montrées et autres comptées (3 cas rouges avant la correction), toutes montrées sans erreur dans le fichier édité, pas de décompte sans autre erreur, liste entière au hook de fin. La sonde `probe_claude_hooks` de `scripts/test-template.sh` ajoute, sur un vrai build, un second fichier qui lit `DateTime.Today` : après l'édition du premier, son HS010 n'est que compté, et le hook de fin les liste tous les deux. `CHANGELOG.md` a sa ligne. `AGENTS.md` généré n'est pas modifié (142 et 149 lignes). Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1222 tests verts), les sondes `probe_claude_hooks` et `probe_codex_and_copilot_hooks` lancées seules. Les paquets ne sont pas reconstruits : un ticket de revalidation suit, sur lequel l'étiquette de PB-051 sera posée. Contournement que Ghostline peut retirer : aucun, il lisait et ignorait les erreurs des fichiers pas encore édités, ce que le hook lui épargne désormais.

**Résultat observable**

Après une édition, le hook affiche en entier les erreurs des fichiers édités, puis seulement un décompte des autres (« 12 more errors in 4 other files »). Si aucune erreur ne concerne les fichiers édités, il les affiche toutes, comme avant, pour ne jamais cacher une erreur que l'édition a causée ailleurs. La vérification complète du hook de fin de tour garde la liste entière.

**Constat**

Ghostline, entrée « the build hook reports the files not yet edited of a planned change » (04/11/2026, feuille de route 2.3) : pendant un changement planifié d'une dizaine de fichiers, le hook `PostToolUse` (`AgentHook.AfterEdit`, `src/HardSlice.Tool/AgentHook.cs`) a affiché après chaque édition toutes les erreurs de la solution, jusqu'à quinze lignes, la plupart dans des fichiers que les éditions suivantes allaient changer (les tests de `StopTime`, `GtfsFeed`, le mapping). L'agent les lit et les ignore jusqu'à la dernière édition, ce qui remplit son contexte.

**Périmètre**

- La réponse du hook après une édition de Claude Code, Codex et Copilot CLI : les erreurs localisées (`fichier(ligne,colonne): error ...`) des fichiers édités en entier, celles des autres fichiers comptées, une ligne sans fichier (erreur de l'outil, `CSC : error`) toujours gardée.
- Le hook de fin de tour, `check --build` lancé à la main et `scripts/check.sh` ne changent pas.
- Le texte de cette réponse est lu par les agents et figé par la publication : ce ticket passe avant PB-051, et un ticket de revalidation des paquets le suit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sonde probe_claude_hooks de scripts/test-template.sh
```

### PB-078 : Laisser rendre la main dès le premier échec de l'outil lui-même au hook de fin de tour

Statut : terminé le 04/11/2026. Ferme l'entrée « the Stop hook relaunches the agent on a failure only a protected file can fix » de `ghostline/docs/hardslice-friction.md`. `CheckCommand.StoppedOnProtectedFile` dit que la vérification s'est arrêtée avant le build sur ce que seul un mainteneur corrige : aucune solution (manifeste de l'outil absent) ou une erreur de `Directory.HardSlice.props` (absent, XML invalide, sans version ou à une autre version), séparées des erreurs de `Directory.Packages.props` (`AnalyzerVersion.References` puis `AnalyzerVersion.Imports`). Sur un tel échec, `AgentHook.BeforeHandingBack` ne compte aucune relance : il remet l'erreur à l'agent une fois, « HardSlice: the check stops before the build on a protected HardSlice file of the solution, so the work is not verified. Only a maintainer can fix it, as the error below says: do not try to fix it. Finish now by telling the user that the check fails on this file and what a maintainer must do, with the Fix: and the Doc: of the error. This hook lets you finish: it does not relaunch you for this failure. », suivie de l'erreur de PB-076. Les fins suivantes le laissent finir, avec un `systemMessage` pour l'utilisateur sous Claude Code et Codex, dans ce tour et les suivants : `StopRetries` garde les échecs rapportés de la session dans un second fichier, `<cli>-<session>.reported.json`, que les nouveaux tours ne vident pas et qu'une vérification réussie efface. Le compte de relances de la constatation de Ghostline, qui repartait à chaque message de l'utilisateur, ne s'applique donc plus. Un état qui ne peut s'écrire rapporte l'échec à la première fin du tour seulement. Les relances des autres échecs (build, tests, marqueurs, import absent de `Directory.Packages.props`) ne changent pas. Tests qui échouaient avant, nourris des charges utiles enregistrées : `Directory.HardSlice.props` absent sous Claude Code (rapporté une fois, fin laissée, nouveau tour laissé, oublié après une vérification réussie) et sous Copilot CLI (un seul `decision: "block"`), autre version après une relance pour un échec du build. Un test garde les trois relances de l'import absent. La sonde `probe_hardslice_files` de `scripts/test-template.sh` lance le vrai hook `Stop` sans `Directory.HardSlice.props` : code 2 avec l'erreur, puis fin laissée. `docs/agent-loop.md`, `docs/getting-started.md`, `docs/agents/support.md` et le README de `HardSlice.Tool` le disent, `CHANGELOG.md` a sa ligne. `AGENTS.md` généré n'est pas modifié (142 et 149 lignes). Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1226 tests verts), les sondes `probe_hardslice_files`, `probe_claude_hooks` et `probe_codex_and_copilot_hooks` lancées seules. Les paquets ne sont pas reconstruits : un ticket de revalidation suit, sur lequel l'étiquette de PB-051 sera posée. Contournement que Ghostline peut retirer : aucun, son agent expliquait le conflit à chaque relance, ce que le hook ne lui demande plus qu'une fois.

**Résultat observable**

Quand la vérification s'arrête avant le build sur un fichier HardSlice protégé (`.config/dotnet-tools.json` absent, `Directory.HardSlice.props` absent, en XML invalide, sans version ou à une autre version : les erreurs de PB-076), le hook de fin de tour de Claude Code, Codex et Copilot CLI remet l'erreur à l'agent une seule fois dans la session, avec la consigne de ne pas chercher à la corriger et de rendre la main en disant à l'utilisateur ce qu'un mainteneur doit faire, puis le laisse finir, comme après le refus d'une édition d'un fichier protégé. Un échec du build, des tests, des marqueurs ou de `Directory.Packages.props`, que l'agent peut corriger, garde ses trois relances.

**Constat**

Ghostline, entrée « the Stop hook relaunches the agent on a failure only a protected file can fix » (04/11/2026) : le hook de fin de tour (`AgentHook.BeforeHandingBack`, `StopRetries`, `src/HardSlice.Tool/`) a relancé l'agent deux fois sur « Directory.HardSlice.props was not found », qu'on ne corrige qu'en créant un fichier protégé et en éditant `Directory.Packages.props`, protégé lui aussi à ce moment-là. Chaque relance coûte un tour à répéter la même explication, jusqu'à la limite de trois, et le compte repart à chaque message de l'utilisateur : tant que l'agent attend que l'utilisateur copie les fichiers, chaque échange coûte jusqu'à trois tours de plus sur le même échec.

**Périmètre**

- `check` dit quand il s'arrête sur ce que seul un mainteneur corrige : aucune solution trouvée (manifeste de l'outil absent) ou une erreur de `Directory.HardSlice.props`. Les erreurs de `Directory.Packages.props`, que l'application possède, n'en font pas partie.
- Le hook de fin de tour rapporte un tel échec une fois par session et par échec, dans ce tour ou un précédent, et l'oublie quand la vérification passe. Le nombre de relances de `StopRetries` ne change pas pour les autres échecs.
- Le texte de cette réponse est lu par les agents et figé par la publication : ce ticket passe avant PB-051, et un ticket de revalidation des paquets le suit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes probe_hardslice_files, probe_claude_hooks et probe_codex_and_copilot_hooks de scripts/test-template.sh
```

### PB-079 : Donner au pipeline HTTP son dossier de `Shared`, et dire ce que HS015 attend des réponses du middleware

Statut : terminé le 04/11/2026, arbitrages 1 et 2 validés le même jour. Ferme les entrées « no folder of Shared for a cross-cutting HTTP concern, authentication ended in Behaviors » et « HS015 does not see the 401 of an authorization policy » de `ghostline/docs/hardslice-friction.md`, et la tâche « dire où va l'authentification dans Shared et ce que HS015 attend des réponses du middleware ». `hardslice.json` généré autorise `["Messaging", "Persistence", "Behaviors", "Http"]`, format inchangé. `BadRequestExceptionHandler`, `ValidationExceptionHandler`, `DomainExceptionHandler` et `ExplicitOffsetJsonConverter` passent dans `Shared/Http` (espace de noms `MyApp.Shared.Http`, `using` ajouté à `Program.cs`, ordre et enregistrement inchangés), leurs tests unitaires dans `tests/MyApp.Tests/Shared/Http/`, dans les deux variantes. `Shared/Behaviors` ne garde que le pipeline du médiateur. `HS017.md` donne le rôle de chaque dossier dans un tableau (`Http` : réponses aux erreurs et aux requêtes illisibles, schémas d'authentification, politiques d'autorisation, limitation de débit, CORS), la liste des quatre dossiers dans la règle, l'exemple JSON et le message, et son correctif 4 envoie un schéma d'authentification partagé par plusieurs modules dans `Http`, jamais dans `Behaviors`. `AGENTS.md` sépare les lignes `Shared/Behaviors/` et `Shared/Http/`, qui renvoie à `HS015.md` pour la place d'une politique. La ligne `Shared/` est retirée, la règle d'or 7 disant désormais « never a use case » : 142 et 149 lignes, comme avant. `HS015.md` restreint la phrase sur la signature aux réponses que renvoie le délégué, dit que le module porte par son groupe les politiques qui couvrent tous ses endpoints, et a la section « Responses of the middleware » : un 401, un 403 ou un 429 n'est pas dans la signature, le schéma et ses politiques vivent dans `Shared/Http`, la politique va sur le groupe dans `<Module>Module.cs` quand elle couvre tout le module et sur l'endpoint dans sa slice sinon, une `FallbackPolicy` protège tout endpoint sans `AllowAnonymous`, et un test d'intégration du 401 tient lieu de la signature. Aucun message de diagnostic ne change. La spécification (disposition de `Shared`, ligne de HS017, décision du 04/11/2026) et `CHANGELOG.md` suivent. Les exécutions enregistrées de `demos/add-feature/` importent les gestionnaires depuis `Shop.Shared.Behaviors` : `changes.rename` accepte une ligne `using <ancien> <nouveau>`, qui ajoute `using <nouveau>;` après `using <ancien>;` dans les fichiers C# rejoués, et chaque exécution reçoit `using Shop.Shared.Behaviors Shop.Shared.Http` (README de la démonstration). Tests qui échouaient avant : `Template_hardslice_json_allows_the_default_Shared_folders_in_the_slices_style` (quatre dossiers), `Template_Shared_holds_the_allowed_folders_each_described_by_HS017_and_AGENTS_md` (dossiers de `Shared` égaux à la liste générée, rôle de chacun dans `HS017.md`, ligne de chacun dans `AGENTS.md` avec et sans l'exemple, réponses HTTP hors de `Behaviors`) et `HS015_sheet_says_what_it_expects_of_the_responses_of_the_middleware`. `ExceptionHandlersTests`, dans les deux variantes, fixe les réponses des trois gestionnaires (400 et motif d'une requête illisible, 400 et champs au nom du client d'une erreur de validation, 400 et 409 du domaine, toute autre exception laissée au suivant). Dans `scripts/test-template.sh`, la sonde `probe_shared_folders` remplace celle de `Shared/Helpers` dans les deux variantes : un schéma d'authentification par clé, sa politique et son enregistrement dans `Program.cs` sous `Shared/Http` passent `check.sh`, le même sous `Shared/Security` échoue sur HS017 avec les quatre dossiers (`check.sh`, et `check.ps1` sans l'exemple). La liste des tests de la fondation de `Blank` exige les tests de `Shared/Http`. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1232 tests verts), la sonde `probe_shared_folders` dans les deux variantes, les sondes HS017 du scénario avec l'exemple, la liste des tests de la fondation de `Blank`, `probe_hardslice_files`, `probe_claude_hooks` et `probe_codex_and_copilot_hooks`, lancées seules sur des solutions générées depuis les paquets locaux, et `scripts/demo-add-feature.sh verify-recorded`. Les paquets ne sont pas reconstruits : PB-080 les revalide. Contournement que Ghostline peut retirer : `Shared/Behaviors/AdminKey.cs` passe dans `Shared/Http/`, une fois son `hardslice.json`, protégé, mis à niveau par un mainteneur ou par la mise à niveau de PB-086. Aucun contournement pour HS015 : la politique sur l'endpoint de `Schedule` et la signature `Task<Ok<T>>` sont la forme que la fiche décrit désormais.

**Résultat observable**

Une solution générée autorise `Shared/Http`, qui porte les réponses HTTP aux erreurs et aux requêtes illisibles, et où `AGENTS.md` et `HS017.md` disent que vont l'authentification, les politiques d'autorisation, la limitation de débit et CORS. `Shared/Behaviors` ne porte plus que le pipeline du médiateur. `HS015.md` dit qu'une réponse du middleware (401, 403, 429) n'est pas dans la signature de l'endpoint, où va la politique, et quel test la couvre.

**Constat**

Ghostline, entrées « no folder of Shared for a cross-cutting HTTP concern, authentication ended in Behaviors » et « HS015 does not see the 401 of an authorization policy » (04/11/2026, feuille de route 2.1) :

- Le schéma d'authentification par clé d'administration (`AuthenticationHandler`, politique, extension `RequireAdminKey()`, options, avertissement au démarrage) protège des endpoints de deux modules. Il a fini dans `Shared/Behaviors/AdminKey.cs`, le dossier autorisé le plus proche, que le correctif 4 de `HS017.md` décrit comme « the request pipeline and HTTP error answers ». Un module `Admin`, sans agrégat ni cas d'usage, a été écarté.
- `HS015.md` dit que « `TypedResults` put every response of the endpoint in its signature ». Le 401 d'une politique est répondu par le middleware avant le délégué : la signature reste `Task<Ok<T>>`, et `Results<Ok<T>, UnauthorizedHttpResult>` mentirait dans l'autre sens. La fiche dit aussi que le module porte les politiques par son groupe, alors que `Schedule` mêle une lecture ouverte et une écriture protégée : la politique est allée sur l'endpoint, dans sa slice, ce que HS015 accepte sans le dire.

**Périmètre**

- `hardslice.json` généré : `"allowedFolders": ["Messaging", "Persistence", "Behaviors", "Http"]`, format inchangé (`"version": 1`). Les tests d'architecture de HS017, les sondes des dossiers de `Shared` et la spécification suivent.
- Les trois gestionnaires d'exceptions et `ExplicitOffsetJsonConverter` passent de `Shared/Behaviors` à `Shared/Http`, dans les deux variantes, avec leurs espaces de noms, leur enregistrement et leurs tests. L'ordre du pipeline et les réponses ne changent pas.
- `HS017.md` : le rôle de chaque dossier (`Behaviors` pour le pipeline du médiateur, `Http` pour le pipeline HTTP, avec l'authentification en exemple). `AGENTS.md` : les lignes de `Shared/Behaviors/` et `Shared/Http/` dans la carte, sous 150 lignes dans les deux variantes (149 aujourd'hui sans l'exemple : une ligne est regagnée ailleurs).
- `HS015.md` : un paragraphe sur les réponses du middleware. La politique va sur le groupe du module quand elle couvre tous ses endpoints, sur l'endpoint dans sa slice sinon. `FallbackPolicy` protège tout endpoint qui ne dit pas `AllowAnonymous`. Un test d'intégration du 401 tient lieu de la signature. La phrase sur la signature est restreinte aux réponses que renvoie le délégué. Aucun message de diagnostic ne change.
- `CHANGELOG.md` a sa ligne.

**Cas vérifiés**

- Un schéma d'authentification dans `Shared/Http` : vérification verte. Le même dans `Shared/Security` : HS017, dont le message liste les quatre dossiers.
- Une requête illisible, une erreur de validation et une erreur du domaine : mêmes réponses qu'avant le déplacement, dans les deux variantes.
- `AGENTS.md` : moins de 150 lignes avec et sans l'exemple.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application et des règles de scripts/test-template.sh, dans les deux variantes
```

### PB-080 : Revalider les paquets 0.3.0-preview.1 après PB-075 à PB-079 et PB-085

Statut : terminé le 04/11/2026. Dernier ticket avant PB-051, dont l'étiquette vise son commit. Ferme l'entrée « a rebuild under the same version stays invisible to the NuGet cache » de `ghostline/docs/hardslice-friction.md`. `CHANGELOG.md` dit déjà ce que livrent PB-075 à PB-079 et PB-085 : chaque ticket y avait écrit sa ligne, rien n'y manque. `HS001.md` disait encore que `Shared/Behaviors` traduit une `DomainException` ou une `ConflictException` : depuis PB-079, c'est `Shared/Http`, en 400 ou 409. Le README racine dit que le hook rend après une édition les erreurs des fichiers édités en entier et le compte des autres (PB-077), qu'un échec sur un fichier HardSlice protégé n'est rendu à l'agent qu'une fois, qui rend alors la main en disant ce qu'un mainteneur doit faire (PB-078), et que `check` donne un `Fix:` à chaque erreur sur un fichier HardSlice (PB-076). Le README du paquet de templates dit la même chose de ses hooks. Les README ne présentent pas les dossiers de `Shared` ni HS902 au-delà de ce qui reste juste, et celui de l'outil suivait déjà PB-076 à PB-078. `CONTRIBUTING.md` dit qu'une reconstruction sous la même version laisse deux caches servir l'ancienne en silence, et qu'il faut purger les deux : le dossier global des paquets NuGet (`dotnet nuget locals global-packages --clear`, ou les seuls dossiers `hardslice.*` de `~/.nuget/packages/`) et le fichier `hardslice.tool` de `~/.dotnet/toolResolverCache/1/`. Paquets reconstruits dans `artifacts/packages` sur ce commit. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1234 tests verts), `scripts/test-template.sh` complet (environ 1 h) et `scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages` sur les paquets reconstruits, tous verts. Contournement que Ghostline peut retirer : aucun dans le code. Sa purge à la main est désormais la procédure écrite : à faire une fois sur ce commit, avant d'y refaire sa migration. C'est la dernière reconstruction avant la publication.

**Résultat observable**

Le parcours de PB-059 passe à nouveau sur les paquets construits après PB-075 à PB-079 et PB-085, et l'étiquette de PB-051 peut viser ce commit.

**Périmètre**

- `CHANGELOG.md` : l'entrée `0.3.0-preview.1` dit ce que PB-075 à PB-079 ont changé (correctif de HS902 pour un objet valeur, `Fix:` et `Doc:` des erreurs de l'outil sur les fichiers HardSlice, erreurs des fichiers édités d'abord après une édition, fin de tour sur un fichier HardSlice protégé, dossier `Shared/Http` et réponses du middleware dans HS015, migrations qui convertissent des lignes et mapping de champs privés dans `add-aggregate`). Chaque ticket y a écrit sa ligne : ce ticket vérifie que l'entrée dit ce que livre la version.
- `README.md` et README des paquets : ce que PB-075 à PB-079 et PB-085 changent de ce qu'ils présentent (dossiers de `Shared`, erreurs de l'outil, réponses de ses hooks).
- Passage complet de `scripts/test-template.sh` et de `scripts/verify-published.sh --source artifacts/packages` sur les paquets reconstruits.
- Les paquets ne sont reconstruits qu'ici : Ghostline purge ses caches et refait sa migration sur ce commit seulement.
- Statut de PB-051 : le commit que vise l'étiquette.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
for p in Analyzers Tool Templates; do dotnet pack src/HardSlice.$p/HardSlice.$p.csproj -c Release -o artifacts/packages; done
scripts/verify-published.sh 0.3.0-preview.1 "$(mktemp -d)" --source artifacts/packages
```

### PB-081 : Générer et tester un endpoint protégé avec `--require`

Statut : terminé le 04/11/2026, arbitrage 3 validé le même jour. Ferme l'entrée « no template option, test helper or skill for a protected endpoint » de `ghostline/docs/hardslice-friction.md`, et la tâche « générer et tester un endpoint protégé (--require, client authentifié d'AppFactory, skill) ». `hardslice-command` et `hardslice-query` prennent `--require <policy>` : l'endpoint chaîne `.RequireAuthorization("<policy>")` dans sa slice (corps du délégué en retrait, appel chaîné sur sa ligne, comme l'endpoint de Ghostline), avec un commentaire qui dit que le 401 ou le 403 n'est pas dans la signature (HS015). Les tests générés passent par `app.CreateAuthorizedClient("<policy>")`, un symbole qui remplace `app.CreateClient().` aux mêmes appels, et un test `Rejects_a_request_without_authentication_before_its_handler` envoie la requête sans client authentifié et attend 401 : après le test du 400 d'une commande avec paramètres, après celui du succès d'une commande sans paramètres, après celui du 404, du 400 ou de la liste d'une requête. Le nom de la politique est fait de lettres, de chiffres, `.`, `_`, `:` et `-`, en commençant par une lettre : un autre est refusé (code 105, rien de créé), comme `--require` avec `--endpoint none` ou `--every`, qui n'ont pas d'endpoint. Après les lignes d'enregistrement, le template dit ce que la politique demande (schéma dans `Shared/Http`, client dans `AuthorizedClients` d'`AppFactory`). `AppFactory`, le même fichier dans les deux variantes, a la table `AuthorizedClients` (nom de la politique, insensible à la casse comme ASP.NET Core, vers une action qui configure le client), vide à la génération et remplie une fois par l'application. `CreateAuthorizedClient(policy)` est une extension de `WebApplicationFactory<Program>`, déclarée à côté : elle sert aussi une instance dérivée par `WithWebHostBuilder`, comme `FeedServer.App` de Ghostline, et lève une `InvalidOperationException` qui dit où ajouter le client d'une politique absente. `add-slice` a la section « Protected endpoints » (schéma et politiques dans `Shared/Http`, groupe ou endpoint comme le dit `HS015.md`, `--require`, client de test d'`AppFactory`, test du 401), renvoyée depuis les étapes 4 et 7 et sa description. Pas de skill `add-authorization`. `AGENTS.md` ne change pas (142 et 149 lignes). `docs/item-templates.md`, le README racine, celui du paquet de templates et `CHANGELOG.md` suivent. Sans l'option, les fichiers et les lignes imprimées sont identiques à ceux du template de HEAD, vérifié sur 26 combinaisons d'options des deux templates (réponses, paramètres, méthodes, routes, `--endpoint none`, `--every`, refus). Tests qui échouaient avant : `Slice_item_templates_protect_their_endpoint_with_the_policy_of_require` (commande et requête), `Slice_item_templates_accept_a_policy_name_that_a_string_of_the_endpoint_can_hold`, `AppFactory_holds_the_client_of_each_authorization_policy` et `Add_slice_says_how_to_protect_an_endpoint`, plus le compte des refus et des actions finales des deux templates. Dans `scripts/test-template.sh`, la sonde `probe_protected_endpoints`, dans les deux variantes : refus de `--require` avec `--endpoint none`, `--every` et deux noms invalides (code 105, rien de créé), puis, sur le schéma par clé de PB-079 dans `Shared/Http`, une commande avec paramètres, une commande sans paramètres et une requête générées avec `--require ProbeKey`. Tant qu'`AppFactory` n'a pas le client, les tests qui l'envoient échouent avec le message attendu et les trois tests du 401 passent. Le client ajouté, seuls les tests `TODO(hardslice):` échouent, puis la vérification passe après la complétion de référence. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1250 tests verts), et la sonde `probe_protected_endpoints` lancée seule sur des solutions générées depuis les paquets locaux, avec l'exemple (`Bookings`) et sans (`Rooms`, après `probe_module_template` et `probe_aggregate_template`). Les paquets ne sont pas reconstruits : PB-088 les revalide. Contournement que Ghostline peut retirer : l'extension `CreateAdminClient()` et sa classe `AdminClient` de `tests/Ghostline.IntegrationTests/AppFactory.cs`, une fois le fichier mis à niveau : la clé de test reste dans `ConfigureWebHost`, son client devient l'entrée `[AdminKey.Policy] = client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey)` d'`AuthorizedClients`, et les quatre appels deviennent `CreateAuthorizedClient(AdminKey.Policy)`. Ses prochains endpoints d'administration se génèrent avec `--require` au lieu d'ajouter la politique et le test du 401 à la main.

**Résultat observable**

`dotnet new hardslice-command --module Schedule --name ImportSchedule --parameters none --route versions --require AdminKey` génère un endpoint qui chaîne `.RequireAuthorization` avec la politique `AdminKey`, un test d'intégration du 401 sans authentification, et un test du succès qui passe par le client authentifié d'`AppFactory`. `add-slice` dit comment protéger une slice.

**Constat**

Ghostline, entrée « no template option, test helper or skill for a protected endpoint » (04/11/2026, feuille de route 2.1) : rien dans `add-slice`, les templates ni `AppFactory` ne couvre un endpoint qui exige une authentification. Après `RequireAdminKey()`, chaque test d'intégration qui postait sur les deux endpoints répondait 401, jusqu'à l'ajout de `AppFactory.AdminApiKey` et d'une extension `CreateAdminClient()` (quatre appels dans trois fichiers). Le test généré d'une commande ne prévoit pas de 401.

**Périmètre**

- `hardslice-command` et `hardslice-query` : `--require <policy>` chaîne `.RequireAuthorization` à l'endpoint dans sa slice, génère le test du 401 à côté de celui du 400, et fait passer les autres tests générés par le client authentifié. Refusé avec `--endpoint none` et `--every` (code 105, rien de créé) : une commande système n'a pas d'endpoint.
- `AppFactory`, dans les deux variantes : une place pour le client authentifié d'une politique, remplie une fois par l'application (forme libre, client (a) de l'arbitrage 3). Une politique absente de cette place fait échouer le test avec un message qui dit où l'ajouter.
- `add-slice` : une section « Protected endpoints » (choisir la politique, groupe ou endpoint comme le dit `HS015.md`, `--require`, client de test). Pas de skill `add-authorization` (arbitrage 3).
- `docs/item-templates.md`, README du paquet de templates, `CHANGELOG.md`.

**Cas vérifiés**

- Commande avec et sans paramètres, et requête, avec `--require` : vérification verte après complétion de référence, sur une application qui a un schéma dans `Shared/Http` et le client de sa politique dans `AppFactory`.
- Politique sans client dans `AppFactory` : le test échoue avec le message attendu.
- `--require` avec `--endpoint none` ou `--every` : code 105, rien de créé.
- Sans l'option : fichiers identiques à ceux d'avant.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-082 : Envoyer une commande à heure fixe, avec reprises, par le service des commandes récurrentes

Statut : terminé le 04/11/2026, arbitrage 4 validé le même jour (option A, pour toute commande sans paramètre). Ferme l'entrée « second background service, still no template nor documentation » de `ghostline/docs/hardslice-friction.md`, l'entrée « RecurringCommandCycles takes a bare AppFactory, with no way to configure the instance it builds » et, pour une commande planifiée, l'entrée « FakeTimeProvider does not say which timers wait on it », ainsi que la tâche « arbitrer et livrer un service hébergé non périodique (heure quotidienne, reprises) ». `Shared/Messaging/RecurringCommand.cs`, dans les deux variantes : `AddRecurringCommand<TCommand, TResponse>(section, interval)` reste, et une surcharge prend un `RecurringSchedule` : `RecurringSchedule.Every(interval)`, `RecurringSchedule.DailyAt(new TimeOnly(4, 30), "America/Toronto")` (fuseau IANA, ou `UTC`) et `.WithRetries(delay, count)`. La contrainte devient `TCommand : ICommand<TResponse>, new()` : une commande système ou une commande que son endpoint envoie aussi. Les clés `Interval`, `DailyAt`, `TimeZone`, `RetryDelay` et `Retries` de la section remplacent les valeurs du code, validées au démarrage (exactement un de `Interval` et `DailyAt`, un fuseau que la machine connaît, des reprises positives avec un délai). Le service ne repose plus sur un `PeriodicTimer` : il fixe ses instants depuis le démarrage de l'hôte (`StartAsync`), attend chacun par `Task.Delay(due - now, timeProvider)`, et un instant déjà passé part aussitôt, l'horaire reprenant de là. Une heure locale qu'un changement d'heure saute avance de la durée du changement (02:30 devient 03:30 à Toronto le 14/03/2100), une heure répétée ne part qu'une fois, à son premier instant. La reprise k part k délais après l'instant du cycle en échec, une reprise réussie arrête les reprises, puis vient l'instant de l'horaire qui suit la dernière. Le journal dit « retry 1 of 3 is sent in 01:00:00 », puis « the next one is sent in 21:00:00 ». Le service prévient une interface interne `IRecurringCommandMonitor<TCommand, TResponse>` de chaque instant attendu et de chaque issue, que l'application n'enregistre jamais et que les tests enregistrent. `RecurringCommandCycles` s'en sert : `RunNextAsync()` attend que le service attende, avance l'horloge à cet instant (intervalle, heure du jour ou reprise) et rend la réponse ou l'exception du cycle, `NextDueAsync()` donne l'instant sans avancer, `FailNext(count)` fait échouer les cycles suivants avant le pipeline (`FailedCycleException`), et un second argument facultatif `Action<IWebHostBuilder>` configure l'instance qui fait les cycles, avant son horloge. `hardslice-command` prend `--daily-at <hh:mm>`, `--time-zone <id>` (`UTC` par défaut) et `--retry <délai>x<nombre>` (délai `[d.]hh:mm:ss` sous 49 jours, nombre de 1 à 99), aussi avec `--every`. `--daily-at` implique `--endpoint none` et `--parameters none` comme `--every`. Refus (code 105, rien de créé) : une heure qui n'est pas `hh:mm`, un fuseau qui n'est pas un identifiant IANA (un nom Windows compris), des reprises invalides, `--every` avec `--daily-at`, `--daily-at` avec `--parameters id` ou `--endpoint http`, `--time-zone` sans `--daily-at`, `--retry` sans horaire, et `--response none` ou `--require` avec `--daily-at`. Le template imprime par exemple `.AddRecurringCommand<ImportNightlyScheduleCommand, Guid>("Schedule:ImportNightlySchedule", RecurringSchedule.DailyAt(new TimeOnly(4, 30), "America/Toronto").WithRetries(TimeSpan.Parse("01:00:00", CultureInfo.InvariantCulture), 3))`, et génère `Runs_a_cycle_every_day_at_its_local_time` (deux jours, heure locale vérifiée par `NextDueAsync`) et, avec `--retry`, `Sends_a_failed_cycle_again_at_each_retry_then_waits_for_its_next_instant`, vert dès la génération. Sans les nouvelles options, les fichiers et les lignes imprimées sont identiques à ceux du template de HEAD sur 27 combinaisons d'options, seuls trois messages de refus nommant désormais `--daily-at`. `AGENTS.md` (puce « Background work », étape 2, carte et règle d'or 1, toujours 142 et 149 lignes), `add-slice` (l'option, la commande avec endpoint planifiée en une ligne, `NextDueAsync`, `FailNext` et la configuration de l'instance), `docs/item-templates.md`, les fiches HS004 et HS010, le README racine, celui du paquet de templates et `CHANGELOG.md` suivent. Tests qui échouaient avant : dans `RecurringCommandTests`, l'envoi quotidien à 04:30 de Toronto sur deux nuits, les changements d'heure de mars et novembre 2100, trois reprises puis la nuit suivante et leurs journaux, une reprise réussie qui arrête les reprises, une commande ordinaire planifiée, la configuration de l'heure, du fuseau et des reprises, et les horaires refusés au démarrage. Dans `TemplatePackageTests`, `Command_item_template_accepts_a_daily_time_a_time_zone_and_retries_it_can_write`, `Command_item_template_generates_a_daily_command_with_retries_and_refuses_the_options_it_contradicts`, `Recurring_commands_follow_a_daily_schedule_with_retries_and_their_cycles_configure_their_instance` et `Agent_guidance_says_how_to_schedule_a_command_every_day_with_retries`, plus le compte des refus et des enregistrements imprimés. Dans `scripts/test-template.sh`, la sonde `probe_scheduled_commands`, dans les deux variantes : les treize refus (code 105, rien de créé), trois commandes planifiées (quotidienne à Toronto avec trois reprises, intervalle avec deux reprises et un DTO, quotidienne en UTC sans `--time-zone`), et une commande avec endpoint et `--parameters none` planifiée par une ligne de son module, envoyée par son endpoint et par l'horaire, HS004 inchangé, dont un test configure l'instance des cycles par `UseSetting`. La vérification échoue sur les seuls tests `TODO(hardslice):`, puis passe après la complétion de référence (`complete_scheduled_command` de `scripts/item-completion.sh`). Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build`, et les sondes `probe_recurring_commands` et `probe_scheduled_commands` lancées seules sur des solutions générées depuis les paquets locaux, avec l'exemple (`Bookings`) et sans (`Rooms`). Les paquets ne sont pas reconstruits : PB-088 les revalide. Contournement que Ghostline peut retirer : `ScheduleImporter`, `NightlyImport` pour le calcul de la nuit suivante, l'interrupteur `Schedule:ImporterEnabled` et sa ligne d'`AppFactory`, et `WaitingClock`, une fois `RecurringCommand.cs` et `RecurringCommandCycles.cs` repris du template. `ScheduleModule` enregistre `.AddRecurringCommand<ImportScheduleCommand, ImportedScheduleDto>("Schedule:ImportSchedule", RecurringSchedule.DailyAt(new TimeOnly(4, 30), "America/Toronto").WithRetries(TimeSpan.FromHours(1), 3))` après son handler, `ImportSchedule` garde son endpoint d'administration, `Schedule:ImportAt`, `RetryAfter` et `RetriesPerNight` deviennent `Schedule:ImportSchedule:DailyAt`, `RetryDelay` et `Retries`, et `ScheduleImporterTests` se réécrit avec `RecurringCommandCycles` (`NextDueAsync`, `FailNext`). Le paramètre `configure` ajouté par Ghostline à `RecurringCommandCycles` existe dans le template, `RealtimeCollectorTests` le garde tel quel. L'import au démarrage quand aucune version ne couvre le jour reste à PB-083.

**Résultat observable**

`dotnet new hardslice-command --module Schedule --name ImportNightlySchedule --daily-at 04:30 --time-zone America/Toronto --retry 01:00:00x3` génère une commande système sans paramètre, son enregistrement dans le module et un test d'intégration qui fait passer deux nuits et trois reprises sans attente réelle. Une commande existante sans paramètre, comme `ImportSchedule`, s'enregistre sur le même horaire en une ligne et garde son endpoint. `ScheduleImporter` et `WaitingClock` de Ghostline n'ont plus de raison d'être.

**Constat**

Ghostline, entrées « second background service, still no template nor documentation », « FakeTimeProvider does not say which timers wait on it » et « RecurringCommandCycles takes a bare AppFactory » (04/11/2026, feuille de route 2.2) :

- `ScheduleImporter` importe le GTFS chaque nuit à 04:30, heure d'Ottawa, et réessaie une heure plus tard après un échec. Il a été écrit à la main en recopiant `RealtimeCollector` presque ligne pour ligne (garde de l'interrupteur, scope et `Send`, exception journalisée, annulation à l'arrêt, interrupteur dans `AppFactory`). Seul le déclencheur diffère : un instant suivant calculé et `Task.Delay(delay, TimeProvider, token)`. `AddRecurringCommand` (PB-068) ne couvre qu'un intervalle fixe, et seulement une commande système, alors que `ImportSchedule` est aussi envoyée par son endpoint d'administration.
- Ses tests attendent que l'importeur attende, par `WaitingClock`, une sous-classe de `FakeTimeProvider` d'environ 85 lignes : avancer l'horloge à l'aveugle croise la création de sa minuterie.
- `RecurringCommandCycles` n'accepte qu'un `AppFactory`, scellé, et ne peut donc pas tester une commande qui lit un service HTTP simulé ou un réglage. Ghostline lui a ajouté un paramètre `configure`, dans un fichier venu du template.

**Périmètre**

- `Shared/Messaging/RecurringCommand.cs`, dans les deux variantes : un horaire quotidien (heure locale, fuseau IANA, instant suivant calculé depuis le `TimeProvider` du conteneur, changement d'heure défini : une heure qui n'existe pas passe à la suivante, une heure qui se répète ne compte qu'une fois) et des reprises après un cycle en échec (délai, nombre), aussi pour l'intervalle fixe. Forme exacte libre. Réglages remplaçables par la configuration de la section, comme `Interval`.
- Commande envoyée : toute commande sans paramètre (`new()`), système ou non (arbitrage 4). Une commande système reste la forme d'une commande que seule l'application envoie (PB-067).
- `hardslice-command` : `--daily-at <hh:mm>`, `--time-zone <id>` et `--retry <délai>x<nombre>` (noms libres), qui impliquent `--endpoint none` et `--parameters none` comme `--every`. Refus (code 105, rien de créé) : `--every` avec `--daily-at`, `--time-zone` sans `--daily-at`, une heure, un fuseau ou des reprises invalides.
- `RecurringCommandCycles` : avance l'horloge jusqu'à l'instant dû suivant, quel que soit l'horaire, rend la réponse ou l'exception de chaque reprise, et accepte une configuration de l'instance qu'il construit.
- `AGENTS.md` (puce « Background work », sous 150 lignes), `add-slice`, `docs/item-templates.md`, README du paquet de templates, `CHANGELOG.md`.

**Cas vérifiés**

- `--daily-at 04:30 --time-zone America/Toronto` : un cycle à chaque 04:30 locale sur deux nuits, puis sur la nuit d'un changement d'heure, sans attente réelle.
- Un cycle en échec avec `--retry 01:00:00x3` : trois reprises à une heure d'intervalle, puis la nuit suivante. Une reprise réussie arrête les reprises.
- Une commande avec endpoint enregistrée sur l'horaire : envoyée par l'horaire et par son endpoint, HS004 inchangé.
- Un test qui configure l'instance (client HTTP simulé, réglage) avec `RecurringCommandCycles`.
- Combinaisons refusées : code 105, rien de créé. Sans les nouvelles options : fichiers identiques à ceux d'avant.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application et des templates d'éléments de scripts/test-template.sh, dans les deux variantes
```

### PB-083 : Donner une condition de démarrage à une commande planifiée

Statut : terminé le 04/11/2026, arbitrage 5 validé le même jour (condition B). Ferme, pour la condition, l'entrée « a background service that must read before it sends its command has no sanctioned path » de `ghostline/docs/hardslice-friction.md` (la règle reste à PB-084), et les entrées « AddRecurringCommand has no start condition, so a missing key fails every cycle » et « AppFactory also removes the hosted services that only check the configuration at start ». `Shared/Messaging/RecurringCommand.cs`, dans les deux variantes : une condition est un `IRecurringCommandCondition<TCommand>`, nommé `<Slice>Condition`, dans le dossier de la slice, que le module enregistre après le handler par `.AddScoped<IRecurringCommandCondition<TCommand>, <Slice>Condition>()`. Avant chaque envoi, reprises comprises, le service résout les conditions de la commande dans un scope à elles, distinct de celui de la commande, et appelle `CheckAsync(RecurringCycle cycle, CancellationToken)` : `null` envoie la commande, une raison la retient. `RecurringCycle(Due, AtStart, Retry)` dit l'instant du cycle, si c'est l'envoi au démarrage ou l'une de ses reprises, et le numéro de la reprise, pour qu'une condition ne vise que l'envoi au démarrage. Un cycle retenu n'envoie rien, n'est pas repris, et l'horaire continue. La raison est journalisée une fois en `Information` (« CollectRealtimeFeedsCommand is not sent: NextRip:ApiKey is not set »), de nouveau quand elle change, et « is sent again: its conditions hold » au premier envoi qui suit. Une condition qui lève fait échouer le cycle comme la commande, avec ses reprises. `RecurringSchedule.AlsoAtStart()`, ou la clé `AtStart` de la section, envoie aussi la commande au démarrage de l'hôte, cycle soumis aux mêmes conditions et aux mêmes reprises, puis l'horaire reprend à son premier instant. `IRecurringCommandMonitor` apprend `Held(reason)`, et `RecurringCommandCycles.RunNextAsync()` lève `HeldCycleException`, dont le message est la raison, pour un cycle retenu. `ProgramTests` vérifie aussi l'enregistrement des conditions, par leur contrat. `AppFactory`, dans les deux variantes, journalise avant le démarrage de l'hôte une ligne `Information` par service hébergé de l'application qu'il retire : « AppFactory removed the hosted service MissingAdminKeyWarning of the application: a test that needs it calls KeepHostedService<MissingAdminKeyWarning>() on its AppFactory ». `GenericWebHostService`, qu'ASP.NET Core enregistre de nouveau après les services de test, n'est pas journalisé. `AGENTS.md` (puce « Background work » et ligne des tests d'intégration de la carte, toujours 142 et 149 lignes), `add-slice` (la condition, le cycle reçu, l'envoi au démarrage, la vérification d'un réglage dont la commande a besoin par une condition plutôt que par un service hébergé ou `ValidateOnStart`, `HeldCycleException`), `docs/item-templates.md` (aucune option ne génère la condition) et `CHANGELOG.md` suivent. Tests qui échouaient avant : dans `RecurringCommandTests`, la commande retenue sur trois cycles avec une seule ligne de journal et l'hôte qui continue, puis envoyée au cycle suivant, la raison journalisée de nouveau quand elle change, le scope propre des conditions, une condition qui lève et sa reprise, l'envoi au démarrage selon une condition qui ne vise que lui, le cycle reçu par la reprise de l'envoi au démarrage, et la clé `AtStart`. Dans `TemplatePackageTests`, `Recurring_commands_check_their_conditions_before_each_send_and_AppFactory_logs_the_hosted_services_it_removes` et `Agent_guidance_says_how_a_job_decides_whether_to_run`. Dans `scripts/test-template.sh`, dans les deux variantes : `probe_integration_isolation` capture les journaux de ses tests et y trouve la ligne du service retiré, absente quand le test le garde, et la nouvelle sonde `probe_recurring_condition` génère une commande récurrente, lui ajoute une condition qui lit un réglage dans le dossier de sa slice, vérifie que `ProgramTests` la nomme tant que le module ne l'enregistre pas, puis passe `check.sh` avec ses tests : des cycles retenus avec leur raison sans le réglage, et l'envoi au démarrage par la clé `AtStart` de la section. Les tests d'intégration du modèle ne peuvent pas porter ces cas eux-mêmes : un service ajouté par `WithWebHostBuilder` passe après le retrait d'`AppFactory`, d'où les sondes sur une solution générée. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1304 tests verts), et lancées seules sur des solutions générées depuis les paquets locaux, avec l'exemple (`Bookings`) et sans (`Rooms`), `probe_integration_isolation` et `probe_recurring_condition`, plus `probe_scheduled_commands` avec l'exemple, pour la boucle du service réécrite autour de `RecurringCycle`. Les paquets ne sont pas reconstruits : PB-088 les revalide. Contournement que Ghostline peut retirer, une fois `RecurringCommand.cs`, `RecurringCommandCycles.cs`, `AppFactory.cs` et `ProgramTests.cs` repris du template : l'erreur de chaque cycle sans clé de `CollectRealtimeFeeds` et son test `Fails_each_cycle_without_a_key_and_leaves_the_API_running`, remplacés par `CollectRealtimeFeedsCondition` (« NextRip:ApiKey is not set ») enregistré dans `RealtimeModule` et un test qui attend `HeldCycleException`, et l'import au démarrage de `ScheduleImporter`, remplacé par `.AlsoAtStart()` sur l'horaire de `ImportScheduleCommand` et `ImportScheduleCondition`, qui lit `AppDbContext` en `AsNoTracking()` avec `ScheduleVersion.InForceOn` et ne retient que le cycle `AtStart` quand une version couvre le jour d'Ottawa. `MissingAdminKeyWarning`, qui vérifie la clé d'une politique et non le réglage d'une commande, reste un service hébergé gardé par `KeepHostedService` dans son test, et la ligne d'`AppFactory` dit maintenant pourquoi il manque aux autres.

**Résultat observable**

Une commande planifiée peut porter une condition, évaluée dans un scope à elle avant un envoi. Sans la clé NextRip, `CollectRealtimeFeeds` n'est pas envoyée et une seule ligne de journal dit pourquoi. L'import au démarrage de Ghostline n'a lieu que si aucune version ne couvre le jour. `AGENTS.md` dit comment un job décide de s'exécuter, et `AppFactory` journalise chaque service hébergé qu'il retire.

**Constat**

- Entrée « a background service that must read before it sends its command has no sanctioned path » (04/11/2026, feuille de route 2.2) : au démarrage, `ScheduleImporter` n'importe que si aucune version ne couvre le jour courant d'Ottawa. Les chemins permis ne conviennent pas : une seconde requête dans la slice est interdite (HS004), une slice de requête à elle ne peut pas servir depuis `ImportSchedule` (HS016), et un paramètre `UnlessCovered` demanderait un validateur sans rien à valider (HS013) et mêlerait le minuteur à la commande HTTP. Le service lit `AppDbContext` dans son scope, en `AsNoTracking()`.
- Entrée « AddRecurringCommand has no start condition, so a missing key fails every cycle » : `RealtimeCollector` vérifiait `NextRip:ApiKey` une fois au démarrage. Avec `AddRecurringCommand`, chaque cycle lève la même exception du handler, journalisée en erreur toutes les 30 secondes avec sa pile. `ValidateOnStart` arrêterait toute l'API.
- Entrée « AppFactory also removes the hosted services that only check the configuration at start » : `AppFactory` retire `MissingAdminKeyWarning`, un `IHostedService` qui ne fait que journaliser un réglage manquant, et rien dans l'échec du test ni dans ses journaux ne le dit.

**Périmètre**

- Service générique de `Shared/Messaging`, dans les deux variantes : une condition facultative (forme libre), évaluée dans un scope à elle avant chaque envoi, qui retient la commande et journalise pourquoi une fois, puis de nouveau quand la raison change. Un envoi facultatif au démarrage, soumis à la même condition.
- La condition lit des options, ou la base par `AppDbContext` sans suivi, dans le dossier de la slice. `AGENTS.md` (puce « Background work », sous 150 lignes) et `add-slice` le disent, avec la vérification d'un réglage au démarrage par une condition plutôt que par un service hébergé ou `ValidateOnStart`.
- `AppFactory`, dans les deux variantes : une ligne `Information` par service hébergé retiré, qui nomme `KeepHostedService<T>()`.
- `docs/item-templates.md` si `hardslice-command` imprime la condition, `CHANGELOG.md`.

**Cas vérifiés**

- Condition fausse : aucune commande envoyée, une seule ligne de journal sur plusieurs cycles, l'hôte continue. Condition redevenue vraie : la commande part au cycle suivant.
- Envoi au démarrage : envoyé quand la condition est vraie, pas sinon.
- Un test d'intégration qui retire un service hébergé : la ligne d'`AppFactory` est dans les journaux capturés.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes du template d'application de scripts/test-template.sh, dans les deux variantes
```

### PB-084 : Étendre HS006 aux services hébergés et aux conditions d'une slice

Statut : terminé le 04/11/2026, arbitrage 5 validé le même jour (règle B). Ferme, pour la règle, l'entrée « a background service that must read before it sends its command has no sanctioned path » de `ghostline/docs/hardslice-friction.md`, dont PB-083 a fermé la condition. HS006 examine aussi, dans les espaces de noms de slice, les types qui implémentent `IHostedService` (directement ou par `BackgroundService`, abstraits compris) et ceux qui implémentent `IRecurringCommandCondition<TCommand>`, reconnue par symbole : l'interface de ce nom déclarée dans l'espace de noms et l'assembly du contrat `requestHandler`, soit `Shared/Messaging`, sans nouvelle clé dans `hardslice.json`. Mêmes cas que pour un handler de requête, sur tout leur code (types imbriqués et lambdas compris) : écriture, suivi rallumé ou reconfiguré, `Find`, lecture sans garantie locale. Le message nomme le sujet et sa slice, avec sa propre règle et ses propres corrections : « hosted service 'VisitPurger' of slice 'Bookings/PurgeVisits' writes through 'SaveChangesAsync'. The hosted services of a slice read without tracking and never write. Fix: send a command through IMediator in a scope of its own, and move the write into its handler. » et, pour une condition, « The conditions of a recurring command read without tracking and never write », avec « move the write into the handler of 'PurgeBookingsCommand', the command that the condition lets go ». Une lecture se corrige par « add AsNoTracking() where the query starts, and project to the values it needs ». Le message d'un handler de requête ne change pas. Le titre du descripteur devient « A query handler, or a hosted service or a condition of a slice, tracks or writes ». Les services hébergés de `Shared` (dont `RecurringCommandService`) et ceux de la racine d'un module ne sont pas examinés. HS003 ne change pas. `HS006.md` (titre, règle, raison, diagnostics, mauvais et bon exemples d'un service et d'une condition, correction, contournements interdits, limites), `docs/rules.md`, `docs/design/specifications.md`, README racine et des analyseurs, `CHANGELOG.md`, `AGENTS.md` (puce « Background work », toujours 142 et 149 lignes) et `add-slice` suivent. Tests qui échouaient avant : dans `QueryHandlerTrackingAnalyzerTests`, le `BackgroundService` d'une slice qui écrit (`Add`, `SaveChangesAsync`), lit en suivant et appelle `FindAsync`, dont la lecture en `AsNoTracking()` ne produit rien, un `IHostedService` direct avec `AsTracking`, `QueryTrackingBehavior` et un type imbriqué, une base abstraite, et une condition qui lit sans `AsNoTracking()` puis écrit. Restent verts les cas sanctionnés (condition et service qui lisent en `AsNoTracking()` ou projettent) et les services et conditions de `Shared` et de la racine d'un module, non examinés. Dans `TemplatePackageTests`, `Agent_guidance_says_that_HS006_covers_the_hosted_services_and_conditions_of_a_slice`. Dans `scripts/test-template.sh`, dans les deux variantes, `probe_query_tracking` génère aussi une slice dont le service hébergé écrit et dont la condition lit sans `AsNoTracking()`, et attend les deux diagnostics des deux scripts de vérification. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1310 tests verts), et, lancées seules sur des solutions générées depuis les paquets locaux avec l'exemple (`Bookings`) et sans (`Rooms`), `probe_query_tracking` et `probe_recurring_condition`, dont la condition sanctionnée passe HS006. `scripts/measure-analyzers.sh`, lancé avec un rapport copié hors du dépôt (`docs/performance/analyzers.md` n'est pas réécrit), tient les seuils de A à D sur la médiane : A 4,9 s (+0,5 s), B 5,8 s (+0,1 s), C +5 %, D 5,8 s. Le scénario E s'est arrêté dès son tour d'échauffement sur un test unitaire du modèle étranger à HS006, `RecurringCommandTests.Sends_a_new_command_at_each_interval_and_never_before_the_first_one` (délai de 10 s dépassé, machine chargée) : il avance l'horloge sans attendre que le service ait créé sa minuterie, et une avance qui tombe entre la lecture de l'heure et la création de la minuterie dans `WaitAsync` repousse le premier cycle d'un intervalle. Ce test instable, venu de PB-082 et PB-083, reste à corriger dans un ticket à part. Les paquets ne sont pas reconstruits : PB-088 les revalide. Contournement que Ghostline peut retirer : aucun code. La lecture directe de `ScheduleImporter` en `AsNoTracking()`, que l'entrée tenait pour un contournement sans diagnostic, est maintenant examinée par HS006, comme le sera `ImportScheduleCondition`, qui la remplace avec PB-083 : elle n'écrit pas et lit en `AsNoTracking()`, donc sans diagnostic. `MissingAdminKeyWarning`, dans `Shared/Behaviors`, n'est pas examiné. L'entrée peut passer à « fixed by PB-083 and PB-084 ».

**Résultat observable**

Un service hébergé déclaré dans une slice, ou la condition d'une commande planifiée, qui écrit dans la base, rallume le suivi ou lit une entité sans garantie de non-suivi produit HS006. Une lecture en `AsNoTracking()` ne produit rien.

**Constat**

Ghostline, entrée « a background service that must read before it sends its command has no sanctioned path » (04/11/2026, feuille de route 2.2) : HS003 ne couvre que les endpoints, HS006 que les handlers de requête. Un service hébergé d'une slice peut lire et même écrire la base hors du médiateur, de son pipeline et de sa transaction, sans diagnostic.

**Périmètre**

- HS006 examine aussi, dans les espaces de noms de slice, les types qui implémentent `IHostedService` (directement ou par `BackgroundService`) et les conditions de PB-083, reconnus par symbole. Mêmes cas que pour un handler de requête : écriture, suivi rallumé, lecture qui suit toujours, lecture sans garantie locale. Le message nomme le service ou la condition.
- HS003 ne change pas (arbitrage 5).
- `HS006.md` (titre et règle), `docs/rules.md`, README racine et des analyseurs, `CHANGELOG.md`.

**Cas vérifiés**

- `SaveChangesAsync` ou `Add` dans un `BackgroundService` d'une slice : HS006. Lecture en `AsNoTracking()` : aucun diagnostic.
- Condition qui lit sans `AsNoTracking()` : HS006.
- Service hébergé de `Shared` : non examiné.
- Référence Bookings : diagnostics inchangés. Seuils de `scripts/measure-analyzers.sh` tenus.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/measure-analyzers.sh
sondes des règles de scripts/test-template.sh
```

### PB-085 : Documenter une migration qui convertit des lignes existantes et le mapping de champs privés

Statut : terminé le 04/11/2026, arbitrage 6 validé le même jour (option C). Avancé avant PB-080 par décision du mainteneur, donc avant PB-051. Ferme, avec PB-066, l'entrée « no template nor skill to change the shape of a child entity » de `ghostline/docs/hardslice-friction.md`, et la tâche « documenter une migration qui convertit des lignes existantes et le mapping de champs privés ». `add-aggregate` a deux sections de plus, avant « Never ». « Changing the shape of stored rows » : lire `Up` et `Down` avant d'appliquer la migration, reconnaître une perte (`DropTable`, `DropColumn`, `AlterColumn` de type, `AddColumn` à défaut inventé, avertissement « may result in the loss of data ») et la réécrire en conversion par `migrationBuilder.Sql` (nouvelle table remplie par `INSERT INTO ... SELECT ...`, ou colonne ajoutée nullable, remplie puis rendue obligatoire), garder la forme qu'EF Core a générée pour que l'instantané du modèle reste juste, un `Down` qui reconvertit (une perte voulue se demande à l'utilisateur et se dit en commentaire), un délai de commande allongé pour ce seul passage par `dotnet ef database update --connection "<chaîne>;Command Timeout=600"`, jamais dans la configuration ni le code de l'application, et l'essai dans les deux sens sur une copie des données, avec la forme d'un test d'intégration de la conversion (`IMigrator.MigrateAsync` vers la migration précédente dans une base à lui). « Mapping private fields » : un exemple `Trip` (`Route` est refusé par `hardslice-aggregate`) avec son objet valeur `TripStop`, deux tableaux et un instant dans des champs privés, la vue `Stops` en lecture seule, `PrimitiveCollection<string[]>("_stopIds").HasColumnName("StopIds")`, `Property<DateTimeOffset?>("_plannedAt")` et `Ignore` des vues publiques, puis les règles : nom du champ, colonne nommée comme le domaine, vue jamais faite du tableau lui-même (HS007). Les étapes 6 et 7 et la description de la skill y renvoient, « Never » a deux lignes de plus. `AGENTS.md` y renvoie dans la phrase existante de l'étape 2 de « Changing the database », dans les deux variantes : aucune ligne de plus (142 et 149). `CHANGELOG.md` a sa ligne. Test qui échouait avant : `Agent_guidance_says_how_to_change_the_shape_of_stored_rows_and_to_map_private_fields`, dans les deux variantes. La copie de `.agents/skills/` reste vérifiée par le test du paquet. Dans `scripts/test-template.sh`, la sonde `probe_private_fields`, dans la variante avec l'exemple, applique les trois blocs C# de la section tels que la skill de la solution générée les écrit à un agrégat `Trip` généré par `hardslice-aggregate`, vérifie que la migration stocke chaque champ dans sa colonne (`text[]`, `integer[]`, `timestamp with time zone`) sans vue publique, puis passe `check.sh` avec un test d'intégration qui relit les arrêts d'un trajet enregistré. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1234 tests verts), et lancées seules sur des solutions générées depuis les paquets locaux, `probe_private_fields`, `probe_aggregate_template` et `probe_entity_template` dans la variante avec l'exemple, et les vérifications du kit agents (`check_agent_instructions`, aucune mention de l'exemple) dans les deux variantes. Les paquets ne sont pas reconstruits : PB-080 les revalide. Contournement que Ghostline peut retirer : aucun dans le code. La migration `CompactStopTimes` et le mapping de `TripStopTimes`, écrits à la main, ont déjà la forme que la skill décrit, et le délai de `Command Timeout=600` passe déjà par `--connection` (feuille de route), la forme que la skill retient.

**Résultat observable**

`add-aggregate` dit comment changer la forme d'une table qui a des lignes (migration réécrite en conversion, dans les deux sens, délai de commande, essai sur une copie des données) et comment mapper un champ privé. `AGENTS.md` y renvoie depuis « Changing the database ».

**Constat**

Ghostline, entrée « no template nor skill to change the shape of a child entity » (04/11/2026, feuille de route 2.3) : `StopTime` (une ligne par passage) est devenu `TripStopTimes` (une ligne par course, passages en tableaux). `dotnet ef migrations add` a produit des suppressions et des ajouts de colonnes aux défauts vides, qui perdent toutes les lignes et ne pouvaient pas ajouter la nouvelle clé, avec pour seul avertissement « may result in the loss of data ». `add-aggregate` dit seulement qu'une migration « must create the table of the aggregate and nothing else ». La migration a été réécrite (nouvelle table remplie par `INSERT ... SELECT`, `Down` qui reconvertit), et le `Down` de 3,8 millions de lignes a dépassé le délai de commande par défaut de 30 secondes (`Command Timeout=600` dans la chaîne de connexion). Le mapping de quatre tableaux sur des champs privés (`PrimitiveCollection<int[]>("_stopSequences").HasColumnName(...)`), forme naturelle pour tenir HS007 quand la forme stockée diffère de la forme publique, n'est documenté nulle part.

**Périmètre**

- `add-aggregate`, section « Changing the shape of stored rows » : lire la migration générée avant de l'appliquer, réécrire une perte de données en conversion (`migrationBuilder.Sql`, nouvelle table remplie depuis l'ancienne), un `Down` qui reconvertit, le délai de commande d'une longue conversion, l'essai dans les deux sens sur une copie des données.
- `add-aggregate`, section « Mapping private fields » : `Property` et `PrimitiveCollection` sur un champ privé, avec la vue publique en lecture seule qu'attend HS007.
- `AGENTS.md` : un renvoi dans l'étape 2 de « Changing the database », sous 150 lignes dans les deux variantes. Pas de skill `reshape-entity` ni d'option `--reshape` (arbitrage 6).
- `CHANGELOG.md`.

**Cas vérifiés**

- `TemplatePackageTests` : les deux sections dans `add-aggregate` et le renvoi dans `AGENTS.md`, dans les deux variantes, copie `.agents/` comprise.
- L'exemple de mapping de champs privés compile et passe la vérification sur une solution générée.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh
```

### PB-086 : Mettre à niveau une solution générée avec `dotnet hardslice upgrade`

Statut : terminé le 04/11/2026, arbitrage 7 validé le même jour avec l'option B : aucune fusion à trois voies, différée en section 9. Ferme l'entrée « no path to bring a generated solution to a newer template » de `ghostline/docs/hardslice-friction.md`, et en partie l'entrée « AGENTS.md mixes the text of the template and the text of the application » : le diff d'`AGENTS.md` est listé, les marqueurs ou la fusion restent différés. `dotnet hardslice upgrade` (`UpgradeCommand`) refuse une solution hors d'un dépôt git, et un arbre qui a des changements autres que `.config/dotnet-tools.json`, que la mise à jour de l'outil change d'abord (code 1, rien d'écrit, chemins relatifs à la racine de la solution, même dans un dossier du dépôt). Il déduit la variante de `src/<App>/Features/Bookings/` ou `src/<App>.Domain/Bookings/`, sauf `--sample` ou `--no-sample`, installe `HardSlice.Templates@<version de l'outil>` dans une ruche à lui depuis la racine de la solution (les `nuget.config` de la solution choisissent la source, vérifié sur la source locale de Ghostline), puis génère `hardslice-api` sous le nom de la solution dans un dossier temporaire supprimé à la fin. Il réécrit les fichiers que le template possède (`ProtectedFiles` et `docs/rules/`), ajoute les fichiers absents, et liste sans les toucher les fichiers de l'application qui diffèrent, chacun avec son diff unifié (`UnifiedDiff`, trois lignes de contexte, `-` côté solution, `+` côté template). Deux listes de plus, trouvées en essayant la commande sur un clone de Ghostline et sur le template de PB-074 : un fichier de la solution qui porte le nom d'un fichier ajouté dans un autre dossier (« may have moved », le déplacement de `Shared/Behaviors` vers `Shared/Http` de PB-079, dont l'ancienne copie casserait le build), et un fichier HardSlice d'un dossier du template que la génération n'a plus. Un fichier qui ne diffère que par ses fins de ligne, ou un projet qui ne diffère que par son `UserSecretsId`, tiré au sort par `dotnet new` à chaque génération, n'est pas listé. Codes de sortie : 0 rien à fusionner, 1 échec, 2 ligne de commande, 3 fichiers listés. Le `Fix:` des erreurs de PB-076 nomme la commande, `getting-started.md` a une section « Upgrading a generated solution », `AGENTS.md` (même nombre de lignes) dit qu'un agent ne la lance jamais, `agent-loop.md`, `README.md`, README de l'outil et `CHANGELOG.md` suivent. Tests : `UpgradeCommandTests` (dépôt git réel, génération simulée, les cas vérifiés ci-dessous, sous-dossier d'un dépôt, déplacement, `UserSecretsId`, classification sur le contenu réel du template, commandes de `dotnet new`), `UnifiedDiffTests`, `CliTests`, `CheckCommandTests` mis à jour. Dans `scripts/test-template.sh`, `probe_upgrade`, dans les deux variantes (`Legacy`, `LegacySample`), packe le template du commit `a1d50f4` (PB-074) sous la même version, génère la solution, lui ajoute un module et une slice de commande par les templates d'éléments de ce build, complète `AGENTS.md`, change `scripts/check.sh` à la main, puis vérifie le refus d'un arbre modifié, que chaque fichier protégé et chaque fiche est celui du template courant (14 réécrits, 6 ajoutés, 5 déplacements listés), qu'`AGENTS.md` est laissé avec son diff, que la solution fusionnée comme le disent les listes passe le check complet, et qu'une seconde mise à niveau ne réécrit ni n'ajoute rien. Elle a besoin de l'historique : `fetch-depth: 0` pour le job template de `ci.yml` et `release.yml`. Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1340 tests verts), `probe_upgrade` dans les deux variantes et `probe_hardslice_files`, lancées seules sur des solutions générées depuis les paquets locaux. Essai sur un clone de Ghostline (paquets de PB-080) : code 3, 8 fichiers réécrits, 6 ajoutés, 4 déplacements de `Shared/Behaviors` vers `Shared/Http`, 6 fichiers à fusionner dont `AGENTS.md`, `Program.cs` et `AppFactory.cs`. Contournement que Ghostline peut retirer : la comparaison à la main avec une génération neuve (diff d'une quarantaine de fichiers, script qui remet les cinq parties de Ghostline dans `AGENTS.md`) : sa mise à niveau de PB-088 passe par `dotnet hardslice upgrade`, puis la fusion des fichiers listés.

**Résultat observable**

Dans une solution générée, après la mise à jour de l'outil local, `dotnet hardslice upgrade` réécrit les fichiers que le template possède depuis une génération à la version de l'outil, ajoute les fichiers nouveaux du template, et liste avec leur diff les fichiers que l'application possède et qui diffèrent de la nouvelle génération, à fusionner à la main ou par l'agent. `dotnet hardslice check` passe ensuite, ou ne s'arrête que sur ce qui reste à fusionner.

**Constat**

Ghostline, entrées « no path to bring a generated solution to a newer template » et « AGENTS.md mixes the text of the template and the text of the application » (04/11/2026) : une génération neuve diffère de Ghostline sur une quarantaine de fichiers, la plupart protégés (`.claude/`, `.agents/`, `hardslice.json`, `Directory.Build.targets`, tests d'architecture), mêlés à des fichiers que l'application a changés (`AGENTS.md`, `Program.cs`, `AppFactory.cs`, projets). Rien ne dit lequel prendre tel quel ni lequel fusionner, et l'agent ne peut pas toucher aux fichiers protégés. Ramener `AGENTS.md` au template a demandé un diff mot à mot du fichier entier, puis de remettre à la main ce que Ghostline avait écrit à cinq endroits. L'adoption (incrément 6) ne couvre que les solutions qui n'ont jamais utilisé HardSlice.

**Périmètre**

- `dotnet hardslice upgrade` lit le nom de la solution et sa variante (`--no-sample`, passée ou déduite), et génère le template à la version de l'outil dans un dossier temporaire et une ruche de templates isolée. Aucune génération de la version de départ n'est restaurée.
- Fichiers que le template possède (liste de l'outil, à partir de `ProtectedFiles` : fichiers protégés, fiches des règles, skills, hooks, scripts, tests d'architecture) : réécrits depuis la nouvelle génération. Fichier nouveau du template : ajouté. Fichiers que l'application possède et qui diffèrent de la nouvelle génération : laissés tels quels et listés avec leur diff, sans distinguer un changement de l'application d'un changement du template.
- Sortie : les fichiers réécrits, ajoutés et à fusionner, et des codes de sortie documentés comme ceux de `check` (PB-055), dont un pour « reste à fusionner ».
- Refus sur un arbre git qui a des changements, pour que le diff de la mise à niveau se relise seul. La commande écrit des fichiers protégés : elle est lancée par un mainteneur, et le job `protected-files` de la CI générée garde le libellé `hardslice-approved`.
- Le `Fix:` des erreurs de PB-076 et la section « When check stops on a HardSlice file » de `docs/getting-started.md` nomment la commande. README de `HardSlice.Tool`, `CHANGELOG.md`.
- Hors périmètre : la fusion à trois voies des fichiers que l'application a changés (section 9).

**Cas vérifiés**

- Solution générée à une version antérieure, avec un module, une slice et un `AGENTS.md` complété par l'application : fichiers du template réécrits, fichiers nouveaux ajoutés, `AGENTS.md` listé avec son diff et laissé tel quel.
- Fichier protégé changé à la main dans la solution : réécrit, et listé comme tel.
- Arbre git avec des changements : refus, rien d'écrit.
- Les deux variantes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sonde de mise à niveau de scripts/test-template.sh, depuis une solution générée par une version antérieure du template
```

### PB-087 : Dire que le 409 d'un index unique ne couvre que les créations, et générer un jeton de concurrence à chaque agrégat

Statut : terminé le 04/11/2026, arbitrage 8 validé le même jour (option B). Reprend la tâche « Dire que le 409 d'un index unique ne couvre que les créations, et protéger une modification concurrente d'un agrégat » et l'entrée « the 409 on a unique violation does not cover a command that merges into existing aggregates » de `ghostline/docs/hardslice-friction.md`. `hardslice-aggregate` génère `builder.Property<uint>("Version").IsRowVersion();` dans `<Aggregate>Configuration.cs`, avec le commentaire de ce qu'il protège. Le domaine n'en sait rien. La migration de l'agrégat liste `xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)` dans son `CreateTable`, que Npgsql n'écrit pas : l'instantané du modèle enregistre le jeton, aucune colonne n'est créée. Entités enfants, vérifié sur une solution générée : sans rien de plus, une suppression concurrente du même enfant échoue déjà (le second `DELETE` ne touche aucune ligne), mais deux ajouts concurrents d'un enfant, ou deux modifications du même enfant, valident tous les deux sans erreur, et deux ajouts cassent même une règle de la racine (au plus un enfant). Choix : la racine toujours modifiée avec ses enfants, sans rien demander au domaine ni au handler. `AppDbContext` surcharge `SaveChanges` et `SaveChangesAsync` : avant d'enregistrer, chaque racine suivie, inchangée et munie d'un jeton de concurrence, dont un enfant tenu dans sa collection (clé étrangère avec navigation de la racine vers l'enfant) est ajouté, modifié ou supprimé, passe en `Modified`. EF Core met alors à jour sa ligne en vérifiant son `xmin`, et la seconde commande répond 409 par `TransactionBehavior`. Les enfants `--link id` et ceux écrits en masse, sans navigation de la racine, la laissent telle quelle. Les racines sans jeton, comme `ObservedTrip`, ne changent pas. Limite trouvée en route : EF Core n'envoie aucun `UPDATE` pour une ligne sans colonne à écrire, donc une racine dont tout l'état tient dans ses enfants ne serait pas vérifiée. `AppDbContext` refuse alors l'enregistrement par une `InvalidOperationException` qui donne la correction (« The children of the aggregate <Aggregate> changed, but its mapping has no column besides its key and its concurrency token […] Map a state of the root in its configuration, as the add-aggregate skill says. ») au lieu de perdre une écriture. `AGENTS.md` (puce du handler de commande, 142 et 149 lignes), `add-slice` (la phrase « the index and the 409 cover the others » remplacée par un point qui distingue les trois cas, avec le test d'une modification concurrente), `add-aggregate` (étapes 6 et 7, section « Concurrent changes », description et « Never »), `docs/item-templates.md`, README du paquet de templates et `CHANGELOG.md` suivent. Tests : dans `TemplatePackageTests`, `Aggregates_get_a_concurrency_token_and_the_agent_kit_tells_the_three_concurrent_cases_apart` (copie `.agents/` comprise par le test du paquet). Dans `scripts/test-template.sh`, `probe_aggregate_template` vérifie la ligne du jeton, son absence du domaine, la migration et l'instantané, et la nouvelle `probe_aggregate_concurrency`, dans les deux variantes (`Bookings`, `Rooms`), génère `Inventory` et son enfant `InventoryItem`, puis `Shelf` et `ShelfSlot` sans état, et lance un test d'intégration de la solution générée : deux commandes concurrentes qui changent la racine, ajoutent un enfant ou changent seulement un enfant, une seule valide et l'autre reçoit une `ConflictException` (409), `Shelf` est refusée avec sa correction, et aucune colonne `xmin` ni `Version` n'existe. La création concurrente sous une clé unique reste couverte par `TransactionBehaviorTests` (PB-069 inchangé). Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1311 tests verts), et, lancées seules sur des solutions générées depuis les paquets locaux, `probe_aggregate_template`, `probe_entity_template` et `probe_aggregate_concurrency` avec l'exemple et sans. Sur la machine chargée, les tests unitaires de `RecurringCommandTests` (le test instable déjà relevé par PB-084, et `Logs_a_failed_cycle_and_runs_the_next_one_without_stopping_the_host`) ont dépassé leur délai de 10 s pendant le check : ils ont été ignorés dans les solutions de travail seulement, le modèle n'est pas touché. Ce ticket à part reste à ouvrir. Contournement que Ghostline peut retirer : aucun, son verrou reste la forme d'une fusion qui ne doit jamais échouer. Un jeton sur `ObservedTrip` lui reste possible, au choix de l'application, et couvrirait alors aussi ses enfants tenus dans sa collection.

**Résultat observable**

`dotnet new hardslice-aggregate` génère un mapping avec un jeton de concurrence sur `xmin`, comme celui de `Booking`, que la migration de l'agrégat enregistre. Quand deux commandes modifient en même temps le même agrégat généré, la seconde répond 409 au lieu d'écraser la première. `AGENTS.md`, `add-slice` et `add-aggregate` distinguent trois cas : une création sous une clé unique (l'index et son 409), une modification concurrente (le jeton et son 409, l'appel ou le cycle suivant reprend), et une fusion qui ne doit jamais échouer (le verrou de transaction).

**Constat**

Ghostline, entrée du 04/11/2026 : `CollectRealtimeFeeds` trouve un `ObservedTrip` déjà stocké et l'enrichit (`ObservedTrip.See`). Deux collectes concurrentes, depuis deux instances de l'application, ajoutent chacune la même observation à leur copie, et le dernier commit écrase les compteurs de l'autre sans erreur : `ObservedTrip` n'a pas de jeton de concurrence, et l'index de `TripObservations` n'est pas unique. `add-slice` dit pourtant, après le verrou d'un handler qui fusionne, que « the index and the 409 cover the others ». Seul `Booking` a un jeton (`Property<uint>("Version").IsRowVersion()`), et `TransactionBehavior` traduit déjà `DbUpdateConcurrencyException` en 409. `hardslice-aggregate` n'en génère pas et `add-aggregate` n'en parle pas. Ghostline garde son verrou (décision du mainteneur du 04/11/2026).

**Périmètre**

- `hardslice-aggregate` : la propriété fantôme `Version` sur `xmin` (`IsRowVersion()`) dans `<Aggregate>Configuration.cs`, avec un commentaire qui dit ce qu'elle protège, comme celui de `BookingConfiguration`. La migration que l'agent ajoute l'enregistre dans l'instantané du modèle, sans SQL (Npgsql n'en écrit pas pour `xmin`, comme `AddBookingConcurrencyToken`). Le domaine n'en sait rien.
- Entités enfants (`hardslice-entity`) : une commande qui ne change qu'un enfant ne met pas à jour la ligne de la racine, dont EF Core ne vérifie alors pas le `xmin`. Le ticket le vérifie, puis choisit et documente dans `add-aggregate` comment couvrir ce cas (jeton sur l'enfant, ou racine toujours modifiée avec ses enfants), avec le test qui le prouve.
- `AGENTS.md` (puce du handler de commande, sous 150 lignes dans les deux variantes), `add-slice` (la phrase « the index and the 409 cover the others » remplacée par les trois cas), `add-aggregate` (le jeton généré, ce qu'il couvre, le 409 qu'il produit).
- `docs/item-templates.md`, README du paquet de templates si la liste de ce que génère `hardslice-aggregate` y figure, `CHANGELOG.md`.

**Cas vérifiés**

- Agrégat généré, dans les deux variantes : deux modifications concurrentes du même agrégat, la seconde répond 409 (sonde de `scripts/test-template.sh` avec un test d'intégration de la solution générée).
- Migration de l'agrégat généré : le jeton est dans l'instantané du modèle, aucune colonne créée, `MigrationsTests` vert.
- Création concurrente sous une clé unique : toujours 409 par l'index (PB-069 inchangé).
- Modification concurrente d'un enfant seul : le comportement choisi est prouvé par un test.
- `TemplatePackageTests` : les trois cas dans `AGENTS.md` et `add-slice`, le jeton dans `add-aggregate`, copie `.agents/` comprise.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
sondes des templates d'éléments de scripts/test-template.sh, dans les deux variantes
```

Contournement que Ghostline peut retirer : aucun, son verrou reste la forme d'une fusion qui ne doit jamais échouer. Un jeton sur `ObservedTrip` lui reste possible, au choix de l'application.

### PB-088 : Revalider les paquets après PB-081 à PB-087, pour la mise à niveau de Ghostline

Statut : terminé le 04/11/2026. Reconstruction sous la même version, `0.3.0-preview.1` : rien n'est publié, et le numéro ne compte pas tant que rien ne l'est (décision du mainteneur du 04/11/2026). `CHANGELOG.md` dit déjà ce que livrent PB-081 à PB-087 : chaque ticket y avait écrit sa ligne, rien n'y manque. Le README racine et celui de l'outil suivaient déjà PB-081 à PB-087, et celui du paquet de templates nommait `--require`, `--daily-at`, `--retry` et le jeton sur `xmin`, mais ne disait pas comment une solution passe à une version suivante : une phrase dit maintenant qu'un mainteneur lance `dotnet hardslice upgrade` une fois l'outil mis à jour, qui réécrit les fichiers du template, ajoute ceux qui manquent et liste avec leur diff ceux de l'application à fusionner.

Défaut trouvé par le passage complet de `scripts/test-template.sh` : `RecurringCommandTests.Logs_a_failed_cycle_and_runs_the_next_one_without_stopping_the_host`, un test unitaire que porte chaque solution générée, a fait échouer `check.ps1` dans la sonde de HS017 (« Tick failed: the next one is sent in 00:00:00 » au lieu de `00:00:30`). Le test avançait l'horloge dès que le handler du premier cycle avait tourné, avant que le service journalise le délai jusqu'au cycle suivant. C'est la cause du test instable relevé par PB-084 et PB-087 : cinq tests de la classe avançaient l'horloge sans attendre que le service ait armé sa minuterie, et une avance tombée entre la lecture de l'heure et la création de la minuterie repoussait un cycle d'un intervalle. Ils attendent maintenant l'instant attendu par le service, par le moniteur `Waits` des autres tests de la classe, qui sert aussi `Ping` : le service arme sa minuterie avant de prévenir le moniteur, donc une horloge déplacée ensuite réveille toujours le cycle et ne change aucun journal. Le service ne change pas, et `RecurringCommandCycles`, qui attend déjà le moniteur, non plus. Sous charge (quatre cœurs occupés, six boucles en parallèle), la classe a échoué 3 fois sur 150 passages avant la correction, toujours sur ce test, et 0 fois sur 150 après. Le ticket à part que PB-084 et PB-087 laissaient à ouvrir n'a plus d'objet.

Défaut trouvé à l'essai sur Ghostline : la dernière ligne de `dotnet hardslice upgrade` disait « Upgrade done, 15 files left to merge or to review: 13 HardSlice files rewritten, 6 files added. », un détail après les deux-points qui ne compte pas les 15 fichiers. Elle dit maintenant « Upgrade done: 13 HardSlice files rewritten, 6 files added, 15 files left to merge or to review. », comme la ligne sans rien à fusionner. Tests : la ligne exacte attendue par `UpgradeCommandTests` et ses deux autres cas, et la seconde mise à niveau de `probe_upgrade`.

Passages locaux : `dotnet build --no-restore`, `dotnet test --no-build` (1340 tests verts), paquets reconstruits dans `artifacts/packages` sur ce commit. Le passage local complet de `scripts/test-template.sh`, arrêté à la demande du mainteneur après la variante avec l'exemple (144 vérifications vertes, environ 1 h pour le tout sur ce serveur), est remplacé par la CI de la branche `ci/pb-088`, qui vérifie le scénario complet, chaque groupe vert, avant que `main` soit poussée. `scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages` tourne sur les paquets reconstruits avant ce push.

Essai de `dotnet hardslice upgrade` sur un clone jetable de Ghostline (commit `0bb5ad5`), dans un dossier du bloc-notes de la session, avec le home de `isolate_dotnet_cli_home` et un `NUGET_PACKAGES` à lui, le `nuget.config` de Ghostline servant les paquets de `artifacts/packages`. `dotnet tool restore` puis `dotnet hardslice upgrade` : code 3, solution sans l'exemple.

- Réécrits (13) : `hardslice.json` (dossier `Http` de `Shared`), `tests/Ghostline.ArchitectureTests/HardSliceConfiguration.cs`, les fiches `HS001`, `HS004`, `HS006`, `HS010`, `HS015`, `HS017` et `HS902`, et les skills `add-aggregate` et `add-slice` de `.claude/skills/` et `.agents/skills/`.
- Ajoutés (6) : `BadRequestExceptionHandler.cs`, `DomainExceptionHandler.cs`, `ExplicitOffsetJsonConverter.cs` et `ValidationExceptionHandler.cs` dans `src/Ghostline/Shared/Http/`, `ExceptionHandlersTests.cs` et `ExplicitOffsetJsonConverterTests.cs` dans `tests/Ghostline.Tests/Shared/Http/`.
- Peut-être déplacés (5) : les quatre premiers et `ExplicitOffsetJsonConverterTests.cs` dans les dossiers `Shared/Behaviors`. Ils ne diffèrent des fichiers ajoutés que par leur espace de noms : ils se suppriment.
- À fusionner (10) : `AGENTS.md`, `src/Ghostline/Ghostline.csproj` (commentaire du `UserSecretsId` seulement), `Program.cs`, `appsettings.Development.json` (niveaux de journal de Ghostline, à garder), `Shared/Messaging/RecurringCommand.cs`, `Shared/Persistence/AppDbContext.cs`, `AppFactory.cs`, `ProgramTests.cs`, `RecurringCommandCycles.cs` et `tests/Ghostline.Tests/Shared/Messaging/RecurringCommandTests.cs`. Les copies de Ghostline de `RecurringCommand.cs`, `AppDbContext.cs`, `ProgramTests.cs` et `RecurringCommandTests.cs` sont celles du template de PB-080, sans changement de l'application : elles se reprennent du template telles quelles. Le paramètre `configure` que Ghostline avait ajouté à `RecurringCommandCycles.cs` existe dans le template (PB-082) : il se reprend tel quel aussi.

Fusion d'essai sur le clone, pour vérifier que la liste suffit : les cinq fichiers déplacés supprimés, les cinq fichiers ci-dessus repris du template, `using Ghostline.Shared.Http;` ajouté à `Program.cs`, `AppFactory.cs` repris du template avec la clé de test (`AdminApiKey`, son `UseSetting`) et l'entrée `[AdminKey.Policy]` d'`AuthorizedClients`, et les appels `CreateAdminClient()` des tests remplacés par `CreateAuthorizedClient(AdminKey.Policy)`. `dotnet hardslice check` passe ensuite (166 tests unitaires, 91 d'architecture, 44 d'intégration), sans diagnostic HardSlice, HS006 sur `ScheduleImporter` compris. `AGENTS.md` n'a pas été fusionné dans l'essai : le check ne le lit pas.

Procédure de mise à niveau de Ghostline sur ce commit, par son mainteneur, sur un arbre git propre :

1. Reconstruire les paquets depuis ce commit de HardSlice (`dotnet pack` des trois projets vers `artifacts/packages`, comme le dit `CONTRIBUTING.md`), puis purger les deux caches qui serviraient l'ancienne construction sous la même version : `dotnet nuget locals global-packages --clear` (ou les dossiers `hardslice.analyzers`, `hardslice.tool` et `hardslice.templates` de `~/.nuget/packages/`) et le fichier `hardslice.tool` de `~/.dotnet/toolResolverCache/1/`.
2. Réinstaller le template : `dotnet new install artifacts/packages/HardSlice.Templates.0.3.0-preview.1.nupkg --force`.
3. Dans Ghostline : `dotnet tool restore`, puis `dotnet hardslice upgrade`. Le manifeste ne change pas : la version reste `0.3.0-preview.1`.
4. Fusionner ce que la commande liste, comme dans l'essai ci-dessus : supprimer les cinq fichiers de `Shared/Behaviors`, reprendre du template les cinq fichiers que Ghostline n'a pas changés, ajouter `using Ghostline.Shared.Http;` à `Program.cs`, reporter dans le nouvel `AppFactory.cs` la clé de test et l'entrée `[AdminKey.Policy]` d'`AuthorizedClients` en retirant `CreateAdminClient()` et `AdminClient` (contournement de PB-081), garder les niveaux de journal d'`appsettings.Development.json` et le commentaire du `UserSecretsId`, et fusionner dans `AGENTS.md` les lignes du template (carte de `Shared/Messaging`, `Shared/Behaviors`, `Shared/Http` et des tests d'intégration) en gardant les modules de Ghostline. Déplacer aussi `AdminKey.cs` et `AdminKeyTests.cs` de `Shared/Behaviors` vers `Shared/Http` (PB-079), avec leur espace de noms.
5. `dotnet hardslice check`, puis retirer les contournements que PB-081 à PB-084 rendent inutiles, comme le disent leurs statuts (`ScheduleImporter`, `NightlyImport` et `WaitingClock` remplacés par `RecurringSchedule.DailyAt(...).WithRetries(...).AlsoAtStart()` et `ImportScheduleCondition`, `CollectRealtimeFeedsCondition` à la place de l'échec de chaque cycle sans clé), et mettre à jour les statuts de `docs/hardslice-friction.md`.

La mise à niveau réécrit des fichiers protégés : sa demande de fusion porte le label `hardslice-approved`.

**Résultat observable**

Les paquets reconstruits dans `artifacts/packages` passent le parcours de PB-080, et `dotnet hardslice upgrade` (PB-086) met à niveau une copie de Ghostline vers eux. Ghostline peut se mettre à niveau sur ce commit.

**Périmètre**

- `CHANGELOG.md` : l'entrée `0.3.0-preview.1` dit ce que PB-081 à PB-087 ajoutent. Chaque ticket y écrit sa ligne : ce ticket vérifie que l'entrée dit ce que livrent les paquets.
- `README.md` et README des paquets : ce que PB-081 à PB-087 changent de ce qu'ils présentent.
- Passage complet de `scripts/test-template.sh` et de `scripts/verify-published.sh --source artifacts/packages` sur les paquets reconstruits.
- Essai de `dotnet hardslice upgrade` sur un clone jetable de Ghostline, dans un dossier temporaire et un home isolé (`scripts/dotnet-cli-home.sh`), jamais sur le dépôt de Ghostline lui-même : les fichiers réécrits, ajoutés et à fusionner sont notés dans le statut, pour préparer la mise à niveau de Ghostline. Un défaut de la commande trouvé ici se corrige dans ce ticket, avec son test.
- Statut : la procédure de mise à niveau de Ghostline sur ce commit (purge des deux caches que dit `CONTRIBUTING.md`, réinstallation du template, `dotnet tool restore`, `dotnet hardslice upgrade`, fusion des fichiers listés).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh
for p in Analyzers Tool Templates; do dotnet pack src/HardSlice.$p/HardSlice.$p.csproj -c Release -o artifacts/packages; done
scripts/verify-published.sh 0.3.0-preview.1 "$(mktemp -d)" --source artifacts/packages
dotnet hardslice upgrade, sur un clone jetable de Ghostline
```

### PB-089 : Vérifier un changement par groupes de `scripts/test-template.sh`, et lancer les groupes en parallèle dans la CI

Statut : terminé le 04/11/2026. Le scénario complet, lancé sans argument, est inchangé : mêmes sondes, même ordre. Vérifié sur la branche `ci/pb-089` : chacun des neuf groupes passe seul, sur un runner neuf, et la CI dure 10 min au lieu de 23 (le plus long, `sample-items`, 9 min 45 s, puis `sample-rules`, 6 min). Un premier passage a échoué sur quatre groupes, tous sur `RecurringCommandTests` (le test instable de PB-087 et PB-088), et vert avec sa correction de PB-088.

**Constat**

PB-088, six fichiers modifiés, a pris près de deux heures, dont un quart de travail. Le scénario complet de `scripts/test-template.sh` prend 23 min sur un runner GitHub et environ 1 h sur la machine de développement, 2,7 fois plus lente (4 cœurs partagés avec d'autres agents). Ce sont environ 110 passages du check, en séquence, dans un seul fichier de 5 800 lignes : rien ne permet d'en lancer une partie, sauf extraire les fonctions avec awk. Le passage a été relancé trois fois depuis le début : coupé par un redémarrage de l'agent, puis arrêté sur un test instable, puis relancé après sa correction.

**Résultat observable**

`scripts/test-template.sh --list` liste les groupes du scénario. `--only <groupe>[,<groupe>...]` lance ceux de la zone d'un changement, chacun sur la solution qu'il demande, ou reprend après un échec sans relancer ce qui est passé. La CI lance un job par groupe, en parallèle, sur `main`, sur toute branche `ci/<nom>` et sur les pull requests.

**Périmètre**

- Neuf groupes : `sample`, `sample-rules`, `sample-hooks`, `sample-items`, `blank`, `blank-rules`, `blank-items`, `names`, `upgrade`. Chaque bloc du script devient une fonction, appelée dans l'ordre d'aujourd'hui. Un groupe lancé sans le premier groupe de sa solution construit d'abord cette solution (`check.sh --build`). Codes de sortie : 0, 1, et 2 pour un argument inconnu.
- `ci.yml` : la liste des groupes est lue dans `--list`, un groupe ajouté a donc son job sans changer le workflow. `release.yml` lance toujours le scénario complet, en un seul job.
- `CONTRIBUTING.md` : la table des groupes à lancer selon la zone du changement. `AGENTS.md` : les groupes de sa zone en local, jamais le scénario complet, et la branche `ci/<ticket>` avant `main`.
- Hors périmètre, pour un ticket suivant : semer les violations indépendantes d'un groupe de règles dans un seul build, et ne garder `check.ps1` que sur les sondes propres au lanceur (modes, codes de sortie, prérequis).

**Acceptation**

```text
scripts/test-template.sh --list
scripts/test-template.sh --only <groupe>, pour chaque groupe, sur un checkout neuf : les jobs template de la CI
scripts/test-template.sh, sans argument : le job template de release.yml
```

### Arbitrages validés le 05/11/2026

Pour PB-090 à PB-097, tirés des entrées du 04/11/2026 que `ghostline/docs/hardslice-friction.md` laisse ouvertes après la mise à niveau de Ghostline sur les paquets de PB-088 (d78ba83). Validés par le mainteneur le 05/11/2026 : les recommandations ci-dessous, sans écart. PB-051 restant suspendu, aucun placement avant ou après la publication n'est à décider : les tickets passent l'un après l'autre, et PB-097 reconstruit les paquets une seule fois, après eux. L'arbitrage 14, pour PB-098, est tiré de l'entrée du 05/11/2026 « nothing says whether a slice may query the aggregates of another module » et validé par le mainteneur le même jour.

9. **Ce que l'application a changé, pour `dotnet hardslice upgrade` (PB-095).** Entrées « AGENTS.md mixes the text of the template and the text of the application » et « first run of dotnet hardslice upgrade ». La première vraie mise à niveau, celle que la section 9 attendait pour arbitrer la fusion à trois voies, a pris environ 15 min, dont un tiers sur `AGENTS.md` : environ 45 des 119 lignes de son diff étaient les parties de Ghostline, montrées comme lignes à retirer. 5 des 10 fichiers de l'application listés n'avaient aucun changement de l'application, ce que seul `git log` a montré. Une base restaurée depuis NuGet.org, prévue par l'arbitrage 7, est impossible : rien n'est publié, et toutes les reconstructions portent `0.3.0-preview.1`, donc le numéro ne désigne pas une génération.
   - Option A : la base dans la solution. La génération (`dotnet new hardslice-api`) et chaque mise à niveau écrivent dans `.hardslice/generation/`, protégé et versionné, les fichiers de l'application tels que le template les a générés. `upgrade` fusionne alors à trois voies, avec `git merge-file`.
   - Option B : un manifeste des empreintes des fichiers générés. Les fichiers jamais changés sont mis à jour d'office, mais `AGENTS.md`, `Program.cs` et `AppFactory.cs` restent en diff à deux voies.
   - Option C : des marqueurs des parties de l'application dans `AGENTS.md`. Ne règle qu'`AGENTS.md`.
   - Option D : rien de plus, la fusion reste différée.
   - Décision : A. Elle règle `AGENTS.md` sans marqueurs, met à jour d'office ce que l'application n'a pas changé, et marche sous une version reconstruite. L'arbitrage 7 écartait un fichier de plus dans la solution parce que la publication l'aurait figé : rien n'étant publié, la raison ne tient plus. Une solution sans base, comme Ghostline aujourd'hui, garde le comportement de PB-086 à sa première mise à niveau, qui enregistre la base pour la suivante.
10. **Sortie de `dotnet hardslice upgrade` (PB-096).** Même entrée « first run of dotnet hardslice upgrade » : les en-têtes `--- <path> (solution)` et `+++ <path> (template <version>)` ne sont pas ceux de `git apply`, et un fichier déplacé est listé sans son diff contre son nouveau chemin.
    - Décision : les en-têtes de git (`diff --git a/<path> b/<path>`, `--- a/<path>`, `+++ b/<path>`), et le diff d'un fichier déplacé contre son nouveau chemin, avec une ligne qui dit quand il ne diffère que par son namespace. Après PB-095, qui réduit ce qui reste listé.
11. **Condition d'une commande planifiée (PB-094).** Entrée « no template for the condition of a recurring command, nor for a schedule on an existing command ». Les deux conditions de Ghostline (`ImportScheduleCondition`, `CollectRealtimeFeedsCondition`) ont été ajoutées à des commandes qui existaient déjà.
    - Option A : un template d'élément `hardslice-condition`, pour une commande nouvelle ou existante, plus `hardslice-command --at-start` et un paramètre `start` de `RecurringCommandCycles`. L'horaire d'une commande existante reste une ligne et un test décrits dans `add-slice`.
    - Option B : une option `--condition` de `hardslice-command`, qui ne sert pas pour une commande existante.
    - Option C : un exemple complet dans `add-slice`, rien de généré.
    - Décision : A.
12. **Test du jeton de concurrence (PB-093).** Entrée « a concurrency token added to an existing aggregate gets no test ».
    - Option A : `hardslice-aggregate` génère un test qui vérifie que le modèle mappe `Version` sur `xmin` comme jeton. Le test de comportement (deux contextes, 409) s'écrit avec la première commande qui change l'agrégat, comme `add-slice` le dit depuis PB-087.
    - Option B : un test de comportement généré, qui devrait construire et changer un agrégat dont le domaine n'existe pas encore (marqueurs à remplir à chaque génération).
    - Option C : un test d'architecture qui exige un jeton sur chaque racine, l'équivalent d'une règle que l'arbitrage 8 a écartée (option C).
    - Décision : A, avec une consigne de `add-aggregate` pour un agrégat qui reçoit son jeton plus tard.
13. **Trois corrections sans autre option.**
    - `--require` (PB-092), entrée « --require writes the name of the policy, never the constant of the application » : une phrase de `add-slice` fait remplacer le littéral par la constante de l'application quand elle en a une. Aucune option de plus : un renommage de la politique fait déjà échouer les tests générés.
    - HS006 et une lecture qui ne charge aucune entité (PB-090), entrée « HS006 lets a condition count tracked rows » : `AGENTS.md`, `add-slice` et le commentaire de `IRecurringCommandCondition` s'alignent sur la règle et sur `HS006.md`. Aucun diagnostic de plus.
    - `--help` et `-h` sur chaque commande de l'outil (PB-091), entrée « dotnet hardslice upgrade --help is refused ».
14. **Lecture des agrégats d'un autre module (PB-098).** Entrée « nothing says whether a slice may query the aggregates of another module ». Le rapport du spike de Ghostline joint les trajets du module `Schedule` aux observations du module `Realtime` en une requête SQL, et la réconciliation de la phase 2 en aura besoin. `db.Set<Trip>()` depuis une slice de `Realtime` compile et passe le check, alors que `HS012.md` propose pour une donnée d'un autre module une abstraction du contrat public.
    - Option A : une slice lit les agrégats d'un autre module par `AppDbContext`, en `AsNoTracking()`, jointure en SQL comprise, sans jamais les écrire. Documentation seule.
    - Option B : A, plus un diagnostic sur une écriture d'un agrégat d'un autre module.
    - Option C : un `IQueryable` exposé par le contrat public du module propriétaire, et un test d'architecture qui interdit `Set()` sur l'agrégat d'un autre module.
    - Option D : un modèle de lecture copié par réaction aux événements de domaine.
    - Décision : A. HS012 autorise déjà le projet de domaine à tous les modules, et la base est partagée : c'est la forme d'un monolithe modulaire, et la seule qui tienne pour une jointure de milliers de lignes. Une écriture passe par le module propriétaire (sa commande, ou une réaction à un événement de domaine du module qui écrit). La règle de B est différée en section 9 : aucun cas réel d'écriture entre modules.

| Point | Ticket | Raison de l'ordre |
|---|---|---|
| HS006 et une lecture sans entité | PB-090 | texte seul, avant PB-094 qui touche la même consigne |
| `--help` et `-h` | PB-091 | outil seul |
| Constante d'une politique | PB-092 | consigne seule |
| Test du jeton de concurrence | PB-093 | template d'élément |
| Condition et cycle au démarrage | PB-094 | après PB-090 |
| Lecture des agrégats d'un autre module | PB-098 | texte seul, après PB-094, avant PB-095 pour que sa base voie le nouveau texte |
| Fusion à trois voies | PB-095 | après PB-090 à PB-094 et PB-098, pour que la base et sa sonde voient tout ce qu'ils changent du template |
| Sortie de `upgrade` | PB-096 | après PB-095 |
| Paquets revalidés | PB-097 | après PB-090 à PB-096 et PB-098, Ghostline se met à niveau sur ce commit |

Les entrées « decision » du 04/11/2026 n'appellent aucun ticket. L'entrée « AGENTS.md keeps "Never run dotnet hardslice upgrade" » est la consigne voulue. `AGENTS.override.md` périmé relève de l'agent Side Hub, qui le régénère.

### Critères communs à PB-090 à PB-097

- Les critères communs des sections 5 à 7 restent applicables, dont la sonde, l'entrée de `docs/item-templates.md` et la consigne de la skill de chaque template ou option ajouté.
- Chaque ticket cite l'entrée de `ghostline/docs/hardslice-friction.md` qu'il ferme, et dit dans son statut le contournement que Ghostline peut retirer.
- Chaque ticket ajoute sa ligne à `CHANGELOG.md`, sous `0.3.0-preview.1`.
- Vérification : `dotnet build --no-restore`, `dotnet test --no-build`, et en local les groupes de `scripts/test-template.sh` de sa zone (`--only`, table de `CONTRIBUTING.md`), jamais le scénario complet. Les commits passent par une branche `ci/<ticket>` dont la CI est verte, puis sur `main`.
- Aucun ticket ne reconstruit les paquets, ne pose d'étiquette ni ne publie : PB-097 reconstruit une fois après eux.

### PB-090 : Aligner le kit agents sur HS006 pour une lecture qui ne charge aucune entité

Statut : terminé le 05/11/2026. Ferme l'entrée « HS006 lets a condition count tracked rows » de `ghostline/docs/hardslice-friction.md` (arbitrage 13). Texte seul, HS006 ne change pas. `AGENTS.md` : la règle d'or 5 dit qu'un handler de requête met `AsNoTracking()` sur chaque requête qui charge une entité, et qu'une lecture qui n'en charge aucune (`AnyAsync`, `CountAsync`, projection en valeurs) n'en a pas besoin. La puce « Background work » dit la même chose d'une condition, qui lit ses options ou `AppDbContext` et n'écrit jamais. Les deux variantes restent sous 150 lignes, aucune ligne ajoutée. `add-slice` : la condition, le service hébergé et la requête disent la même chose, la requête générée garde son `AsNoTracking()`. Le commentaire de `IRecurringCommandCondition<TCommand>` (`Shared/Messaging/RecurringCommand.cs`) aussi. `HS006.md` inchangé : sa phrase nomme déjà la projection en valeurs (« projects to the values it needs, or asks `AnyAsync` or `CountAsync` »). Tests : dans `TemplatePackageTests`, `Agent_guidance_says_that_a_read_that_loads_no_entity_needs_no_AsNoTracking`, avec et sans l'exemple (copie `.agents/` comprise par le test du paquet), et les assertions de PB-083 et PB-084 suivent le nouveau texte. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1342 tests verts), `scripts/test-template.sh --only sample,blank` en local, CI verte sur `ci/pb-090`. Contournement que Ghostline peut retirer : aucun, `ImportScheduleCondition` peut garder son `AsNoTracking()`.

**Résultat observable**

`AGENTS.md`, `add-slice` et le commentaire de `IRecurringCommandCondition<TCommand>` disent la même chose que HS006 et `HS006.md` : une condition, un service hébergé ou un handler de requête met `AsNoTracking()` sur une requête qui charge une entité, et une lecture qui n'en charge aucune (`AnyAsync`, `CountAsync`, projection en valeurs) n'en a pas besoin.

**Constat**

Ghostline, entrée du 04/11/2026 : sans son `AsNoTracking()`, `ScheduleVersion.InForceOn(db.Set<ScheduleVersion>(), today).AnyAsync()` dans `ImportScheduleCondition` compile sans diagnostic, alors que `FirstOrDefaultAsync()` fait échouer le build. HS006 a raison, rien n'est suivi. Mais la puce « Background work » d'`AGENTS.md` dit qu'une condition « reads options or `AppDbContext` with `AsNoTracking()` », et `add-slice` comme le commentaire de `IRecurringCommandCondition` (`Shared/Messaging/RecurringCommand.cs`) le répètent, alors que `HS006.md` dit déjà qu'un service hébergé ou une condition « asks `AnyAsync` or `CountAsync` ».

**Périmètre**

- `src/HardSlice.Templates/content/hardslice-api/AGENTS.md` : la puce « Background work », et la règle d'or 5 si elle dit la même chose des handlers de requête, sans dépasser 150 lignes dans les deux variantes.
- La skill `add-slice` (copies `.claude/` et `.agents/`), le commentaire de `IRecurringCommandCondition<TCommand>`.
- `HS006.md` seulement si sa phrase sur `AnyAsync` et `CountAsync` doit nommer aussi la projection en valeurs. HS006 ne change pas.
- Hors périmètre : un diagnostic sur une lecture qui ne charge aucune entité.

**Cas vérifiés**

- `TemplatePackageTests` : la phrase alignée dans `AGENTS.md` et `add-slice`, copie `.agents/` comprise.
- Les deux variantes d'`AGENTS.md` sous 150 lignes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : aucun, `ImportScheduleCondition` peut garder son `AsNoTracking()`.

### PB-091 : Afficher l'aide d'une commande de l'outil avec `--help` ou `-h`

Statut : terminé le 05/11/2026. Ferme l'entrée « dotnet hardslice upgrade --help is refused » de `ghostline/docs/hardslice-friction.md` (arbitrage 13). `Cli.cs` : `--help` ou `-h`, seul après `check`, `explain`, `protected`, `upgrade` ou `hook`, passe avant toute autre validation des arguments, n'exécute rien et sort avec le code 0. `Cli.HelpOf` tire l'aide de `Usage` : la ligne `Usage: dotnet hardslice <commande et ses arguments>`, les entrées de la commande sous `Commands` (`check` et `check --build` pour `check`), puis ses lignes `Exit codes of`. `Usage` gagne les codes de sortie d'`explain` (0, 2) et de `hook` (ceux de chaque CLI, 1 pour un CLI ou un événement inconnu, ou une charge qui n'est pas du JSON), et la ligne `--help, -h` de ses options. Un `--help` mêlé à d'autres arguments reste l'erreur d'aujourd'hui : code 2, et code 1 pour `hook`, que Claude Code et Codex liraient sinon comme un refus. README de `HardSlice.Tool` et `CHANGELOG.md`. Tests : dans `CliTests`, `Help_of_a_command_prints_its_paragraph_and_exit_codes_and_exits_0` (sortie exacte des cinq commandes, `--help` et `-h`, rien sur la sortie d'erreur, aucune commande lancée), `Help_of_upgrade_leaves_a_git_tree_with_changes_as_it_is` (dépôt git réel, arbre modifié, `git status` inchangé), `Short_help_prints_the_usage_as_help_does`, et les théories d'arguments refusés de `check`, `explain` et `upgrade` couvrent un `--help` mêlé à d'autres arguments. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1361 tests verts), CI verte sur `ci/pb-091`. Contournement que Ghostline peut retirer : aucun, `dotnet hardslice` sans argument suffisait.

**Résultat observable**

`dotnet hardslice <commande> --help` et `-h`, pour `check`, `explain`, `protected`, `upgrade` et `hook`, affichent le paragraphe de cette commande dans l'usage, avec ses options et ses codes de sortie, et sortent avec le code 0. `dotnet hardslice -h` vaut `--help`.

**Constat**

Ghostline, entrée du 04/11/2026 : `dotnet hardslice upgrade --help` répond « error: upgrade takes no argument, or --sample or --no-sample to choose the variant of the template. Unknown arguments: '--help'. » avec le code 2. `check` et `protected` refusent `--help` de la même façon (`src/HardSlice.Tool/Cli.cs`). C'est pourtant le premier réflexe avant une commande qui réécrit des fichiers protégés.

**Périmètre**

- `Cli.cs` : `--help` et `-h` reconnus seuls après le nom de chaque commande, avant toute autre validation de ses arguments. L'aide d'une commande est tirée de `Usage`, pour qu'un seul texte décrive chaque commande. Un `--help` mêlé à d'autres arguments reste une erreur de ligne de commande (code 2), comme aujourd'hui.
- README de `HardSlice.Tool`, `CHANGELOG.md`.

**Cas vérifiés**

- `CliTests` : `--help` et `-h` pour chaque commande, sortie exacte et code 0, rien d'écrit sur la sortie d'erreur. `upgrade --help` ne touche pas au dépôt git, même avec un arbre modifié.
- Les erreurs actuelles des arguments inconnus inchangées.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
```

Contournement que Ghostline peut retirer : aucun, `dotnet hardslice` sans argument suffisait.

### PB-092 : Dire dans `add-slice` de remplacer le nom littéral d'une politique par la constante de l'application

Statut : terminé le 05/11/2026. Ferme l'entrée « --require writes the name of the policy, never the constant of the application » de `ghostline/docs/hardslice-friction.md` (arbitrage 13). Consigne seule, le template ne change pas. `add-slice`, étape 3 de « Protected endpoints » : `--require` écrit le nom de la politique en littéral, dans l'endpoint et dans les tests, et une application qui nomme sa politique dans une constante, comme `AdminKey.Policy` dans `Shared/Http`, remplace chaque littéral par cette constante, `.RequireAuthorization(AdminKey.Policy)` et `app.CreateAuthorizedClient(AdminKey.Policy)`, avec le `using` de son espace de noms, pour que la politique garde un seul nom. Un littéral oublié compile toujours après un renommage, et échoue à la première requête de l'endpoint. La description de `--require` dans les `template.json` de `hardslice-command` et `hardslice-query`, et `docs/item-templates.md`, restent tels quels : ils disent ce que le template écrit, sans laisser croire que le littéral doit rester. Tests : dans `TemplatePackageTests`, `Add_slice_says_how_to_protect_an_endpoint` vérifie la consigne (copie `.agents/` comprise par le test du paquet). Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1361 tests verts), `scripts/test-template.sh --only sample-items` en local, CI verte sur `ci/pb-092`. Contournement que Ghostline peut retirer : aucun, `ImportSchedule` chaîne déjà `.RequireAuthorization(AdminKey.Policy)`.

**Résultat observable**

La section « Protected endpoints » de `add-slice` dit que `--require <policy>` écrit le nom de la politique en littéral, dans l'endpoint et dans les tests (`.RequireAuthorization("<policy>")`, `app.CreateAuthorizedClient("<policy>")`), et qu'une application qui nomme sa politique dans une constante, comme `AdminKey.Policy` dans `Shared/Http`, remplace les littéraux par cette constante.

**Constat**

Ghostline, entrée du 04/11/2026 : sa politique est nommée une fois, `AdminKey.Policy`, que son schéma enregistre. Chaque slice générée avec `--require Admin` répète le littéral, que l'agent remplace à la main. Un renommage de la politique compile toujours, mais fait échouer les tests générés (le 401, et le client absent de `AuthorizedClients`), donc le check l'attrape.

**Périmètre**

- `add-slice` (copies `.claude/` et `.agents/`), section « Protected endpoints ».
- La description de `--require` dans `template.json` de `hardslice-command` et `hardslice-query`, et `docs/item-templates.md`, d'une demi-phrase si leur texte laisse croire que le littéral doit rester.
- Hors périmètre : une option qui génère la constante.

**Cas vérifiés**

- `TemplatePackageTests` : la consigne dans `add-slice`, copie `.agents/` comprise.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items
```

Contournement que Ghostline peut retirer : aucun, `ImportSchedule` chaîne déjà `.RequireAuthorization(AdminKey.Policy)`.

### PB-093 : Générer le test du jeton de concurrence d'un agrégat

Statut : terminé le 05/11/2026. Ferme l'entrée « a concurrency token added to an existing aggregate gets no test » de `ghostline/docs/hardslice-friction.md` (arbitrage 12, option A). `hardslice-aggregate` génère `tests/<App>.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`, sans marqueur, dont le test `Maps_the_Version_of_<Aggregate>_on_xmin_as_its_concurrency_token` lit `FindEntityType(typeof(<Aggregate>))` dans le modèle de `AppDbContext` et vérifie la propriété `Version` : fantôme, `uint`, `IsConcurrencyToken`, `ValueGenerated.OnAddOrUpdate`, colonne `xmin`. L'exemple a le même test dans `BookingConfigurationTests`. `add-aggregate` nomme le fichier généré (introduction et étape 6), et « Concurrent changes » dit quoi faire pour un agrégat mappé avant son jeton : la ligne du mapping, une migration à part `Add<Aggregate>ConcurrencyToken` avec le commentaire de `AddBookingConcurrencyToken` (aucun SQL, l'instantané seul), puis le même test, donné en bloc de code. Le test du 409 s'écrit avec la première commande qui change l'agrégat, comme `add-slice` le dit. La description du template, `docs/item-templates.md` et le README du paquet de templates nomment le test. Constat de la mise au point : sans migration, retirer le jeton fait échouer tous les tests d'intégration par la fixture (`PendingModelChangesWarning`). Avec la migration qui l'enregistre (Npgsql n'écrit aucun SQL pour le `DropColumn` de `xmin`), seul le test généré échoue, avec son message, et dans l'exemple le test du 409 de `CancelBooking`. Tests : `TemplatePackageTests` (`Aggregates_get_the_test_of_their_concurrency_token_and_the_agent_kit_says_how_a_mapped_aggregate_gets_it`, liste des fichiers du template, copie `.agents/` comprise par le test du paquet). `probe_aggregate_template`, dans les deux variantes, vérifie le test généré, vert après la migration, puis retire la ligne `IsRowVersion()`, ajoute la migration `Remove<Aggregate>Version` et attend l'échec de ce seul test. `aggregate_files` liste le test, `probe_aggregate_concurrency` et `probe_private_fields` ne suppriment plus à part le fichier qu'ils réécrivent, leurs cas inchangés et verts, et la liste des tests de l'exemple nomme celui de `Booking`. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1363 tests verts), `scripts/test-template.sh --only sample-items,blank-items` en local, CI verte sur `ci/pb-093`. Contournement que Ghostline peut retirer : aucun, ses deux tests écrits à la main (modèle de `ScheduleVersion`, modification concurrente de `ObservedTrip`) gardent leur forme. Un agrégat suivant reçoit le test généré.

**Résultat observable**

`dotnet new hardslice-aggregate` génère, à côté du mapping, un test d'intégration qui vérifie que le modèle de `AppDbContext` mappe la propriété fantôme `Version` de l'agrégat sur `xmin` comme jeton de concurrence. Si le mapping du jeton est retiré ou cassé, ce test échoue. `add-aggregate` dit quoi faire pour un agrégat mappé avant son jeton : la migration à part, avec le commentaire de celle de l'exemple (aucun SQL, l'instantané seul), et ce même test.

**Constat**

Ghostline, entrée du 04/11/2026 : `hardslice-aggregate` mappe le jeton depuis PB-087 mais ne génère aucun test, ni pour un nouvel agrégat ni pour un agrégat qui le reçoit plus tard. `dotnet ef migrations add` a généré la migration de `ScheduleVersion` et `ObservedTrip` sans le commentaire que porte `AddBookingConcurrencyToken`. Ghostline a écrit à la main un test du modèle pour `ScheduleVersion`, et un test de modification concurrente pour `ObservedTrip` (deux contextes, `DbUpdateConcurrencyException` à la seconde sauvegarde). Le jeton protège du pire cas retenu par l'arbitrage 8, une écriture perdue sans erreur.

**Périmètre**

- `hardslice-aggregate` : `tests/<App>.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`, comme `BookingConfigurationTests` de l'exemple, avec un test qui lit `FindEntityType(typeof(<Aggregate>))` et vérifie la propriété `Version` : `IsConcurrencyToken`, nom de colonne `xmin`, générée à l'ajout et à la mise à jour. Sans marqueur `TODO(hardslice):` : le test passe tel quel.
- L'exemple : le même test pour `Booking`, s'il n'en a pas.
- `add-aggregate` : la consigne pour un agrégat qui reçoit son jeton plus tard (migration commentée, test du modèle), et le rappel que le test de comportement s'écrit avec la première commande qui change l'agrégat, comme `add-slice` le dit.
- `docs/item-templates.md`, `CHANGELOG.md`.
- Hors périmètre : un test de comportement généré, un test d'architecture sur toutes les racines.

**Cas vérifiés**

- `probe_aggregate_template`, dans les deux variantes : le test généré passe, et échoue quand la sonde retire la ligne `IsRowVersion()` du mapping.
- `probe_aggregate_concurrency` inchangée et verte.
- `TemplatePackageTests` : la consigne dans `add-aggregate`, copie `.agents/` comprise.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun, ses deux tests écrits à la main gardent leur forme. Un agrégat suivant reçoit le test généré.

### PB-094 : Générer la condition d'une commande planifiée, et le cycle au démarrage

Statut : terminé le 05/11/2026. Ferme l'entrée « no template for the condition of a recurring command, nor for a schedule on an existing command » de `ghostline/docs/hardslice-friction.md` (arbitrage 11, option A). Nouveau template d'élément `hardslice-condition` (`--module` et `--command` obligatoires, `--response` : `id` par défaut pour un `Guid`, `none` pour un `bool`, ou le nom du DTO). Il génère `src/<App>/Features/<Module>/<Slice>/<Slice>Condition.cs`, `internal sealed`, qui implémente `IRecurringCommandCondition<<Slice>Command>`, dit de recevoir ce qu'elle lit par son constructeur et porte un marqueur `TODO(hardslice):` à la place de sa règle, et `tests/<App>.IntegrationTests/Features/<Module>/<Slice>/<Slice>ConditionTests.cs` : `Holds_a_cycle_back_with_its_reason` (`HeldCycleException` et sa raison, puis l'instant suivant de l'horaire, sans reprise) et `Lets_a_cycle_go_and_sends_the_command`, avec un marqueur à la place de l'état de chacun. Il affiche la ligne `.AddScoped<IRecurringCommandCondition<<Slice>Command>, <Slice>Condition>()` à ajouter après le handler. Il refuse avec le code 105 et un message qui dit quoi faire : application illisible, module invalide ou absent, commande qui n'est pas en PascalCase ou finit par `Command` ou `Condition`, dossier de slice sans fichier source, slice sans `<Slice>.cs` ni `<Slice>Command.cs`, condition qui existe, réponse invalide, et une solution dont `Directory.Build.targets` ne liste pas les fichiers des slices. `Directory.Build.targets` gagne pour cela `HardSliceSliceFiles`, les fichiers `.cs` de `Features`, lus par la liaison du template : une solution plus ancienne, comme Ghostline, le reçoit par `dotnet hardslice upgrade`. `hardslice-command --at-start`, avec `--every` ou `--daily-at`, chaîne `AlsoAtStart()` à l'horaire affiché (huit textes d'enregistrement de plus), et génère `Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule`, qui lance le cycle au démarrage à `TestInstants.Start` : les tests des autres cycles passent d'abord ce cycle. Refusé sans horaire. `RecurringCommandCycles(app, configure, start)` : `start`, un `DateTimeOffset?`, fixe l'heure de `Clock` avant que l'application démarre, `TestInstants.Start` par défaut, et le commentaire de la classe le dit. `add-slice` nomme `hardslice-condition` (avec sa commande) et `--at-start`, et garde pour l'horaire d'une commande existante sa ligne d'enregistrement, avec `.AlsoAtStart()` et le test de ses cycles par `RecurringCommandCycles`, `start` compris. `AGENTS.md` nomme le template et `--at-start` dans la puce « Background work » et le rôle de `HardSliceSliceFiles`, sans ligne de plus. `docs/item-templates.md` (section « The condition of a scheduled command », `--at-start`), README racine et README du paquet de templates (sept templates d'élément), `docs/getting-started.md`, `docs/agent-loop.md`, `CONTRIBUTING.md` et `CHANGELOG.md`. Tests : dans `TemplatePackageTests`, `Condition_item_template_generates_the_condition_of_a_command_and_its_integration_tests_only`, `Condition_item_template_decides_on_each_cycle_and_tests_a_held_cycle_and_a_sent_one`, `Condition_item_template_refuses_with_an_error_that_creates_nothing`, la théorie `Condition_item_template_finds_the_slice_its_command_and_its_condition_in_the_files_of_the_slices`, `Command_item_template_sends_a_recurring_command_at_start_too_and_refuses_it_without_a_schedule`, `Recurring_command_cycles_start_at_a_chosen_instant_and_the_agent_kit_generates_conditions_and_cycles_at_start`, le paquet liste les fichiers du nouveau template et `Skill_generates_its_element_with_dotnet_new_commands_that_exist_in_the_package` couvre `add-slice` avec `hardslice-condition` (copie `.agents/` comprise par le test du paquet). Les tests qui fixaient les conditions des enregistrements de `hardslice-command` suivent `&& !AtStart`. `probe_condition_template`, dans `sample-items` et `blank-items` : refus de `--at-start` sans horaire, chaque refus de `hardslice-condition` en 105, une condition sur une commande générée avec `--every`, une autre sur une commande qui garde son endpoint, renvoie un DTO et à laquelle la sonde ajoute un horaire quotidien, une condition qui existe refusée, puis `--at-start` avec `--every` et avec `--daily-at --retry`. Le check liste les marqueurs et n'échoue que sur les tests des conditions et des cycles, puis passe après la complétion de référence, qui ajoute un cycle au démarrage la veille au soir à Toronto par `start`. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1377 tests verts), `scripts/test-template.sh --only sample-items,blank-items` en local, CI verte sur `ci/pb-094`. Contournement que Ghostline peut retirer : aucun à retirer, ses conditions écrites à la main ont la forme générée. Son test du cycle au démarrage peut passer `start` au lieu de `SetUtcNow`, une fois `RecurringCommandCycles` repris par sa mise à niveau.

**Résultat observable**

`dotnet new hardslice-condition --module <Module> --command <Slice>` ajoute à une slice de commande, nouvelle ou existante, `<Slice>Condition` dans le dossier de la slice, qui implémente `IRecurringCommandCondition<<Slice>Command>`, et un test d'intégration qui fait retenir un cycle par la condition (`HeldCycleException`, avec sa raison) et passer un cycle quand elle le laisse aller. Il affiche la ligne d'enregistrement à ajouter après le handler dans `Add<Module>Module`, comme `--every` affiche la sienne. `hardslice-command --at-start`, avec `--every` ou `--daily-at`, chaîne `AlsoAtStart()` à l'horaire et génère le test du cycle au démarrage. `RecurringCommandCycles` reçoit un paramètre `start`, l'instant de départ de son horloge, `TestInstants.Start` par défaut.

**Constat**

Ghostline, entrée du 04/11/2026 : `add-slice` décrit une condition en prose et donne la ligne d'un horaire sur une commande qui garde son endpoint, mais aucun template ne génère l'une ni l'autre. `ImportScheduleCondition`, `CollectRealtimeFeedsCondition`, leur enregistrement et les tests des cycles (au démarrage retenu ou envoyé, nuits, reprises) ont été écrits à la main, sur des commandes qui existaient déjà. Le test généré par `--daily-at` ne couvre ni `AlsoAtStart()` ni une condition. Pour tester le cycle au démarrage à 02:00 UTC (la veille à Ottawa), le test déplace `Clock` avec `SetUtcNow` avant le premier usage de `Services`, ce qu'aucun commentaire ne dit.

**Périmètre**

- Nouveau template d'élément `hardslice-condition`, dans `src/HardSlice.Templates/content/`, sur le modèle de `hardslice-command` : `--module` et `--command` obligatoires, refusé (code 105, message qui dit quoi faire) quand la slice ou sa commande n'existe pas, ou quand la condition existe déjà. La condition générée est `internal sealed`, reçoit ce qu'elle lit par son constructeur, et porte un marqueur `TODO(hardslice):` à la place de sa règle. Le test généré utilise `RecurringCommandCycles` et porte un marqueur à la place de l'état qui retient le cycle. `ProgramTests` nomme déjà une condition non enregistrée.
- `hardslice-command --at-start` : refusé sans `--every` ni `--daily-at`. Le test généré lance le cycle au démarrage à `TestInstants.Start`.
- `RecurringCommandCycles(app, configure, start)` : un `DateTimeOffset?` qui fixe l'heure de `Clock` avant que l'application démarre. Le commentaire de la classe le dit.
- `add-slice` : la section des commandes planifiées nomme `hardslice-condition` et `--at-start`, et garde pour l'horaire d'une commande existante sa ligne d'enregistrement, avec le test de ses cycles décrit par `RecurringCommandCycles`. `AGENTS.md` nomme le template dans la puce « Background work », sous 150 lignes.
- `docs/item-templates.md`, README du paquet de templates, `CHANGELOG.md`.

**Cas vérifiés**

- Sonde de `hardslice-condition` dans les groupes des templates d'éléments, dans les deux variantes : sur une commande générée avec `--every`, puis sur une commande avec endpoint à laquelle la sonde ajoute un horaire. Refus d'une slice inconnue, d'une condition qui existe, marqueurs listés par `check`, puis complétion de référence verte.
- `--at-start` avec `--every` et avec `--daily-at` : test du cycle au démarrage vert après complétion. Refus sans horaire.
- `RecurringCommandTests` et les tests qui utilisent `RecurringCommandCycles` sans `start`, inchangés et verts.
- `TemplatePackageTests` : le nouveau template dans le paquet, la consigne dans `add-slice`, copie `.agents/` comprise.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun à retirer, ses conditions écrites à la main ont la forme générée. Son test du cycle au démarrage peut passer `start` au lieu de `SetUtcNow`.

### PB-098 : Dire qu'une slice peut lire les agrégats d'un autre module, sans jamais les écrire

Statut : terminé le 05/11/2026. Ferme l'entrée « nothing says whether a slice may query the aggregates of another module » de `ghostline/docs/hardslice-friction.md` (arbitrage 14, option A). Texte seul, aucune règle ni aucun message ne change. `HS012.md` : le paragraphe « Reading the aggregates of another module » dit qu'une slice lit les agrégats d'un autre module par `AppDbContext`, dans une requête qui les joint aux siens en SQL, en `AsNoTracking()` (HS006 pour un handler de requête, une condition ou un service hébergé) et en projetant vers un DTO de valeurs. Son exemple, `GetUnpaidInvoicesHandler` d'un module `Invoicing`, joint `Invoice` à `Booking` sur le `BookingId` typé que tient la facture. Il dit de joindre sur des clés du même type : EF Core ne traduit aucun `.Value` d'un identifiant converti dans une jointure ou un filtre, et une référence `Guid` comparée à `booking.Id.Value` compile puis échoue à l'exécution (vérifié avec `ToQueryString()` sur Npgsql 10.0.3, la jointure typée donne un seul `INNER JOIN`). Le mapping reste au module propriétaire. Interdit : ajouter, supprimer, changer ou suivre l'agrégat d'un autre module, un handler de commande le lit aussi en `AsNoTracking()`, et un changement passe par le module propriétaire (sa commande, ou sa réaction à un événement de domaine). « Allowed references » renvoie au paragraphe, l'option 3 de « How to fix » garde l'abstraction du contrat public pour un service ou une donnée isolée et renvoie à la lecture directe pour une jointure. `add-slice` : une phrase dans la requête pour une requête qui lit deux modules, qui renvoie à `HS012.md`. `AGENTS.md` : la règle d'or 3 le dit, sans ligne de plus dans les deux variantes. La ligne de HS012 de la spécification (« les types d'un autre module ») devient « les types des slices d'un autre module » et dit la lecture permise. `docs/rules.md` inchangé, son texte ne dit rien de contraire. Tests : dans `TemplatePackageTests`, `Agent_guidance_says_that_a_slice_reads_the_aggregates_of_another_module_and_never_writes_them`, avec et sans l'exemple (copie `.agents/` comprise par le test du paquet), le message de HS012 inchangé. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1379 tests verts), `scripts/test-template.sh --only sample,blank,sample-rules` en local, CI verte sur `ci/pb-098`. Contournement que Ghostline peut retirer : aucun, la réconciliation de la phase 2 suit la forme documentée.

**Résultat observable**

`HS012.md`, `add-slice` et `AGENTS.md` disent qu'une slice peut lire les agrégats d'un autre module par `AppDbContext`, en `AsNoTracking()` (HS006 pour une requête), dans une requête qui les joint aux siens et projette en DTO de valeurs, et qu'elle ne les ajoute, ne les supprime ni ne les modifie jamais : l'écriture reste au module propriétaire. L'option 3 de « How to fix » de `HS012.md` garde l'abstraction du contrat public pour un service ou une donnée isolée, et renvoie à la lecture directe pour une jointure.

**Constat**

Ghostline, entrée du 05/11/2026 : le rapport du spike joint les trajets du module `Schedule` (`Trips`, `ServiceCalendars`, `ServiceExceptions`, `Routes`, enfants de `ScheduleVersion`) avec `ObservedTrips` et `TripObservations` du module `Realtime`, en une requête SQL sur environ 8 200 trajets et 300 000 observations par jour, et la slice de réconciliation de la phase 2 en aura besoin. `db.Set<Trip>()` depuis une slice de `Realtime` compile et passe le check. `HS012.md` propose, pour « a module needs data of another module », une abstraction du contrat public comme `Task<bool> HasConfirmedBookingsAsync(...)`, qui pour une telle jointure charge les deux côtés en mémoire ou expose un `IQueryable`. Ni `AGENTS.md`, ni `add-slice`, ni `HS012.md` ne dit laquelle des formes est voulue.

**Périmètre**

- `src/HardSlice.Templates/content/hardslice-api/docs/rules/HS012.md` : un paragraphe « Reading the aggregates of another module », avec un exemple de jointure entre deux modules (requête avec `AsNoTracking()` et `Select` vers un DTO de valeurs), et ce qui est interdit (écrire l'agrégat d'un autre module, le suivre). Le texte de « Allowed references » et de l'option 3 ajusté en conséquence. Aucun message de diagnostic ne change.
- La skill `add-slice` (copies `.claude/` et `.agents/`) : une phrase pour une requête qui lit deux modules, qui renvoie à `HS012.md`.
- `AGENTS.md` du template : la règle d'or 3 le dit en une demi-phrase, sous 150 lignes dans les deux variantes.
- `docs/rules.md` et la spécification (`docs/design/specifications.md`, ligne de HS012) seulement si leur texte laisse croire le contraire. `CHANGELOG.md`.
- Hors périmètre : toute règle, analyseur ou test d'architecture nouveau.

**Cas vérifiés**

- `TemplatePackageTests` : le paragraphe dans `HS012.md`, la phrase dans `add-slice`, copie `.agents/` comprise, `AGENTS.md` sous 150 lignes.
- Les tests de HS012 et HS006 inchangés et verts.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-rules
```

Contournement que Ghostline peut retirer : aucun, la réconciliation de la phase 2 suit la forme documentée.

### PB-095 : Fusionner à trois voies dans `dotnet hardslice upgrade`, depuis la génération enregistrée dans la solution

Statut : terminé le 05/11/2026. Ferme l'entrée « AGENTS.md mixes the text of the template and the text of the application » et la suggestion « know which files the application never changed » de l'entrée « first run of dotnet hardslice upgrade » de `ghostline/docs/hardslice-friction.md` (arbitrage 9, option A). Une seconde source de `template.json` de `hardslice-api`, cible `./.hardslice/generation/`, écrit dans chaque solution générée ses fichiers de l'application sous son nom et sa variante (modificateurs de `--no-sample` repris) : `dotnet new` le permet dans les deux variantes et sous les deux noms de la sonde `names`, vérifié avant d'écrire le reste. Ses exclusions sont celles de `dotnet new` par défaut, les motifs de `ProtectedFiles.Globs` (le dossier lui-même compris), `docs/rules/**` et les fichiers d'instructions des agents que l'application possède, `GEMINI.md` et `.github/copilot-instructions.md` : Gemini CLI lit un `GEMINI.md` dans chaque sous-dossier, alors qu'aucun CLI ne lit `AGENTS.md` sous son dossier courant (`docs/agents/support.md`), donc `AGENTS.md` reste dans la base. `UpgradeCommand.GenerationExclusions` donne cette liste, que `TemplatePackageTests` compare à la source (le projet de tests des analyseurs référence désormais l'outil). `.hardslice/generation/` entre dans `ProtectedFiles` et la liste « Forbidden » d'`AGENTS.md`. `upgrade` lit la base avant d'écrire : `S` égal à `B` est mis à jour (« updated »), `T` égal à `B` laissé, sinon `git merge-file --diff3` sur les trois textes normalisés (fins de ligne, marque UTF-8, `UserSecretsId` de la solution, ou un élément vide quand la solution n'en a pas) écrit une fusion propre (« merged ») ou un conflit avec `<<<<<<< solution`, `||||||| generation <version>` (la version de `HardSlice.Analyzers` que la solution référence avant la mise à niveau) et `>>>>>>> template <version>`. Le fichier fusionné garde les fins de ligne et la marque UTF-8 de la solution. Un fichier supprimé par l'application reste supprimé et n'est listé que si le template l'a changé, un fichier que la génération n'a plus est supprimé s'il est égal à sa base (et ne compte plus comme déplacement), listé sinon, un fichier sans base garde le diff de PB-086. Puis `.hardslice/generation/` est remplacé par la nouvelle génération, chaque projet avec le `UserSecretsId` de la solution, avec une ligne quand la base est enregistrée pour la première fois. Code 0 sans conflit ni fichier à fusionner, 3 sinon, la dernière ligne compte chaque liste. `Cli.Usage`, `docs/getting-started.md`, `docs/agent-loop.md`, les README de l'outil et du paquet de templates et `CHANGELOG.md` décrivent la fusion. Sondes : `names` vérifie la base sous `Acme.Rooms` et `my_app` (base de données `acme.rooms`, `my_app`), `upgrade` vérifie après la mise à niveau depuis PB-074 que la base est écrite, puis qu'une seconde mise à niveau sort avec 0 sans rien lister (elle listait `AGENTS.md` et `Program.cs`), et la nouvelle sonde `probe_three_way_upgrade` (`Merged`, `MergedSample`) packe deux copies changées du template sous la même version : fusion d'`AGENTS.md` et `Program.cs` et mise à jour de `Mediator.cs`, code 0 et check vert, puis conflit sur le premier paragraphe d'`AGENTS.md`, code 3. Corrigé au passage dans la sonde `sample` : la recherche du `UserSecretsId` dans d'autres fichiers passait toujours (`--exclude-dir` après `--`, erreur de grep masquée par `pipefail`), elle admet maintenant la copie de la base. Section 9 : la ligne de la fusion à trois voies était déjà retirée par l'arbitrage, celle des marqueurs d'`AGENTS.md` reste écartée avec la base pour raison. Contournement que Ghostline peut retirer : le script qui remettait ses parties dans `AGENTS.md` et le `git log` sur chaque fichier listé, à partir de sa deuxième mise à niveau. La première après ce ticket (PB-097) se passe comme avec PB-086 et enregistre la base.

**Résultat observable**

Une solution générée garde dans `.hardslice/generation/` les fichiers de l'application tels que le template les a générés. `dotnet hardslice upgrade` s'en sert de base : un fichier que l'application n'a pas changé est mis à jour d'office, un fichier que l'application et le template ont changés est fusionné à trois voies, un conflit est écrit dans le fichier avec les marqueurs de git, et la base est remplacée par la nouvelle génération. Sur une solution sans base, `upgrade` fait ce que fait PB-086, puis enregistre la base pour la mise à niveau suivante.

**Constat**

Ghostline, entrées du 04/11/2026 : la première vraie mise à niveau (d78ba83) a pris environ 15 min jusqu'au check vert, dont un tiers sur `AGENTS.md`. Les diffs vont de la solution vers le template : environ 45 des 119 lignes du diff d'`AGENTS.md` étaient les parties de Ghostline (carte des modules, clé d'administration, deux paragraphes de « Running the API », section « Ghostline »), qu'un diff appliqué tel quel supprime. 5 des 10 fichiers listés (`RecurringCommand.cs`, `AppDbContext.cs`, `ProgramTests.cs`, `RecurringCommandTests.cs`, `RecurringCommandCycles.cs`) n'avaient aucun changement de l'application, ce que seul `git log` a montré. `Program.cs` et `AppFactory.cs` auraient fusionné sans conflit. Une base restaurée depuis NuGet.org est impossible tant que rien n'est publié, et toutes les reconstructions portent le même numéro.

**Périmètre**

- La base : `.hardslice/generation/<chemin>`, pour chaque fichier que le template génère et que l'application possède (tout sauf `ProtectedFiles` et `docs/rules/`), sous le nom et la variante de la solution. Elle ne contient aucun fichier du kit agents, pour qu'aucun CLI ne lise une skill, un hook ou une consigne en double. Le dossier entre dans la liste de `ProtectedFiles` : un agent ne l'édite jamais, et la CI générée demande le libellé `hardslice-approved` pour un changement, comme pour les autres fichiers que `upgrade` écrit. Aucun projet ne compile ses fichiers, et `check` ne cherche les marqueurs `TODO(hardslice):` que dans `src/` et `tests/`.
- Écrite par la génération : une seconde source de `template.json` de `hardslice-api`, cible `.hardslice/generation/`, avec les modificateurs de la variante et les exclusions de la liste protégée. Un test de `TemplatePackageTests` vérifie que ces exclusions suivent `ProtectedFiles`, pour que la liste reste unique (PB-053). Si `dotnet new` ne permet pas d'écrire la base ainsi dans les deux variantes et sous tous les noms de la sonde `names`, le ticket s'arrête avec un blocker qui dit ce qui manque, sans choisir une autre forme.
- `upgrade`, pour chaque fichier de l'application, avec la base `B`, la solution `S` et la nouvelle génération `T` (fins de ligne et `UserSecretsId` normalisés comme aujourd'hui, le `UserSecretsId` de la solution reporté dans `B` et `T`) :
  - `S` égal à `B` : remplacé par `T`, listé « updated, unchanged by the application ».
  - `T` égal à `B` : laissé, non listé.
  - Sinon, `git merge-file` : une fusion propre est écrite et listée « merged », un conflit est écrit avec ses marqueurs (`<<<<<<< solution`, `||||||| generation <version>`, `>>>>>>> template <version>`) et listé « conflicts to resolve ».
  - Fichier supprimé par l'application et changé par le template : listé, laissé supprimé.
  - Fichier de la base que la nouvelle génération n'a plus : supprimé si `S` égal `B`, listé sinon. Un déplacement de PB-086 dont l'ancien fichier est égal à sa base est supprimé et n'est plus listé.
  - Fichier sans base : comportement et diff de PB-086.
  - Puis `.hardslice/generation/` est remplacé par celui de la nouvelle génération.
- Codes de sortie : 0 quand il ne reste ni conflit ni fichier à fusionner à la main (les fichiers fusionnés sont listés, à relire avec `git diff`), 3 sinon, 1 et 2 inchangés. La dernière ligne compte chaque liste.
- `UpgradeCommand` et son commentaire de tête, `Cli.Usage`, `docs/getting-started.md` (« Upgrading a generated solution »), `agent-loop.md` si elle décrit la mise à niveau, README de l'outil et du paquet de templates, `CHANGELOG.md`. `AGENTS.md` du template ne change que si une ligne nomme ce que `upgrade` laisse à fusionner.
- Section 9 : la ligne de la fusion à trois voies part, celle des marqueurs d'`AGENTS.md` reste écartée avec sa raison mise à jour (la base les remplace).
- Hors périmètre : une base restaurée depuis NuGet.org, le format des diffs (PB-096).

**Cas vérifiés**

- `UpgradeCommandTests`, dépôt git réel, génération simulée : chacun des cas du périmètre, une fusion propre de deux changements sur des lignes différentes, un conflit et ses marqueurs, le `UserSecretsId` qui ne crée aucun conflit, une solution sans base puis la base écrite, une seconde mise à niveau qui ne réécrit ni ne liste rien.
- Sonde de mise à niveau du groupe `upgrade`, dans les deux variantes : la sonde actuelle, depuis le template de PB-074 sans base, inchangée et suivie de la vérification que la base est écrite. Une nouvelle sonde packe le template de ce commit, génère la solution, lui ajoute un module, complète `AGENTS.md` et change `Program.cs`, puis packe une copie du template où elle change une ligne d'`AGENTS.md` loin des parties de l'application, une ligne de `Program.cs` et un fichier que la solution n'a pas changé, et lance `upgrade`. Les parties de l'application dans `AGENTS.md` restent, les trois changements du template sont appliqués sans liste à fusionner, code 0, check vert. Un changement du template sur une ligne que la solution a changée finit en conflit, code 3.
- Sonde `names` : la base porte le nom de la solution, sous ses deux formes.
- `TemplatePackageTests` : la seconde source et ses exclusions alignées sur `ProtectedFiles`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade,names,sample,blank
```

Contournement que Ghostline peut retirer : le script qui remettait ses parties dans `AGENTS.md` et le `git log` sur chaque fichier listé, à partir de sa deuxième mise à niveau. La première après ce ticket (PB-097) se passe comme avec PB-086 et enregistre la base.

### PB-096 : Écrire les diffs de `dotnet hardslice upgrade` au format de git, et comparer un fichier déplacé à son nouveau chemin

Statut : terminé le 05/11/2026. Ferme le reste de l'entrée « first run of dotnet hardslice upgrade » de `ghostline/docs/hardslice-friction.md` (arbitrage 10). `UnifiedDiff.Write` écrit les en-têtes de git (`diff --git a/<path> b/<path>`, `--- a/<path>`, `+++ b/<path>`), seulement quand les textes diffèrent d'une ligne, puis les hunks, avec `\ No newline at end of file` après une dernière ligne sans saut de ligne, qui diffère alors de la même ligne avec un saut, comme pour git. Sens inchangé, `-` dans la solution, `+` dans le template : la version du template est dite une fois, dans le titre de la liste (« '+' lines in the template <version> only »). Le bloc d'un fichier, coupé de sa ligne `diff --git` à la ligne `==> ` suivante, s'applique avec `git apply` et donne le fichier du template. Un fichier que le template a peut-être déplacé est suivi de `==> Diff of <ancien> against <nouveau>` et de son diff (`diff --git a/<ancien> b/<nouveau>`, textes normalisés), puis de la ligne « differs from <nouveau> only by its namespace declaration: nothing to merge, delete it » quand seule la déclaration du namespace (fichier ou bloc) change, ou « is the same as <nouveau> » sans diff. Un fichier qui ne diffère que par ses fins de ligne n'écrit plus de ligne en retrait de quatre espaces, qu'`upgrade_list` aurait prise pour un chemin, mais une ligne `==> `. `Cli.Usage`, `docs/getting-started.md`, le README de l'outil et `CHANGELOG.md` décrivent le format. Tests : `UnifiedDiffTests` (en-têtes, aucun en-tête pour des textes égaux, fin de fichier sans saut de ligne dans les deux sens, et `git apply` sur un dépôt réel pour cinq cas, avec les lignes `==> ` autour du bloc), `UpgradeCommandTests` (diff d'un déplacement et sa ligne du namespace, un déplacement qui change autre chose, sans la ligne, un déplacement identique, et le bloc de `Program.cs` coupé de la sortie que `git apply` applique sur la solution), `CliTests` pour l'aide. Groupe `upgrade` : `probe_upgrade` vérifie les en-têtes de git du diff d'`AGENTS.md`, l'absence de l'ancien « (solution) », le diff de `Shared/Behaviors/DomainExceptionHandler.cs` contre `Shared/Http/DomainExceptionHandler.cs` réduit à la ligne du namespace et sa ligne « only by its namespace declaration », puis fusionne chaque fichier listé par `git apply` sur son bloc (et non plus par une copie de la génération), avec le fichier du template pour résultat. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1400 tests verts), `scripts/test-template.sh --only upgrade` en local, CI verte sur `ci/pb-096`. Contournement que Ghostline peut retirer : le script qui découpait la sortie par fichier avant `patch` (le bloc de chaque fichier passe à `git apply`) et le `diff` à la main des fichiers déplacés, à partir de sa mise à niveau sur les paquets de PB-097.

**Résultat observable**

Chaque diff que `upgrade` écrit porte les en-têtes de git (`diff --git a/<path> b/<path>`, `--- a/<path>`, `+++ b/<path>`), et le bloc d'un fichier, coupé de la sortie, s'applique avec `git apply`. Un fichier que le template a peut-être déplacé, et que PB-095 ne supprime pas, est listé avec son diff contre son nouveau chemin, et une ligne dit quand ils ne diffèrent que par la déclaration du namespace.

**Constat**

Ghostline, entrée du 04/11/2026 : les en-têtes `--- <path> (solution)` et `+++ <path> (template 0.3.0-preview.1)` ne sont pas ceux de `git apply`. Un script a découpé les 1 585 lignes de sortie par fichier, puis `patch` a appliqué chaque diff. Les cinq fichiers déplacés de `Shared/Behaviors` vers `Shared/Http` étaient listés sans diff : un `diff` à la main a montré qu'ils ne différaient que par leur namespace.

**Périmètre**

- `UnifiedDiff` et `UpgradeCommand` : les en-têtes de git, sens inchangé (`-` dans la solution, `+` dans le template), la version du template dite une fois dans le titre de la liste et non plus dans chaque en-tête. Un fichier sans fin de ligne finale porte `\ No newline at end of file`, comme git.
- Déplacement : diff de l'ancien fichier contre le nouveau (`diff --git a/<ancien> b/<nouveau>`), et la ligne « differs only by its namespace » quand c'est le cas.
- `Cli.Usage`, `docs/getting-started.md`, README de l'outil, `CHANGELOG.md`.
- Hors périmètre : un dossier de fichiers patch, un autre sens des diffs.

**Cas vérifiés**

- `UnifiedDiffTests` : les en-têtes, la fin de fichier sans saut de ligne, et un diff que `git apply --check` accepte sur un dépôt réel.
- `UpgradeCommandTests` : le diff d'un déplacement, la ligne du namespace seul, un déplacement qui change autre chose.
- Groupe `upgrade` : les sorties attendues mises à jour.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade
```

Contournement que Ghostline peut retirer : le script qui découpait la sortie et le `diff` à la main des fichiers déplacés.

### PB-097 : Revalider les paquets après PB-090 à PB-096 et PB-098, pour la mise à niveau de Ghostline

Statut : terminé le 05/11/2026. Reconstruction sous la même version, `0.3.0-preview.1` : rien n'est publié et aucune étiquette n'est posée (décision du mainteneur du 04/11/2026). `CHANGELOG.md` a déjà une ligne par ticket, de PB-090 à PB-096 et PB-098, rien n'y manque. Les README de l'outil et du paquet de templates nommaient déjà `hardslice-condition`, `--at-start`, la base `.hardslice/generation/` et la fusion à trois voies, et le README racine `hardslice-condition` et `--at-start`. Sa ligne de `dotnet hardslice` disait seulement qu'`upgrade` amène une solution au template de sa version : elle dit maintenant qu'il fusionne à trois voies les fichiers de l'application depuis la génération que la solution enregistre dans `.hardslice/generation/`. Le paquet de templates reconstruit porte le paragraphe « Reading the aggregates of another module » de `HS012.md` (PB-098) et le template `hardslice-condition`. Aucun défaut trouvé : ni le code, ni le template, ni l'outil ne changent.

Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1400 tests verts), paquets reconstruits dans `artifacts/packages` sur ce commit, `scripts/verify-published.sh 0.3.0-preview.1 <dossier> --source artifacts/packages` vert, CI verte sur `ci/pb-097`, chaque groupe de `scripts/test-template.sh` compris, avant que `main` soit poussée.

Essai de `dotnet hardslice upgrade` sur un clone jetable de Ghostline (commit `5f5d22b`, mis à niveau une première fois sur les paquets de PB-088 par `d78ba83`), dans un dossier du bloc-notes de la session, avec le home de `isolate_dotnet_cli_home` et un `NUGET_PACKAGES` à lui, donc sans aucun cache de la construction précédente, le `nuget.config` de Ghostline servant les paquets de `artifacts/packages`. `dotnet tool restore` puis `dotnet hardslice upgrade` : code 3, solution sans l'exemple, sortie de PB-086 au format de PB-096 (en-têtes de git, version du template dans le titre de la liste), puis « The generation of the template is recorded in .hardslice/generation/ (51 files) ».

- Réécrits (6) : les skills `add-aggregate` et `add-slice` de `.claude/skills/` et `.agents/skills/`, `Directory.Build.targets` (`HardSliceSliceFiles`, PB-094) et `docs/rules/HS012.md` (PB-098).
- Ajoutés, mis à jour, fusionnés, supprimés, en conflit, peut-être déplacés : aucun. Sans base, rien ne se fusionne à trois voies à cette mise à niveau.
- À fusionner (7) : `AGENTS.md`, `src/Ghostline/Ghostline.csproj` (commentaire du `UserSecretsId`), `Program.cs` (modules, clé d'administration, authentification), `appsettings.Development.json` (niveaux de journal), `tests/Ghostline.IntegrationTests/AppFactory.cs` (clé de test et entrée `[AdminKey.Policy]` d'`AuthorizedClients`), `Shared/Messaging/RecurringCommand.cs` (commentaire de `IRecurringCommandCondition<TCommand>`, PB-090) et `tests/Ghostline.IntegrationTests/RecurringCommandCycles.cs` (`start`, PB-094). Le diff des cinq premiers ne retire que des lignes de Ghostline, sauf celui d'`AGENTS.md`.

Fusion d'essai sur le clone : le bloc de `RecurringCommand.cs` et celui de `RecurringCommandCycles.cs`, coupés de la sortie de leur ligne `diff --git` à la ligne `==> ` suivante, passent à `git apply` et donnent le fichier de la génération : Ghostline n'avait rien changé à ces deux fichiers. Dans `AGENTS.md`, cinq lignes du template remplacent celles de Ghostline : la ligne de `Directory.Build.targets` de la carte, les règles d'or 3 et 5, la puce « Background work » et la liste des fichiers protégés, qui nomme `.hardslice/generation/`. Les lignes de Ghostline restent (`Shared/Http` et `AdminKey`, les modules `Schedule` et `Realtime`, l'import au démarrage et la clé d'administration, la section `Ghostline`). Les quatre autres fichiers restent tels quels. `dotnet hardslice check` passe ensuite (158 tests unitaires, 91 d'architecture, 47 d'intégration), sans diagnostic HardSlice. Le résultat commité avec les 51 fichiers de `.hardslice/generation/`, une seconde `dotnet hardslice upgrade` sur le même clone sort avec le code 0 : « 0 HardSlice files rewritten, 0 files added, 0 updated, 0 merged, 0 removed, 0 conflicts to resolve, 0 files left to merge or to review », et `git status` reste vide.

Procédure de mise à niveau de Ghostline sur ce commit, par son mainteneur, sur un arbre git propre :

1. Reconstruire les paquets depuis ce commit de HardSlice (`dotnet pack` des trois projets vers `artifacts/packages`, comme le dit `CONTRIBUTING.md`), puis purger les deux caches qui serviraient la construction de PB-088 sous la même version : `dotnet nuget locals global-packages --clear` (ou les dossiers `hardslice.analyzers`, `hardslice.tool` et `hardslice.templates` de `~/.nuget/packages/`) et le fichier `hardslice.tool` de `~/.dotnet/toolResolverCache/1/`.
2. Réinstaller le template, pour que `dotnet new` connaisse `hardslice-condition` et `--at-start` : `dotnet new install artifacts/packages/HardSlice.Templates.0.3.0-preview.1.nupkg --force`.
3. Dans Ghostline : `dotnet tool restore`, puis `dotnet hardslice upgrade`. Le manifeste ne change pas. Attendu : code 3, les 6 fichiers réécrits et les 7 fichiers à fusionner ci-dessus, et `.hardslice/generation/` écrit.
4. Fusionner comme dans l'essai : `git apply` sur les blocs de `RecurringCommand.cs` et `RecurringCommandCycles.cs`, les cinq lignes du template dans `AGENTS.md` en gardant celles de Ghostline, et rien dans `Ghostline.csproj`, `Program.cs`, `appsettings.Development.json` et `AppFactory.cs`.
5. `dotnet hardslice check`, puis commiter avec `.hardslice/generation/`, que la mise à niveau ajoute et qui est protégé : la demande de fusion porte le label `hardslice-approved`. Une seconde `dotnet hardslice upgrade` sur ce commit doit sortir avec le code 0 sans rien lister.
6. Retirer les contournements ci-dessous et mettre à jour les statuts de `docs/hardslice-friction.md` (entrées fermées par PB-090 à PB-096 et PB-098).

Contournements que Ghostline peut retirer, d'après les statuts de PB-090 à PB-096 et PB-098 :

- PB-094 : `Cycles` d'`ImportScheduleCyclesTests` passe `start` au constructeur de `RecurringCommandCycles` (`new(feed.Factory, feed.Configure, start)`) au lieu de `cycles.Clock.SetUtcNow(start)`, une fois `RecurringCommandCycles.cs` repris. Essayé sur le clone : le check reste vert. Ses conditions écrites à la main ont déjà la forme que génère `hardslice-condition`.
- PB-095 : le script qui remettait les parties de Ghostline dans `AGENTS.md` et le `git log` sur chaque fichier listé, à partir de la mise à niveau suivante. Celle de ce commit enregistre la base, la suivante fusionne à trois voies.
- PB-096 : le script qui découpait la sortie par fichier avant `patch` (le bloc de chaque fichier passe à `git apply`), et le `diff` à la main d'un fichier déplacé, que la sortie compare maintenant à son nouveau chemin.
- PB-090, PB-091, PB-092, PB-093 et PB-098 : aucun. `ImportScheduleCondition` peut garder son `AsNoTracking()`, `ImportSchedule` chaîne déjà `.RequireAuthorization(AdminKey.Policy)`, les deux tests de jeton écrits à la main gardent leur forme, et la réconciliation de la phase 2 suit la lecture documentée par `HS012.md`.

**Résultat observable**

Les paquets de `artifacts/packages`, reconstruits sur ce commit, portent PB-090 à PB-096 et PB-098, la CI de la branche `ci/pb-097` est verte sur tous les groupes, et le statut de ce ticket donne à Ghostline la procédure de sa mise à niveau, essayée sur un clone jetable.

**Périmètre**

- `CHANGELOG.md` : une ligne par ticket, rien ne manque. README racine, de l'outil et du paquet de templates : `hardslice-condition`, `--at-start`, la base de `upgrade` et sa fusion. Le paragraphe de `HS012.md` sur la lecture des agrégats d'un autre module (PB-098) dans les paquets reconstruits.
- Paquets reconstruits, `scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages`.
- CI de `ci/pb-097` : chaque groupe vert, puis `main`.
- Essai sur un clone jetable de Ghostline (jamais le dépôt lui-même), dans un dossier du bloc-notes, avec le home de `isolate_dotnet_cli_home` et un `NUGET_PACKAGES` à lui, comme PB-088 : purge des caches de `CONTRIBUTING.md`, `dotnet tool restore`, `dotnet hardslice upgrade`. Attendu : sans base, la sortie de PB-086 au format de PB-096, puis `.hardslice/generation/` écrit. Une seconde mise à niveau sur le même clone, le résultat fusionné et commité, ne réécrit ni ne liste rien.
- Statut : la procédure pour Ghostline, les listes vues sur le clone, et les contournements que Ghostline peut retirer d'après les statuts de PB-090 à PB-096 et PB-098.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-097, chaque groupe vert
scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages
```

### Arbitrages validés le 06/11/2026

Pour PB-099 à PB-110, tirés des entrées du 05/11/2026 et du 06/11/2026 que `ghostline/docs/hardslice-friction.md` laisse ouvertes après la mise à niveau de Ghostline sur les paquets de PB-097 (619b84e), roadmaps 2.4 à 2.8. Validés par le mainteneur le 06/11/2026 : toutes les recommandations, sans écart. Les formes précises ci-dessous (noms d'options, de méthodes et de fichiers) suivent ces recommandations. Les tickets passent l'un après l'autre, dans l'ordre de leur numéro, et PB-110 reconstruit les paquets une seule fois, après eux.

15. **Article devant un nom généré (PB-099).** Entrées « the comment of the generated token test reads an CollectionCycle » et « an ReconciledDay again ». Les templates écrivent « an » devant chaque nom d'agrégat.
    - Décision : une tournure qui ne dépend jamais de la première lettre du nom (« the aggregate `X` », « an identifier `XId` »), et un test qui refuse « a » ou « an » devant un nom remplacé dans tout le contenu des templates.
16. **Réinstallation du template sous la même version (PB-100).** Entrée « dotnet new install --force of the same version leaves the template package registered twice ».
    - Décision : `dotnet new uninstall HardSlice.Templates`, puis `dotnet new install` sans `--force`, puis un contrôle que `dotnet new uninstall` ne liste le paquet qu'une fois. Dans `CONTRIBUTING.md` et dans la procédure de PB-110. Les procédures de PB-088 et PB-097, terminées, ne changent pas.
17. **Trois formes d'agrégat sans consigne (PB-101).** Entrées « add-aggregate has no form for an aggregate written once and never changed », « EF Core complex types for a value object are not documented » et « a bulk delete in a command is documented nowhere ».
    - Option A : trois sections de `add-aggregate`, rien de généré.
    - Option B : A, plus une option `--immutable` de `hardslice-aggregate`.
    - Décision : A. Un agrégat écrit une fois garde son jeton et son test de modèle (ils couvrent la première méthode ajoutée plus tard). Aucun diagnostic sur `ExecuteDeleteAsync`.
18. **Base de données à part pour un test (PB-102).** Entrée « a job over every eligible row and the database that the integration tests share ». Le contournement de Ghostline (chaque classe réserve des années, ses tests passent l'un après l'autre) est fragile, et un agent ne le trouve pas seul.
    - Décision : `PostgresDatabase.CreateIsolatedAsync()`, qui crée une base par `CREATE DATABASE ... TEMPLATE` depuis une base modèle migrée une fois par exécution, et qu'`AppFactory` accepte comme le conteneur partagé. Ticket à part, avant PB-103, pour que la consigne de PB-103 le nomme.
19. **Consignes de `add-slice` et carte du projet (PB-103).** Entrées « nothing says whether a command may create a second aggregate in its transaction », « no documented place for the work a system command shares with its administration twin », « no guidance for the test data of a module that reads two other modules », « a job over every eligible row » (sa phrase) et « no allowed folder of Shared for a store outside the database ».
    - Décision : les formes que Ghostline a choisies deviennent la consigne. Une commande écrit plusieurs agrégats de son module dans sa transaction quand ils doivent valider ensemble, sinon un événement de domaine et sa réaction. Un cas d'usage partagé par deux slices (un job et un endpoint) va dans un service `internal` du contrat public du module. Les données de test partagées par les slices d'un module vont dans le dossier de test du module, et construisent les agrégats d'un autre module par leurs fabriques. Un stockage hors base partagé par plusieurs modules va dans `Shared/Persistence` : `hardslice.json` ne gagne aucun dossier.
20. **Filtre lié à la route (PB-104).** Entrée « a filtered query whose filter is a route parameter gets a 400 test that cannot happen ».
    - Décision : quand `--route` contient `{<paramètre>}`, le filtre est lié depuis la route (commentaire de l'endpoint compris), et le test du filtre absent devient le test d'une valeur que la liaison refuse (400). Pour un `string`, que la liaison ne refuse jamais, un test marqué `TODO(hardslice):` d'une valeur que le validateur refuse. Un `{nom}` de la route qui ne nomme aucun filtre est refusé (code 105).
21. **Paramètres nommés et multiples (PB-105).** Entrées « the generated tests of a command assume a field Id » et « hardslice-query --result filtered takes a single --parameter ». `dotnet new` refuse une option répétée.
    - Option A : `--parameter` répétable. Impossible avec `dotnet new`.
    - Option B : une liste dans une seule option, et un seul nom d'option pour les deux templates.
    - Décision : B. `--parameters` sur les deux templates : `id` (par défaut) ou `none` sur `hardslice-command`, ou une liste `<Name>:<Type>[,<Name>:<Type>...]` sur les deux. Le `--parameter` de `hardslice-query` devient `--parameters` : rien n'est publié, aucune compatibilité à garder. Mêmes types que le filtre de PB-070. Une liste est refusée avec `--method DELETE`, qui n'a pas de corps (code 105).
22. **Un DTO, ou 404 (PB-106).** Entrées « hardslice-command has no response a DTO, or 404 » et « hardslice-query has no result one DTO that a filter selects ».
    - Décision : `--not-found` sur `hardslice-command`, seulement avec `--response <Dto>` (refusé sinon, code 105). `--result summary` sur `hardslice-query` : un DTO nullable, `null` répondu par 404, avec `--parameters` obligatoire. Un paragraphe « A query that aggregates » dans `add-slice`. Pas de `--response <Dto>?` : le `?` est un caractère de motif du shell.
23. **Objet valeur du domaine (PB-107).** Entrée « no template for a value object of the domain ».
    - Décision : `dotnet new hardslice-value-object --module <Module> --name <Name>`, un `sealed record` dont le constructeur valide et lève `DomainException`, avec ses tests unitaires.
24. **Prouver le 409 d'une commande (PB-108).** Entrée « testing the 409 of a token conflict on a command needs a hand-written pipeline behavior ». L'exemple prouve le sien par un verrou de ligne (`CancelBookingTests`), propre à une ligne qui existe déjà.
    - Décision : `app.HoldBeforeCommit<TCommand>()` sur `AppFactory`, qui retient la commande après son handler et avant sa validation jusqu'à ce que le test la relâche. L'exemple garde son verrou de ligne. Une phrase de `add-slice` : un agrégat inchangé n'écrit rien, donc la seconde commande doit le changer pour entrer en conflit.
25. **Le cycle connu du handler (PB-109).** Entrée « the handler of a recurring command does not know the instant of its cycle ».
    - Décision : un service scoped `RecurringCycleContext` dans `Shared/Messaging`, dont `Current` (`RecurringCycle?`) est rempli par `RecurringCommandService` avant chaque envoi, et vaut `null` pour une commande arrivée autrement.
26. **Différés et écartés.**
    - `AddRecurringCommand` avec une fabrique de commande paramétrée (entrée « administration twin ») : différé en section 9. Le seul cas réel ne s'y prête pas (`ReconcileTrips` traite la veille et le jour en cours), et le service du contrat du module, documenté par PB-103, suffit.
    - Trace durable de chaque cycle d'une commande récurrente (entrée « no way to record the outcome of a cycle that fails ») : différé en section 9, avec la boîte d'envoi. Le manque réel de Ghostline est la durée de ses journaux sur Railway, une affaire d'exploitation.
    - Liste à part des diffs sans ligne du template dans `dotnet hardslice upgrade` (entrée « second run of dotnet hardslice upgrade ») : écarté. Le cas ne touche qu'une solution sans génération enregistrée, et depuis PB-095 toute solution enregistre la sienne dès sa création, Ghostline compris depuis 619b84e.

| Point | Ticket | Raison de l'ordre |
|---|---|---|
| Article devant un nom généré | PB-099 | correction seule |
| Réinstallation sous la même version | PB-100 | procédure seule, avant PB-110 qui la suit |
| Trois formes d'agrégat | PB-101 | texte seul |
| Base de données à part | PB-102 | avant PB-103, qui la nomme |
| Consignes de `add-slice` et carte du projet | PB-103 | après PB-102 |
| Filtre lié à la route | PB-104 | avant PB-105, qui touche la même post-action |
| Paramètres nommés et multiples | PB-105 | après PB-104 |
| Un DTO, ou 404 | PB-106 | après PB-105, `--result summary` prend `--parameters` |
| Objet valeur du domaine | PB-107 | template d'élément |
| 409 d'une commande | PB-108 | helper de test |
| Cycle connu du handler | PB-109 | `Shared/Messaging` |
| Paquets revalidés | PB-110 | après PB-099 à PB-109, Ghostline se met à niveau sur ce commit |

Les entrées « what worked at once » du 05/11/2026 et du 06/11/2026 et l'entrée « decision, the coverage before the traces of the collection is reconstructed » n'appellent aucun ticket.

### Critères communs à PB-099 à PB-110

- Les critères communs des sections 5 à 7 restent applicables, dont la sonde, l'entrée de `docs/item-templates.md` et la consigne de la skill de chaque template ou option ajouté, et `AGENTS.md` sous 150 lignes dans les deux variantes.
- Chaque ticket cite l'entrée de `ghostline/docs/hardslice-friction.md` qu'il ferme, et dit dans son statut le contournement que Ghostline peut retirer. Aucun ticket ne modifie le dépôt Ghostline.
- Chaque ticket ajoute sa ligne à `CHANGELOG.md`, sous `0.3.0-preview.1`.
- Vérification : `dotnet build --no-restore`, `dotnet test --no-build`, et en local les groupes de `scripts/test-template.sh` que son Acceptation nomme (`--only`), jamais le scénario complet. Chaque ticket commite sur `main` en local, son ticket à la fin du message, et pousse tous ses commits en une fois sur `ci/<ticket>` (`git push origin HEAD:ci/<ticket>`), sans attendre la CI ni pousser `main`. PB-110, dernière tâche de la série, lit la CI de chaque branche `ci/` dans l'ordre, corrige le premier rouge, puis vérifie la CI de `ci/pb-110`, qui contient toute la série, et pousse `main` (PB-111).
- Aucun ticket ne reconstruit les paquets, ne pose d'étiquette ni ne publie : PB-110 reconstruit une fois après eux.

### PB-099 : Écrire les noms générés sans article qui dépende de leur première lettre

Statut : terminé le 06/11/2026. Ferme les entrées « the comment of the generated token test reads an CollectionCycle » et « "an ReconciledDay" again, in the token test and in the converter of hardslice-entity » de `ghostline/docs/hardslice-friction.md` (arbitrage 15). Le test `Template_content_puts_no_article_a_or_an_before_a_name_that_the_template_replaces` de `TemplatePackageTests` lit, pour chaque dossier de `src/HardSlice.Templates/content/`, les noms que son `template.json` remplace (`sourceName`, chaque `replaces` et `fileRename` qui est un identifiant), puis refuse dans tous ses fichiers texte, hors `.template.config`, `bin` et `obj`, « a » ou « an » suivi d'un tel nom ou d'un nom qui en dérive (`AggregateNameId`), l'article pouvant finir une ligne de commentaire (`//`, `*`, `#`). Rouge avant la correction sur quatre endroits : les deux du constat, la même tournure coupée en fin de ligne dans le commentaire de `AggregateNameConfigurationTests.cs` (ligne 8), et `HS017.md` de `hardslice-api`, dont « a `MyApp.Shared` namespace » donnait « a Orbit.Shared » pour une application dont le nom commence par une voyelle. Ils disent maintenant « changes the aggregate AggregateName », « Stores an identifier AggregateNameId » et « a namespace under `MyApp.Shared` ». Vert après, comme `dotnet build --no-restore`, `dotnet test --no-build` (1401 tests), les groupes `sample-items,blank-items` de `scripts/test-template.sh` en local, sondes de `hardslice-aggregate` et `hardslice-entity` comprises, et chaque groupe de la CI de `ci/pb-099`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110).

**Résultat observable**

Aucun fichier généré par un template ne met « a » ou « an » devant un nom remplacé (agrégat, entité, identifiant, module, slice, événement). Un test du paquet de templates échoue si un tel article revient.

**Constat**

Ghostline, entrées du 05/11/2026 : `CollectionCycleConfigurationTests.cs`, `TripOutcomeConfigurationTests.cs` et `ReconciledDayConfigurationTests.cs` disent « changes an CollectionCycle », et le converter de `hardslice-entity` dit « Stores an ReconciledDayId as its Guid ». Sources : `hardslice-aggregate/tests/MyApp.IntegrationTests/Features/ModuleName/AggregateNameConfigurationTests.cs` (ligne 11) et `hardslice-entity/src/MyApp/Features/ModuleName/AggregateNameIdConverter.cs` (ligne 6). Un nom qui commence par une voyelle donnerait l'erreur inverse avec « a ».

**Périmètre**

- Tout le contenu de `src/HardSlice.Templates/content/`, chaque template d'élément et `hardslice-api` (exemple compris) : chaque « a » ou « an » devant un nom remplacé (`AggregateName`, `EntityName`, `ModuleName`, `SliceName`, `EventName` et leurs dérivés `...Id`, `...Dto`) réécrit en une tournure qui ne dépend pas de la première lettre, comme « the aggregate `AggregateName` » ou « an identifier `AggregateNameId` ».
- `TemplatePackageTests` : un test qui parcourt le contenu des templates et refuse `\b(a|an) <nom remplacé>`.
- Hors périmètre : les textes des diagnostics et de l'outil, qui ne génèrent rien.

**Cas vérifiés**

- Le nouveau test, rouge avant la correction sur les deux fichiers du constat, vert après.
- `probe_aggregate_template` et la sonde de `hardslice-entity` inchangées et vertes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun. Ses commentaires générés peuvent rester ou être corrigés à la main.

### PB-100 : Réinstaller le template d'une reconstruction sous la même version sans l'enregistrer deux fois

Statut : terminé le 06/11/2026. Ferme l'entrée « dotnet new install --force of the same version leaves the template package registered twice » de `ghostline/docs/hardslice-friction.md` (arbitrage 16). « Try a local build of the packages » de `CONTRIBUTING.md` installe et réinstalle le template par `dotnet new uninstall HardSlice.Templates`, `dotnet new install` sans `--force`, puis `dotnet new uninstall`, qui doit lister `HardSlice.Templates` une fois. Le paragraphe qui suit dit que le premier `uninstall` répond « is not found » à la première installation, interdit `--force`, décrit le symptôme (l'avertissement de conflit, le paquet listé deux fois, `dotnet new hardslice-api` qui peut échouer sur `Sequence contains more than one matching element`) et son correctif : `dotnet new uninstall HardSlice.Templates` jusqu'à « is not found », puis `install` sans `--force`. La phrase de la purge des caches (PB-080) renvoie à ces trois commandes. Aucun script de `scripts/` ne réinstalle sous la même version (chacun installe dans un home ou une ruche neuve) : aucun ne change. Essai à la main, SDK 10.0.401, home de `isolate_dotnet_cli_home` dans le bloc-notes, paquet `0.3.0-preview.1` de `artifacts/packages` : `install` puis `install --force` reproduit le constat (deux entrées dans `.templateengine/packages.json`, deux `HardSlice.Templates` listés, `dotnet new hardslice-api --dry-run` en échec sur `Sequence contains more than one matching element`, sans avertissement sur ce SDK). Dans un home neuf, trois réinstallations de suite selon `CONTRIBUTING.md` : le paquet listé une fois après chacune, une entrée dans `packages.json`, `dotnet new list hardslice` sans avertissement, `--dry-run` qui réussit. Dans le home à deux entrées, un seul `uninstall` les a retirées toutes deux sur ce SDK (Ghostline en a eu besoin de deux), et la même procédure a rendu une entrée. `dotnet build --no-restore` et `dotnet test --no-build` (1401 tests) verts, comme la CI de `ci/pb-100`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110).

**Résultat observable**

`CONTRIBUTING.md` réinstalle le template d'une reconstruction sous la même version par `dotnet new uninstall HardSlice.Templates`, puis `dotnet new install` sans `--force`, et dit de vérifier que `dotnet new uninstall` ne liste le paquet qu'une fois.

**Constat**

Ghostline, entrée du 05/11/2026 : après `dotnet new install artifacts/packages/HardSlice.Templates.0.3.0-preview.1.nupkg --force` (étape 2 de la procédure de PB-097, et `CONTRIBUTING.md` ligne 66), chaque template avertit d'un conflit, `dotnet new uninstall` liste `HardSlice.Templates` deux fois, et `~/.templateengine/packages.json` garde deux entrées montées sur le même fichier. Deux `dotnet new uninstall`, puis un `install` sans `--force`, ont donné une seule entrée sans avertissement.

**Périmètre**

- `CONTRIBUTING.md` : la commande de réinstallation, le contrôle, et le symptôme (l'avertissement de conflit, le paquet listé deux fois) avec son correctif, à côté de la purge des caches de PB-080.
- Les scripts du dépôt qui réinstallent le template sous la même version (`scripts/`), s'il y en a, suivent la même forme.
- Hors périmètre : les statuts de PB-088 et PB-097, terminés.

**Cas vérifiés**

- À la main, dans un home isolé (`isolate_dotnet_cli_home`) : deux réinstallations de suite selon `CONTRIBUTING.md`, puis `dotnet new uninstall` liste le paquet une fois et `dotnet new list hardslice` n'avertit d'aucun conflit. Le résultat est écrit dans le statut.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
```

Contournement que Ghostline peut retirer : aucun. Sa prochaine mise à niveau suit la procédure de PB-110, qui reprend celle-ci.

### PB-101 : Documenter un agrégat écrit une fois, un objet valeur dans la ligne de son entité, et une suppression en masse

Statut : terminé le 06/11/2026. Ferme les entrées « add-aggregate has no form for an aggregate written once and never changed », « EF Core complex types for a value object are not documented » et « a bulk delete in a command is documented nowhere » de `ghostline/docs/hardslice-friction.md` (arbitrage 17, option A). Texte seul. `add-aggregate` a trois sections de plus, avant « Never ». « An aggregate that never changes », après « Concurrent changes » : le jeton `Version` et `<Aggregate>ConfigurationTests` gardés tels que générés, qui couvrent la première méthode ajoutée plus tard, une phrase à mettre dans le commentaire du jeton, aucune méthode de changement ni test du 409 avant cette méthode, un index unique pour une seule ligne par clé. « Rows deleted in bulk », après « Children written in bulk » : `ExecuteDeleteAsync` supprime des lignes et non des agrégats (ni méthode, ni règle, ni événement, ni jeton, une commande concurrente qui ne trouve plus la ligne répond 409), la règle de la purge dans le domaine, la transaction de la commande, des lots dont la taille est une constante du handler, les enfants d'abord (la cascade de `hardslice-entity` les supprimerait dans l'instruction des racines, qui ne compte que les racines), seulement les agrégats du module (HS012), les comptes vérifiés par le domaine, une différence levant `DomainException` et annulant la transaction, avec un exemple de handler et le test d'intégration attendu. « A value object stored in the row of its entity », avant « Mapping private fields » : `ComplexProperty` avec une méthode de mapping partagée par deux propriétés, les colonnes `<Property>_<Field>` et `HasColumnName`, le constructeur privé par lequel EF Core lit la ligne (une règle durcie plus tard ne refuse aucune ligne déjà stockée), le `null!` du constructeur de réhydratation, et les champs privés préférés pour une autre forme stockée ou une collection. Une ligne de plus dans « Never » (suppression en masse des lignes d'un autre module, par une connexion à soi, ou sans contrôle des comptes), et la description de la skill nomme les trois cas. L'étape 1 de « Changing the database » d'`AGENTS.md` y renvoie en une phrase (même nombre de lignes, sous 150 dans les deux variantes), et `HS012.md` ajoute après sa phrase sur `ExecuteDelete` qu'une commande supprime en masse les lignes de son propre module comme le dit « Rows deleted in bulk ». Le test `Agent_guidance_says_how_to_keep_an_aggregate_written_once_map_a_value_object_in_its_row_and_delete_rows_in_bulk` de `TemplatePackageTests` vérifie les trois titres avant « Never », leurs phrases clés, la phrase d'`AGENTS.md` dans les deux variantes, celle de `HS012.md`, et qu'aucun fichier de `hardslice-aggregate` ne nomme une option `immutable`. La copie `.agents/` est vérifiée par le test du paquet, qui la compare à sa source. Vert : `dotnet build --no-restore`, `dotnet test --no-build` (1403 tests), les groupes `sample,blank` de `scripts/test-template.sh` en local, et chaque groupe de la CI de `ci/pb-101`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : aucun, `CollectionCycle`, `FeedRead` et `ArchiveObservations` ont déjà la forme documentée.

**Résultat observable**

`add-aggregate` a trois sections de plus :

- « An aggregate that never changes » : une trace, une entrée de journal ou une mesure garde le jeton `Version` et son test de modèle, qui couvrent la première méthode ajoutée plus tard. Le test du 409 attend cette méthode.
- « A value object stored in the row of its entity » : `builder.ComplexProperty(entity => entity.Property, ...)`, les noms de colonnes qu'il donne (`<Property>_<Field>`), la construction par un constructeur privé, et quand préférer les champs privés de « Mapping private fields ».
- « Rows deleted in bulk » : une rétention ou une purge supprime par `ExecuteDeleteAsync` dans la transaction de sa commande, par lots dont la taille est une constante du handler, les enfants d'abord, seulement des agrégats de son module (HS012). La règle qui décide de ce qui est purgé vit dans le domaine, et le nombre de lignes supprimées est vérifié contre elle, une différence annulant la transaction. `ExecuteDeleteAsync` ne passe ni par les méthodes de l'agrégat ni par son jeton : la consigne le dit.

**Constat**

Ghostline, entrées du 05/11/2026 et du 06/11/2026 : `CollectionCycle`, écrit une fois et jamais changé, a reçu le jeton, son commentaire sur le 409 et son test, sans consigne sur ce qu'il faut garder. `FeedRead`, objet valeur tenu deux fois par `CollectionCycle`, est mappé par `ComplexProperty` sans aucun diagnostic, alors que `add-aggregate` ne montre que les champs privés, qui auraient demandé douze champs. `ArchiveObservations` supprime environ 8 000 `ObservedTrips`, 300 000 `TripObservations` et 2 880 traces par jour purgé par `ExecuteDeleteAsync` par lots de 1 000, `ObservationArchive.Verify` et `RecordPurge` portant la règle et le contrôle des comptes : aucune consigne ne le dit, et `HS012.md` ne nomme `ExecuteDelete` que pour l'interdire sur un autre module.

**Périmètre**

- La skill `add-aggregate` (copies `.claude/` et `.agents/`) : les trois sections, avec un exemple court pour chacune.
- `AGENTS.md`, seulement si une demi-phrase de « Changing the database » doit renvoyer aux sections, sous 150 lignes dans les deux variantes.
- `HS012.md` : la phrase sur `ExecuteDelete` renvoie à « Rows deleted in bulk » pour son propre module.
- Hors périmètre : une option `--immutable`, un diagnostic sur `ExecuteDeleteAsync`, une aide de suppression en masse dans `Shared/Persistence`.

**Cas vérifiés**

- `TemplatePackageTests` : les trois titres de section dans `add-aggregate`, copie `.agents/` comprise.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : aucun. `CollectionCycle`, `FeedRead` et `ArchiveObservations` ont déjà la forme documentée.

### PB-102 : Donner à un test d'intégration une base de données à lui

Statut : terminé le 06/11/2026. Ferme la partie « helper » de l'entrée « a job over every eligible row and the database that the integration tests share » de `ghostline/docs/hardslice-friction.md` (arbitrage 18). PB-103 en écrit la consigne. `PostgresDatabase` du template crée à la demande, une fois par exécution, une base modèle `isolated_model` migrée sans pool de connexions (aucune session ne reste ouverte sur elle, ce que `CREATE DATABASE ... TEMPLATE` exige), et `CreateIsolatedAsync()` rend une `IsolatedDatabase` (`IAsyncDisposable`, `Name`, `ConnectionString`, `CreateDbContext()`) copiée d'elle sous le nom `isolated_<guid>`. Sa suppression vide le pool Npgsql de la base, puis la supprime par `DROP DATABASE ... WITH (FORCE)`, même si l'application garde des connexions. `AppFactory` a un second constructeur qui prend une `IsolatedDatabase` : le même `ConfigureWebHost` (environnement `IntegrationTests`, services hébergés retirés), seule la chaîne de connexion change. Le commentaire de `PostgresDatabase` dit quand s'en servir (le code d'un test qui travaille sur toutes les lignes d'une règle : purge, rétention, rattrapage) et comment. L'exemple ne s'en sert pas. `Shared/Persistence/IsolatedDatabaseTests.cs`, présent dans les deux variantes : deux bases créées en parallèle sont migrées et ne voient ni les lignes l'une de l'autre ni celles de la base partagée, qui ne voit pas les leurs (table de sonde hors modèle, comme `TransactionBehaviorTests`), et une `AppFactory` sur une base isolée lit `current_database()` de cette base, dans l'environnement des tests, puis la base n'existe plus dans `pg_database` après sa suppression. Les deux tests s'ajoutent à la liste des tests de fondation que le groupe `blank` de `scripts/test-template.sh` exige. Temps mesuré sur le VPS, 21 créations suivies de leur suppression : environ 30 ms par création (29 à 37 ms) et 15 ms par suppression, et 420 ms pour la première, qui crée et migre la base modèle (exemple avec ses migrations). Vert : `dotnet build --no-restore`, `dotnet test --no-build` (1405 tests), les groupes `sample,blank` de `scripts/test-template.sh` en local, et chaque groupe de la CI de `ci/pb-102`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer, une fois sur cette version du template : les années réservées 2091 à 2099 des tests d'`ArchiveObservations` et leur classe unique, chaque test prenant sa base par `await using var isolated = await database.CreateIsolatedAsync()` et `new AppFactory(isolated)`.

**Résultat observable**

Un test d'intégration qui travaille sur toutes les lignes qui répondent à une règle (purge, rétention, rattrapage) appelle `await database.CreateIsolatedAsync()` et reçoit une base migrée à lui, dans le même conteneur, qu'`AppFactory` accepte comme le conteneur partagé et qui est supprimée à la fin du test. Créer une base ne refait pas les migrations : elle est copiée d'une base modèle migrée une fois par exécution (`CREATE DATABASE ... TEMPLATE`).

**Constat**

Ghostline, entrée du 06/11/2026 : `PostgresDatabase` est un conteneur pour toute l'exécution, et les tests s'isolent « en créant leurs propres lignes ». La purge d'`ArchiveObservations` archive chaque jour figé depuis plus de 30 jours, quel que soit le test qui l'a créé. Les tests réservent les années 2091 à 2099, vivent dans une seule classe pour passer l'un après l'autre, et le bucket n'échoue que pour les clés de l'année du test.

**Périmètre**

- `tests/MyApp.IntegrationTests/PostgresDatabase.cs` du template : la base modèle, migrée une fois à la demande, et `CreateIsolatedAsync()`, qui rend une base à supprimer (`IAsyncDisposable`) avec sa chaîne de connexion et son `CreateDbContext()`.
- `AppFactory` : un constructeur qui prend cette base, avec le même comportement que celui de `PostgresDatabase` (même environnement, mêmes services hébergés retirés).
- Le commentaire de `PostgresDatabase` dit quand s'en servir. L'exemple ne s'en sert pas : aucun de ses tests ne balaie toutes les lignes.
- Hors périmètre : un conteneur par test, la consigne de `add-slice` (PB-103).

**Cas vérifiés**

- Un test du template, dans les deux variantes : deux bases isolées créées en parallèle ne voient pas les lignes l'une de l'autre ni celles de la base partagée, et une base est supprimée à la fin.
- Le temps de création d'une base isolée, mesuré et écrit dans le statut.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : les années réservées des tests d'`ArchiveObservations` et leur classe unique, remplacées par une base isolée par test.

### PB-103 : Dire dans `add-slice` et la carte du projet où vont les cas que Ghostline a rencontrés dans les phases 2.5 à 2.8

Statut : terminé le 06/11/2026. Ferme les entrées « nothing says whether a command may create a second aggregate in its transaction », « no documented place for the work a system command shares with its administration twin », « no guidance for the test data of a module that reads two other modules », « a job over every eligible row and the database that the integration tests share » (sa consigne, la partie « helper » fermée par PB-102) et « no allowed folder of Shared for a store outside the database, such as a bucket » de `ghostline/docs/hardslice-friction.md` (arbitrage 19). Texte seul. `add-slice` gagne quatre sections, avant « Protected endpoints », que les étapes 6 et 7 nomment. « Several aggregates in one command » : une commande crée ou change plusieurs agrégats de son module dans sa transaction quand ils doivent valider ensemble (la trace d'une collecte et la fusion qu'elle décrit), et préfère un événement de domaine et sa réaction pour une conséquence qu'un autre cas d'usage possède. Elle rappelle que la réaction tourne dans la même transaction, avant la validation, et qu'un changement qui doit pouvoir échouer seul ou suivre plus tard n'a pas encore de mécanisme : l'agent s'arrête et le dit. Un agrégat d'un autre module s'écrit par son module, comme le dit `HS012.md`. « One use case behind two triggers » : le travail qu'un job et son endpoint d'administration partagent va dans une classe `internal sealed` directement dans `Features/<Module>/`, nommée d'après le cas d'usage, enregistrée en scoped par `Add<Module>Module`, avec un commentaire qui nomme ses slices, sans `SaveChangesAsync` ni envoi de requête, et avec les `AsNoTracking()` d'un handler, qu'aucune règle ne vérifie pour elle. « Test data shared by the slices of a module » : `tests/MyApp.IntegrationTests/Features/<Module>/<Name>Scenario.cs`, qui construit les agrégats d'un autre module par leurs fabriques et leurs méthodes, jamais en SQL. « The tests of a job over every row that matches a rule » : chaque test prend sa base par `database.CreateIsolatedAsync()` et `new AppFactory(isolated)`, que `RecurringCommandCycles` accepte, sans plage de dates réservée ni classe unique. La description de la skill cite ces cas. La ligne de `Shared/Persistence/` de la carte d'`AGENTS.md` et le tableau de `HS017.md` (et son option 4) disent que ce dossier tient aussi les stockages hors base que plusieurs modules utilisent, comme un stockage de fichiers ou d'objets, et `HS017.md` qu'un stockage d'un seul module va dans ce module. La règle d'or 2 nomme le service du contrat. Le commentaire d'`AppFactory` donne à chaque instance sa propre copie d'un tel stockage. `hardslice.json` ne change pas. `AGENTS.md` reste à 142 et 149 lignes (lignes changées, aucune ajoutée). Le test `Agent_guidance_says_where_a_second_aggregate_a_shared_use_case_shared_test_data_and_a_store_outside_the_database_go` de `TemplatePackageTests`, dans les deux variantes, vérifie chaque section et son lien depuis les étapes, la règle d'or 2, la ligne de la carte, `AGENTS.md` sous 150 lignes, `HS017.md`, le commentaire d'`AppFactory` et les dossiers inchangés de `hardslice.json`. La copie `.agents/` est vérifiée par le test du paquet. Vert : `dotnet build --no-restore`, `dotnet test --no-build` (1407 tests), les groupes `sample,blank` de `scripts/test-template.sh` en local, et chaque groupe de la CI de `ci/pb-103`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : aucun. `ServiceDayReconciler`, `ServiceDayScenario`, `IArchiveBucket` dans `Shared/Persistence` et la transaction de `CollectRealtimeFeeds` ont la forme documentée. La ligne que Ghostline a ajoutée à la carte de son `AGENTS.md` se fusionne avec celle du template à la mise à niveau.

**Résultat observable**

- `add-slice` dit qu'une commande crée ou change plusieurs agrégats de son module dans sa transaction quand ils doivent valider ensemble (une trace et la fusion qu'elle décrit), et qu'elle préfère un événement de domaine et sa réaction quand le second peut échouer ou suivre plus tard. Un agrégat d'un autre module s'écrit toujours par son module (HS012).
- `add-slice` dit où va un cas d'usage que deux slices partagent derrière deux déclencheurs (une commande système planifiée et un endpoint d'administration) : un service `internal` du contrat public du module, enregistré par le module, nommé d'après le cas d'usage, avec un commentaire qui nomme les slices qui l'utilisent. HS006 ne vérifie pas ses lectures : la consigne demande les mêmes `AsNoTracking()` que dans un handler.
- `add-slice` dit où vont les données de test partagées par les slices d'un module : `tests/MyApp.IntegrationTests/Features/<Module>/<Name>Scenario.cs`, qui construit les agrégats d'un autre module par leurs propres fabriques.
- `add-slice` dit qu'un test d'un job qui balaie toutes les lignes d'une règle prend une base à lui, `database.CreateIsolatedAsync()` (PB-102).
- La carte du projet d'`AGENTS.md` dit que `Shared/Persistence/` tient aussi les stockages hors base que plusieurs modules utilisent, comme un stockage de fichiers ou d'objets. Le commentaire d'`AppFactory` dit de donner à chaque instance sa propre copie d'un tel stockage.

**Constat**

Ghostline, entrées du 05/11/2026 et du 06/11/2026 : `CollectRealtimeFeeds` crée un `CollectionCycle` dans la transaction de sa fusion, sans règle ni consigne. `ReconcileTrips` et `ReconcileServiceDay` partagent 150 lignes par `ServiceDayReconciler`, service `internal` du contrat de `Reliability`. `ServiceDayScenario.cs` construit les agrégats de `Schedule` et `Realtime` par `ScheduleVersion.Import`, `ObservedTrip.FirstSeen` et `CollectionCycle.Record`. `IArchiveBucket`, utilisé par `Schedule` et `Realtime`, vit dans `Shared/Persistence`, et `AppFactory` donne à chaque instance son dossier (`Archive:Path`). Chaque fois, la place a été devinée.

**Périmètre**

- La skill `add-slice` (copies `.claude/` et `.agents/`) : les quatre consignes.
- `AGENTS.md` du template : la ligne de `Shared/Persistence/` de la carte, et une demi-phrase de la règle d'or 2 si elle doit nommer le service du contrat, sous 150 lignes dans les deux variantes.
- `HS017.md` : le rôle de `Shared/Persistence` dit de la même façon. `hardslice.json` ne change pas.
- Le commentaire d'`AppFactory`.
- Hors périmètre : `AddRecurringCommand` avec une fabrique de commande (section 9), un diagnostic sur un service du contrat qui écrit.

**Cas vérifiés**

- `TemplatePackageTests` : chaque consigne dans `add-slice`, copie `.agents/` comprise, la ligne de la carte, `AGENTS.md` sous 150 lignes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : aucun. `ServiceDayReconciler`, `ServiceDayScenario`, `IArchiveBucket` et la transaction de `CollectRealtimeFeeds` ont la forme documentée. La ligne que Ghostline a ajoutée à la carte de son `AGENTS.md` se fusionne avec celle du template à la mise à niveau.

### PB-104 : Générer un filtre lié à la route avec son vrai test

Statut : terminé le 06/11/2026. Ferme l'entrée « a filtered query whose filter is a route parameter gets a 400 test that cannot happen » de `ghostline/docs/hardslice-friction.md` (arbitrage 20). Le `template.json` de `hardslice-query` joint le filtre et la route (`FilterRouteProbe`, `Nom|route`) et y cherche par référence arrière insensible à la casse un `{<filtre>}`, contrainte (`{Date:datetime}`) et marque optionnelle (`{date?}`) comprises (`RouteNamesFilter`, `FilterIsInRoute`). Le commentaire de la requête et celui de l'endpoint disent alors que le filtre vient de la route (« [AsParameters] binds Date from the parameter {date} of the route »). Les tests mettent la valeur du filtre à la place de son paramètre (`RouteWith(value)`, `Route.Replace("{date}", ...)`), et le test « Rejects a request without its filter » cède la place à celui d'une valeur que la liaison refuse (`Rejects_a_filter_that_its_binding_cannot_read_before_its_handler`, `/days/not-a-date`, 400 de `BadRequestExceptionHandler`, une valeur refusée par type), à celui d'une valeur que la contrainte de la route refuse (404, `Does_not_match_a_filter_that_its_route_constraint_refuses`), ou, pour un `string`, à celui d'une valeur que le validateur refuse, marqué `TODO(hardslice):` jusqu'à ce que le validateur ait la règle de son format. Un autre paramètre de la route avec `--result filtered` (`{day}`, `{roomId:guid}` à côté du filtre, `{dateFrom}`) est refusé avec le code 105 sans rien créer, en nommant le paramètre (`refuseRouteParameterWithoutFilter`). `add-slice`, `docs/item-templates.md` et les descriptions des options le disent. `TemplatePackageTests` vérifie les motifs sur dix routes, les valeurs refusées par type et les trois formes du test. La sonde `probe_route_filters` de `scripts/test-template.sh`, dans `sample-items` et `blank-items`, couvre les trois refus (code 105, rien de créé), un filtre `DateOnly` sur `day-readings/{date}` (le 400 de `not-a-date` vert dès la génération), le même sous contrainte (`dated-readings/{Date:datetime}`, 404 vert), un `string` sur `week-readings/{week}` (marqueur à compléter), l'échec du check sur les seuls tests `TODO(hardslice):`, puis le check vert après complétion, la règle d'une semaine ajoutée au validateur du `string`. Verts : `dotnet build --no-restore`, `dotnet test --no-build` (1418 tests), les groupes `sample-items,blank-items` en local et chaque groupe de la CI de `ci/pb-104`. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : aucun, ses deux slices ont déjà les tests que le template génère maintenant.

**Résultat observable**

`dotnet new hardslice-query --result filtered --route 'days/{date}' --parameter Date:DateOnly` génère un filtre lié depuis la route, un commentaire d'endpoint qui le dit, et un test d'intégration d'une valeur que la liaison refuse (`/days/not-a-date`, 400) à la place du test « Rejects a request without its filter ». Pour un filtre `string`, que la liaison ne refuse jamais, le test est celui d'une valeur que le validateur refuse, marqué `TODO(hardslice):`. Un `{nom}` de `--route` qui ne nomme aucun filtre est refusé avec le code 105.

**Constat**

Ghostline, entrée du 05/11/2026 : `GetDayReliability` (`--route 'days/{date}' --parameter Date:DateOnly`) et `GetWeeklyBulletin` (`--route 'weeks/{week}' --parameter Week:string`). `[AsParameters]` lie bien le filtre depuis la route, mais le test généré appelle la route avec `{date}` littéral : sans le paramètre, la route ne correspond pas (405, `POST /reliability/days` existant). Le commentaire parle encore de « ?date= ». Une date invalide est refusée par la liaison (`BadHttpRequestException`) avant le validateur.

**Périmètre**

- La post-action de `hardslice-query` : la détection de `{<paramètre>}` dans `--route` (insensible à la casse, contrainte de route comprise), le refus d'un nom inconnu, le commentaire et le test.
- `add-slice` et `docs/item-templates.md` : un filtre de la route.
- Hors périmètre : plusieurs filtres (PB-105), une commande à paramètre de route.

**Cas vérifiés**

- La sonde de `hardslice-query` : un filtre `DateOnly` lié à la route (test de la valeur refusée vert après complétion), un filtre `string` lié à la route (marqueur à compléter), un `{inconnu}` refusé avec le code 105 sans rien créer.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun. Ses deux slices ont déjà les tests que le template génère maintenant.

### PB-105 : Nommer et multiplier les paramètres d'une commande et d'une requête avec `--parameters`

Statut : terminé le 06/11/2026. Ferme les entrées « the generated tests of a command assume a field Id » et « hardslice-query --result filtered takes a single --parameter » de `ghostline/docs/hardslice-friction.md` (arbitrage 21, option B). `--parameters` devient un texte dans les deux templates : `id` (par défaut) et `none` gardent les formes d'une commande, une liste `<Name>:<Type>[,...]` nomme les champs d'une commande ou les filtres d'une requête, avec la table de types du filtre de PB-070. Le `template.json` de chaque template vérifie la liste par des symboles générés (`ParametersIsWellFormed`, `ParameterTypesAreKnown`, `ParametersHaveDuplicate` par référence arrière insensible à la casse) et en tire, par des étapes `regex` successives, les déclarations du record (`DateOnly? From, DateOnly? To`), les règles du validateur (`NotEmpty` pour un `string`, `NotNull` sinon), les valeurs d'exemple et les `null` des tests, les assertions du test unitaire et les clés du 400 (`["serviceDate", "note"]`, en camelCase comme `JsonNamingPolicy.CamelCase`). Une commande à liste a ses champs, son validateur, ses tests unitaires, son test d'une commande valide et son 400. Une requête filtrée lie depuis la route chaque filtre que `--route` nomme (liaison, contrainte ou validateur, comme PB-104, un `[InlineData]` par filtre dans des tests `[Theory]`), et lit les autres de la chaîne de requête (`QueryString`, test « Rejects a request without its filters »). `RouteWith(filter, value)` met une valeur valide à la place de chaque filtre de la route, ou la valeur du cas. Refusés avec le code 105 sans rien créer : une liste avec `--method DELETE` (`refuseParametersWithDelete`), un nom en double, un type inconnu, un nom qui n'est pas en PascalCase, et une liste avec `--every` ou `--daily-at`. L'ancien `--parameter` de `hardslice-query` n'existe plus (`'--parameter' is not a valid option`). `add-slice`, la ligne de l'étape 2 d'`AGENTS.md`, `docs/item-templates.md`, les deux README et les descriptions des options le disent. `TemplatePackageTests` vérifie les motifs, les types et leurs valeurs, les clés JSON, les refus et seize routes de filtres. Dans `scripts/test-template.sh`, `probe_command_fields` couvre les cinq refus (code 105) et une commande `--parameters ServiceDate:DateOnly,Note:string` verte après complétion, `probe_query_template` les refus de `--parameters` et de l'ancien `--parameter`, et `probe_route_filters` une quatrième requête `--route 'day-readings/{date}/rooms' --parameters Date:DateOnly,RoomId:Guid`, verte après complétion. Verts : `dotnet build --no-restore`, `dotnet test --no-build` (1445 tests), les groupes `sample-items,blank-items,names` en local et chaque groupe de la CI de `ci/pb-105`. Ligne ajoutée à `CHANGELOG.md`, dont les deux lignes qui citaient `--parameter` passent à `--parameters`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : aucun, ses slices gardent leur forme et la suivante se génère avec `--parameters`. `AGENTS.md` de Ghostline, s'il cite `--parameter`, suit à la fusion.

**Résultat observable**

- `dotnet new hardslice-command --parameters ServiceDate:DateOnly` génère la commande avec ce champ, une règle du validateur, son test unitaire et la clé `ServiceDate` dans le test d'intégration du 400. `--parameters id` (par défaut) et `--parameters none` gardent leur forme.
- `dotnet new hardslice-query --result filtered --parameters From:DateOnly,To:DateOnly` génère les deux filtres, chacun avec sa règle `NotNull`, son test du validateur et sa clé dans le test du 400.
- Le `--parameter` de `hardslice-query` devient `--parameters`. Une liste est refusée avec `--method DELETE` (code 105), comme un nom en double, un type inconnu ou un nom qui n'est pas en PascalCase.

**Constat**

Ghostline, entrées du 05/11/2026 : les tests générés par `hardslice-command` remplissent et vident un champ `Id`, réécrits pour `ReconcileServiceDayCommand(DateOnly? ServiceDate)`. `--parameter From:DateOnly --parameter To:DateOnly` est refusé par `dotnet new` (« expects a single argument but 2 were provided »), et `--parameter From:DateOnly,To:DateOnly` par la post-action. `GetRouteRanking` et `GetRouteReliability` ont reçu `To` et `RouteId` à la main.

**Périmètre**

- `hardslice-command` : `--parameters` passe d'un choix (`id`, `none`) à un texte (`id`, `none` ou une liste), validé par la post-action, avec la même table de types que le filtre de PB-070 et ses valeurs d'exemple dans les tests.
- `hardslice-query` : `--parameters` à la place de `--parameter`, en liste, pour `--result filtered`, et un filtre de la route (PB-104) pour chaque élément de la liste qui en est un.
- `add-slice`, `AGENTS.md` (la ligne de l'étape 2 d'« Adding a slice », sous 150 lignes), `docs/item-templates.md`, les README.
- Hors périmètre : un paramètre de route pour une commande.

**Cas vérifiés**

- La sonde de `hardslice-command` : une liste de deux champs, verte après complétion, `id` et `none` inchangés, les refus (DELETE, doublon, type inconnu) avec le code 105.
- La sonde de `hardslice-query` : deux filtres, l'un lié à la route, verte après complétion, et l'ancien nom `--parameter` refusé.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items,names
```

Contournement que Ghostline peut retirer : aucun. Ses slices gardent leur forme, la suivante se génère avec `--parameters`. `AGENTS.md` de Ghostline, s'il cite `--parameter`, suit à la fusion.

### PB-106 : Répondre un DTO, ou 404, depuis une commande et une requête qui agrège

Statut : terminé le 06/11/2026. Ferme les entrées « hardslice-command has no response "a DTO, or 404" » et « hardslice-query has no result "one DTO that a filter selects", for a query that aggregates » de `ghostline/docs/hardslice-friction.md` (arbitrage 22). `hardslice-command` prend `--not-found` : avec `--response <Dto>`, la commande est `ICommand<<Dto>?>`, son handler rend `null` quand l'agrégat manque (le message de son `NotImplementedException` le dit), son endpoint répond `Results<Ok<Dto>, NotFound>` dans ses quatre formes (corps, ou `Id` de la route d'un `DELETE`, avec ou sans `--require`), la ligne d'enregistrement nomme `<Dto>?`, et le test `Returns_404_when_its_aggregate_does_not_exist` envoie une commande valide sur une base à part (`database.CreateIsolatedAsync()`) pour une liste de champs, ou un nouvel identifiant avec `--parameters id`. Trois refus, code 105 : sans DTO (`--response id` ou `none`), pour une commande système (`--endpoint none`, `--every`, `--daily-at`) et avec `--parameters none`. `hardslice-query` prend `--result summary`, `--parameters` obligatoire (refusé sans, code 105) : la requête rend `<Dto>?`, `<Dto>(int Count)` par défaut, ses filtres reprennent la lecture, la liaison par la route, le validateur et les tests de `--result filtered`, son handler fait `GroupBy(aggregate => 1).Select(group => new <Dto>(group.Count())).SingleOrDefaultAsync()` après le marqueur `TODO(hardslice):` du `Where`, son endpoint répond `Results<Ok<T>, NotFound>`, et ses tests du DTO et du 404 tournent chacun sur une base à part. `add-slice` nomme `--not-found` et `--result summary` à l'étape 4 et la complétion d'un résumé à l'étape 6, et gagne la section « A query that aggregates » : `GroupBy(...).Select(group => group.Count(predicate))` traduit en `count(*) FILTER (WHERE ...)`, jamais les lignes chargées pour les compter en mémoire, le comptage partagé par plusieurs requêtes en extension d'`IQueryable` dans le contrat du module (sur le modèle de `ReliabilityFigures.CountBy`), l'index couvrant `IncludeProperties` d'une lecture par période, et les tests sur une base à part. `AGENTS.md` (une ligne modifiée, aucune ajoutée), `docs/item-templates.md`, les README racine et du paquet de templates et `CHANGELOG.md` suivent. Tests : `TemplatePackageTests` gagne `Command_item_template_answers_a_null_dto_with_404_with_not_found` et `Query_item_template_computes_a_summary_on_the_aggregates_that_its_filters_select_and_answers_404_when_they_select_none`, et ses comptes de refus, de branches et d'enregistrements suivent. La sonde `probe_not_found_results`, dans `sample-items` et `blank-items`, vérifie les six refus avec le code 105, génère `--response <Dto> --not-found` avec une liste de champs et avec `--method DELETE`, puis `--result summary --parameters From:DateOnly,To:DateOnly`, voit le check échouer sur les seuls tests marqués et les 404 des handlers pas encore écrits (le 404 du résumé passe dès la génération), puis passer après la complétion de référence : un handler qui rend un DTO quand un agrégat existe et `null` sinon, un résumé qui compte l'agrégat stocké. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1447 tests) et `scripts/test-template.sh --only sample-items,blank-items` en local, commits poussés sur `ci/pb-106` sans attendre sa CI (PB-111). Paquets non reconstruits (PB-110).

**Résultat observable**

- `dotnet new hardslice-command --response ReconciledDayDto --not-found` génère `ICommand<ReconciledDayDto?>`, un endpoint `Results<Ok<ReconciledDayDto>, NotFound>` et le test du 404. `--not-found` est refusé sans `--response <Dto>` (code 105).
- `dotnet new hardslice-query --result summary --parameters From:DateOnly,To:DateOnly` génère `IQuery<<Slice>Dto?>`, un handler marqué `TODO(hardslice):` qui calcule un DTO sur les agrégats filtrés et rend `null` quand il n'y a rien, un endpoint `Results<Ok<T>, NotFound>`, le test du 404 et celui du 400. `--parameters` est obligatoire avec `summary`.
- `add-slice` a un paragraphe « A query that aggregates » : `GroupBy(...).Select(group => group.Count(predicate))` traduit en SQL (`count(*) FILTER (WHERE ...)`), jamais un chargement des lignes pour les compter en mémoire, le comptage partagé par plusieurs requêtes dans le contrat du module, un index couvrant (`IncludeProperties`) pour une lecture par période.

**Constat**

Ghostline, entrées du 05/11/2026 : `ReconcileServiceDay` répond les chiffres du jour ou 404, écrit à la main (requête nullable, endpoint, test du 404). Les quatre requêtes des chiffres du site répondent un DTO calculé par `GROUP BY`, trois avec un 404 : avec `--result filtered`, seuls le validateur, ses tests et le test du 400 sont restés.

**Périmètre**

- `hardslice-command` : `--not-found`, et ses refus.
- `hardslice-query` : `--result summary`, son handler, son endpoint, ses tests et ses refus.
- `add-slice`, `AGENTS.md` (sous 150 lignes), `docs/item-templates.md`, les README.
- Hors périmètre : un `--response <Dto>?`.

**Cas vérifiés**

- La sonde de `hardslice-command` : `--response <Dto> --not-found`, vert après complétion, et le refus sans DTO.
- La sonde de `hardslice-query` : `--result summary` avec deux filtres, vert après complétion (le 404 et un DTO calculé par `GroupBy`), et le refus sans `--parameters`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun. `ReconcileServiceDay` et les quatre requêtes ont déjà la forme générée, et `ReliabilityFigures` celle du paragraphe.

### PB-107 : Générer un objet valeur du domaine avec `dotnet new hardslice-value-object`

Statut : terminé le 06/11/2026. Ferme l'entrée « no template for a value object of the domain » de `ghostline/docs/hardslice-friction.md` (arbitrage 23). Le template `hardslice-value-object` (`--module`, `--name`) génère `src/<App>.Domain/<Module>/<Name>.cs`, un `sealed record` sans setter dont le constructeur prend un `decimal value` (porté par `Value`) et lève `DomainException` sur une valeur négative, règle marquée `TODO(hardslice):`, et `tests/<App>.Tests/Domain/<Module>/<Name>Tests.cs` (une valeur valide et son égalité, une valeur refusée). Ses tests passent tels que générés : la vérification échoue sur le seul marqueur de la règle. Il refuse, avec le code 105, une application illisible, un nom absent, un nom ou un module qui n'est pas en PascalCase, un module absent, un nom de module, d'espace de noms ou de type importé, et un nom que le domaine du module ou ses tests ont déjà (`<Name>.cs` ou `<Name>Tests.cs`, un agrégat, une entité, un identifiant ou un autre objet valeur). Pour ce dernier refus, `Directory.Build.targets` fournit `HardSliceDomainFiles`, les sources du projet du domaine et les tests du domaine du projet de tests unitaires. Il affiche ce qu'il reste à compléter. `AGENTS.md` dit, dans la règle d'or 4 et sans ligne de plus, qu'une règle calculée à partir de valeurs, comme un taux, vit dans un objet valeur que le template génère, et nomme le template dans la ligne de `Directory.Build.targets`. `add-aggregate` a une section « Value objects » (sa description, son étape 2 et « Never » le nomment), `docs/item-templates.md` une section « A value object » et une limite (un type déclaré dans un fichier d'un autre nom), les README, `docs/agent-loop.md` et `CHANGELOG.md` passent à huit templates d'élément. `TemplatePackageTests` vérifie les fichiers du template et du paquet, le record et ses tests, les huit refus, le motif du nom existant (domaine, tests du domaine, autre module, sous-dossier, slices), la phrase d'`AGENTS.md` dans les deux variantes et la commande de la skill. La sonde `probe_value_object_template`, dans `sample-items` (`Bookings`, `BookingRate`) et `blank-items` (`Rooms`, `RoomOccupancy`), passe chaque refus avec le code 105, génère, vérifie les lignes écrites et affichées, refuse le nom généré, construit sans diagnostic HardSlice, échoue sur le seul marqueur, puis passe la vérification après la complétion de référence (deux comptes, leur taux et leurs tests). Vert : `dotnet build --no-restore`, `dotnet test --no-build` (1463 tests), les groupes `sample-items,blank-items` de `scripts/test-template.sh` en local. Commits poussés sur `ci/pb-107` sans attendre sa CI (PB-111). Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110).

**Résultat observable**

`dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name>` génère `src/MyApp.Domain/<Module>/<Name>.cs`, un `sealed record` dont le constructeur valide et lève `DomainException` (règle marquée `TODO(hardslice):`), et `tests/MyApp.Tests/Domain/<Module>/<Name>Tests.cs` (une valeur valide, une valeur refusée). Il refuse un module absent ou un nom existant (code 105). `AGENTS.md` dit qu'une règle calculée à partir de valeurs, comme un taux, vit dans un objet valeur.

**Constat**

Ghostline, entrée du 05/11/2026 : `DeliveryCounts` (taux, part perdue, cible de 99,5 %, ordres de classement) et `IsoWeek` (une semaine `2026-W45`), comme `ServiceDay` et `CollectionCoverage` avant eux, écrits à la main faute de template : `hardslice-aggregate` et `hardslice-entity` ne génèrent que des entités.

**Périmètre**

- Le template `hardslice-value-object` et sa post-action, sur le modèle de `hardslice-entity` (les dossiers du domaine et des tests de `Directory.Build.targets`).
- `add-aggregate` (une section courte qui nomme le template), `AGENTS.md` (sous 150 lignes), `docs/item-templates.md`, les README, la liste des templates dans `Directory.Build.targets` si elle les nomme.
- Hors périmètre : le mapping d'un objet valeur (PB-101 le documente).

**Cas vérifiés**

- Une sonde `probe_value_object_template`, dans les deux variantes : génération, complétion de référence, vérification verte, refus avec le code 105.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

Contournement que Ghostline peut retirer : aucun. Ses objets valeur écrits à la main ont la forme générée.

### PB-108 : Prouver le 409 d'une commande avec `app.HoldBeforeCommit<TCommand>()`

Statut : terminé le 06/11/2026. Ferme l'entrée « testing the 409 of a token conflict on a command needs a hand-written pipeline behavior » de `ghostline/docs/hardslice-friction.md` (arbitrage 24). `AppFactory` a `HoldBeforeCommit<TCommand>()`, qui rend une poignée `CommitHold` : `WaitUntilHeldAsync()` attend (30 s au plus, puis un message qui dit quoi vérifier) que la prochaine commande `TCommand` soit retenue après son handler, `Release()` la laisse valider, et la libération de la poignée ou de la fabrique la relâche aussi. Le comportement `HoldBeforeCommitBehavior` est enregistré par `ConfigureTestServices` après ceux de l'application, donc à l'intérieur de `TransactionBehavior`, avant la publication des événements, la sauvegarde et la validation. Sans poignée il ne retient rien. Il retient aussi les commandes d'une instance dérivée par `WithWebHostBuilder` (cas de `RecurringCommandCycles`), jamais une commande d'un autre type, et refuse une requête. Test des deux variantes, `HoldBeforeCommitTests` : deux commandes sur un compteur propre aux tests, mappé avec son jeton sur `xmin` dans un modèle que seules ces instances voient (`ReplaceService<IModelCustomizer>`), la seconde valide et la première, relâchée, lève `ConflictException`, et le compteur ne compte qu'une hausse. Une commande d'un autre type passe pendant qu'une poignée attend, puis la commande retenue valide. L'exemple garde le verrou de ligne de `CancelBookingTests` et ajoute la même course par la poignée, en HTTP : 204 puis 409 en `application/problem+json`. `add-slice` nomme le helper dans le test du 409 d'un agrégat changé et dit qu'un agrégat inchangé n'écrit rien, donc que la seconde commande doit le changer. `add-aggregate` le cite dans le test du 409. Commentaire d'`AppFactory` complété. Test du paquet `AppFactory_holds_a_command_before_its_commit_for_the_test_of_its_409`, et les deux tests du helper ajoutés à la liste des tests de la fondation que le groupe `blank` vérifie. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1468 tests), `scripts/test-template.sh --only sample,blank` en local. Commits poussés sur `ci/pb-108` sans attendre la CI ni pousser `main`, selon les critères communs (PB-111) : PB-110 vérifie la série. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : `HoldFirstPass` du test de `ReconcileServiceDay`, remplacé par `app.HoldBeforeCommit<ReconcileServiceDayCommand>()` une fois `AppFactory.cs` fusionné. L'avance de l'horloge reste.

**Résultat observable**

`AppFactory` a `HoldBeforeCommit<TCommand>()`, qui rend une poignée : la première commande `TCommand` s'arrête après son handler et avant que `TransactionBehavior` ne valide, `WaitUntilHeldAsync()` attend qu'elle y soit, `Release()` la laisse valider. Un test lance une commande, attend qu'elle soit retenue, fait passer la seconde, relâche la première, et vérifie le 409. `add-slice` le nomme, et dit qu'un agrégat inchangé n'écrit rien, donc que la seconde commande doit le changer pour entrer en conflit.

**Constat**

Ghostline, entrée du 05/11/2026 : le test de deux passes concurrentes de `ReconcileServiceDay` enregistre un `IPipelineBehavior` interne (`HoldFirstPass`, environ 20 lignes) et avance un `FakeTimeProvider` partagé de 5 minutes, sans quoi la seconde passe ne change rien et aucun conflit n'arrive. Le test de jeton généré par PB-093 prouve le mapping, pas la réponse de la slice. L'exemple prouve le 409 de `CancelBooking` par un verrou de ligne, qui suppose une ligne existante.

**Périmètre**

- `AppFactory` du template et son comportement interne, enregistré à l'intérieur de `TransactionBehavior`, sans effet tant que le test ne l'appelle pas.
- Un test du template qui prouve un 409 avec le helper, dans les deux variantes (l'exemple garde son verrou de ligne).
- `add-slice`, le commentaire d'`AppFactory`.
- Hors périmètre : un point d'arrêt dans `RecurringCommandCycles`.

**Cas vérifiés**

- Le test du helper : 200 et 409, et aucun doublon en base. Une commande d'un autre type n'est jamais retenue.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : `HoldFirstPass` du test de `ReconcileServiceDay`, remplacé par `HoldBeforeCommit<ReconcileServiceDayCommand>()` une fois `AppFactory.cs` fusionné. L'avance de l'horloge reste.

### PB-109 : Donner au handler d'une commande planifiée l'instant de son cycle

Statut : terminé le 06/11/2026. Ferme l'entrée « the handler of a recurring command does not know the instant of its cycle » de `ghostline/docs/hardslice-friction.md` (arbitrage 25). `Shared/Messaging/RecurringCommand.cs` déclare `RecurringCycleContext`, une classe publique dont `Current` (`RecurringCycle?`) n'a qu'un `internal set`. `AddRecurringCommand` l'enregistre en scoped (`TryAddScoped`, une fois pour toutes les commandes récurrentes), et `RecurringCommandService` le remplit dans le scope de chaque envoi, avant que la commande n'entre dans le pipeline, avec le cycle que la condition a vu (`Due`, `AtStart`, `Retry`). Les réactions aux événements de domaine de la commande, résolues dans le même scope, voient le même cycle. Le scope des conditions n'est pas rempli : elles reçoivent le cycle en paramètre. Commentaires de `RecurringCycle` et de `RecurringCycleContext` écrits. Tests de `RecurringCommandTests` : `Tells_the_handler_the_cycle_that_sent_its_command` (le cycle à start, sa reprise et la nuit suivante, chacun avec son `Due`) et `Tells_no_cycle_to_the_handler_of_a_command_sent_through_IMediator` (`null`). `add-slice` (la puce des commandes planifiées) dit que le handler qui date une trace ou un rapport par l'horaire injecte `RecurringCycleContext` et lit `Current.Due`, et que `Current` vaut `null` pour la même commande envoyée par son endpoint ou par `IMediator`. `AGENTS.md` le nomme dans la puce « Background work », sans ligne de plus. Test du paquet `The_handler_of_a_recurring_command_reads_the_cycle_that_sent_it`. Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1471 tests), `scripts/test-template.sh --only sample,blank` en local. Commits poussés sur `ci/pb-109` sans attendre la CI ni pousser `main`, selon les critères communs (PB-111) : PB-110 vérifie la série. Ligne ajoutée à `CHANGELOG.md`. Paquets non reconstruits (PB-110). Contournement que Ghostline peut retirer : `clock.GetUtcNow()` au début du handler de `CollectRealtimeFeeds`, remplacé par le `Due` de `RecurringCycleContext.Current` une fois `RecurringCommand.cs` repris (l'horloge reste seulement si la commande arrive aussi par un endpoint, où `Current` vaut `null`). La marge de 5 s de `CollectionCoverage` peut alors se réduire, au choix de Ghostline.

**Résultat observable**

Le handler d'une commande envoyée par `AddRecurringCommand` injecte `RecurringCycleContext` et lit `Current`, le `RecurringCycle` du cycle (`Due`, `AtStart`, `Retry`). `Current` vaut `null` pour une commande arrivée par son endpoint ou par `IMediator` hors du service. Une trace ou un rapport se date par l'horaire, pas par l'horloge.

**Constat**

Ghostline, entrée du 05/11/2026 : `RecurringCommandService` connaît `RecurringCycle.Due` et le donne à la condition, pas au handler. `CollectRealtimeFeeds` lisait l'instant après la lecture des flux, décalé jusqu'à 15 s, et deux réponses à trois cycles d'écart sont tombées à 90,2 s, juste au-dessus de la règle de couverture. Le handler lit maintenant `TimeProvider` à son début, avec une marge de 5 s.

**Périmètre**

- `Shared/Messaging/RecurringCommand.cs` du template : `RecurringCycleContext` (scoped, enregistré par `AddRecurringCommand`), rempli par le service dans le scope du cycle avant l'envoi.
- `add-slice` (la puce des commandes planifiées), le commentaire de `RecurringCycle`, `AGENTS.md` si la puce « Background work » doit le nommer, sous 150 lignes.
- Hors périmètre : un paramètre de la commande, une commande fabriquée (section 9).

**Cas vérifiés**

- `RecurringCommandTests` : le handler lit le `Due` du cycle, à start et à une reprise, et `null` quand la commande est envoyée par `IMediator`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

Contournement que Ghostline peut retirer : `clock.GetUtcNow()` au début du handler de `CollectRealtimeFeeds`, remplacé par le `Due` du cycle une fois `RecurringCommand.cs` repris. La marge de 5 s de `CollectionCoverage` peut alors se réduire, au choix de Ghostline.

### PB-110 : Revalider les paquets après PB-099 à PB-109, pour la mise à niveau de Ghostline

Statut : terminé le 06/11/2026. Reconstruction sous la même version, `0.3.0-preview.1`, comme PB-097 : rien n'est publié et aucune étiquette n'est posée (décision du mainteneur du 04/11/2026). `CHANGELOG.md` a déjà une ligne par ticket, de PB-099 à PB-109, rien n'y manque (PB-111 ne livre rien). Les README racine et du paquet de templates nommaient déjà `hardslice-value-object`, `--parameters`, `--not-found` et `--result summary`. Ils nomment maintenant aussi `RecurringCycleContext`, avec `--every` (le handler y lit le cycle qui l'a envoyé), et les deux helpers des tests d'intégration, `app.HoldBeforeCommit<TCommand>()` pour le test du 409 de deux commandes qui changent le même agrégat et `PostgresDatabase.CreateIsolatedAsync()` pour un job sur toutes les lignes d'une règle. Le README racine disait encore « seven element templates » de `docs/item-templates.md` : il dit huit. Le README de l'outil ne change pas, PB-099 à PB-109 ne touchant ni ses commandes ni sa sortie. Le paquet de templates reconstruit porte le template `hardslice-value-object`, `HoldBeforeCommitTests.cs`, `Shared/Persistence/IsolatedDatabaseTests.cs`, `RecurringCycleContext` et les sections de `add-aggregate` et `add-slice` de PB-101 à PB-109. Aucun défaut trouvé : ni le code, ni le template, ni l'outil ne changent.

Passages : `dotnet build --no-restore`, `dotnet test --no-build` (1471 tests verts), paquets reconstruits dans `artifacts/packages` sur ce commit, `scripts/verify-published.sh 0.3.0-preview.1 <dossier> --source artifacts/packages` vert. CI lue branche par branche, de `ci/pb-099` à `ci/pb-109` : chaque exécution verte, aucun rouge à corriger. CI verte sur `ci/pb-110`, qui porte toute la série, chaque groupe de `scripts/test-template.sh` compris, avant que `main` soit poussée (PB-111).

Essai de `dotnet hardslice upgrade` sur un clone jetable de Ghostline (commit `e61f85d`, mis à niveau sur les paquets de PB-097 par `619b84e`, qui a enregistré sa génération), dans un dossier du bloc-notes de la session, avec le home de `isolate_dotnet_cli_home` et un `NUGET_PACKAGES` à lui, donc sans aucun cache de la construction précédente, le `nuget.config` de Ghostline servant les paquets de `artifacts/packages`. Réinstallation du template selon PB-100 : `dotnet new uninstall HardSlice.Templates` répond « is not found » dans ce home neuf, `dotnet new install` sans `--force`, puis `dotnet new uninstall` liste `HardSlice.Templates` une fois, avec `hardslice-value-object`. `dotnet tool restore` puis `dotnet hardslice upgrade` : code 3, la première fusion à trois voies depuis `.hardslice/generation/` (51 fichiers).

- Réécrits (7) : les skills `add-aggregate` et `add-slice` de `.claude/skills/` et `.agents/skills/`, `Directory.Build.targets` (`HardSliceDomainFiles`, PB-107), `docs/rules/HS012.md` (PB-101) et `docs/rules/HS017.md` (PB-099, PB-103).
- Ajoutés (2) : `tests/Ghostline.IntegrationTests/HoldBeforeCommitTests.cs` (PB-108) et `tests/Ghostline.IntegrationTests/Shared/Persistence/IsolatedDatabaseTests.cs` (PB-102).
- Mis à jour d'office, inchangés par Ghostline (3) : `src/Ghostline/Shared/Messaging/RecurringCommand.cs` (PB-109), `tests/Ghostline.IntegrationTests/PostgresDatabase.cs` (PB-102) et `tests/Ghostline.Tests/Shared/Messaging/RecurringCommandTests.cs` (PB-109).
- En conflit (2) : `AGENTS.md` et `tests/Ghostline.IntegrationTests/AppFactory.cs`.
- Fusionnés sans conflit, supprimés, à fusionner, à relire : aucun.

Dans `AGENTS.md`, un seul bloc en conflit : la ligne `Shared/Persistence/` de la carte, à laquelle Ghostline avait ajouté le bucket de l'archive et le template les stockages hors base de plusieurs modules (PB-103). Les autres changements du template se sont fusionnés seuls, à côté des lignes de Ghostline : la ligne de `Directory.Build.targets` (`hardslice-value-object`), les règles d'or 2 (le service du contrat) et 4 (l'objet valeur), l'étape 2 (`--parameters` au lieu de `--parameter`, `--not-found`, `--result summary`), la puce « Background work » (`RecurringCycleContext`) et l'étape 1 de « Changing the database » (PB-101). Dans `AppFactory.cs`, cinq blocs, aux endroits où Ghostline avait ajouté sa clé d'administration et le dossier de son archive : les `using` (`Ghostline.Shared.Http` de Ghostline, `Ghostline.Shared.Messaging` du template), le commentaire de la classe, le constructeur primaire remplacé par les deux constructeurs de PB-102 à côté d'`AdminApiKey`, les `UseSetting` (la chaîne de connexion de `_connectionString` du template, la clé et le dossier de Ghostline) et `DisposeAsync`. Après la mise à niveau, `.hardslice/generation/` tient 53 fichiers.

Résolution d'essai sur le clone, chaque côté gardé. `AGENTS.md` : « `AppDbContext`, its registration and the migrations, and the stores outside the database that several modules use, such as a file or object store: the bucket of the archive (`IArchiveBucket`, ...) ». `AppFactory.cs` : les deux `using`, les deux lignes de Ghostline puis les deux paragraphes du template dans le commentaire, `public sealed class AppFactory : WebApplicationFactory<Program>`, `AdminApiKey` puis `_connectionString` et les deux constructeurs, `_connectionString` dans le premier `UseSetting` suivi des deux de Ghostline, et un `DisposeAsync` qui appelle `_commitHolds.ReleaseAll()` avant `base.DisposeAsync()`, puis supprime `ArchivePath`. `dotnet hardslice check` passe ensuite (301 tests unitaires, 91 d'architecture, 107 d'intégration), sans diagnostic HardSlice, et encore après le retrait des contournements de PB-102, PB-108 et PB-109 ci-dessous. Le résultat commité avec `.hardslice/generation/`, une seconde `dotnet hardslice upgrade` sur le même clone sort avec le code 0 : « 0 HardSlice files rewritten, 0 files added, 0 updated, 0 merged, 0 removed, 0 conflicts to resolve, 0 files left to merge or to review », et `git status` reste vide.

Procédure de mise à niveau de Ghostline sur ce commit, par son mainteneur, sur un arbre git propre :

1. Reconstruire les paquets depuis ce commit de HardSlice (`dotnet pack` des trois projets vers `artifacts/packages`, comme le dit `CONTRIBUTING.md`), puis purger les deux caches qui serviraient la construction de PB-097 sous la même version : `dotnet nuget locals global-packages --clear` (ou les dossiers `hardslice.analyzers`, `hardslice.tool` et `hardslice.templates` de `~/.nuget/packages/`) et le fichier `hardslice.tool` de `~/.dotnet/toolResolverCache/1/`.
2. Réinstaller le template selon PB-100, pour que `dotnet new` connaisse `hardslice-value-object`, `--parameters`, `--not-found` et `--result summary` : `dotnet new uninstall HardSlice.Templates`, puis `dotnet new install artifacts/packages/HardSlice.Templates.0.3.0-preview.1.nupkg` sans `--force`, puis `dotnet new uninstall`, qui doit lister `HardSlice.Templates` une fois. S'il le liste deux fois, `dotnet new uninstall HardSlice.Templates` jusqu'à « is not found », puis de nouveau `install`.
3. Dans Ghostline : `dotnet tool restore`, puis `dotnet hardslice upgrade`. Le manifeste ne change pas. Attendu : code 3, les 7 fichiers réécrits, les 2 ajoutés, les 3 mis à jour et les 2 conflits ci-dessus, et `.hardslice/generation/` mis à jour.
4. Résoudre les deux conflits comme dans l'essai, en gardant les lignes de Ghostline et celles du template, puis relire le reste d'`AGENTS.md` avec `git diff`.
5. `dotnet hardslice check`, puis commiter avec `.hardslice/generation/`, protégé : la demande de fusion porte le label `hardslice-approved`. Une seconde `dotnet hardslice upgrade` sur ce commit doit sortir avec le code 0 sans rien lister.
6. Retirer les contournements ci-dessous et mettre à jour les statuts de `docs/hardslice-friction.md` :
   - entrées fermées : « the comment of the generated token test reads "an CollectionCycle" » et « "an ReconciledDay" again » (PB-099), « dotnet new install --force of the same version leaves the template package registered twice » (PB-100), « add-aggregate has no form for an aggregate written once and never changed », « EF Core complex types for a value object are not documented » et « a bulk delete in a command is documented nowhere » (PB-101), « a job over every eligible row and the database that the integration tests share » (PB-102 et PB-103), « nothing says whether a command may create a second aggregate in its transaction », « no documented place for the work a system command shares with its administration twin », « no guidance for the test data of a module that reads two other modules » et « no allowed folder of Shared for a store outside the database, such as a bucket » (PB-103), « a filtered query whose filter is a route parameter gets a 400 test that cannot happen » (PB-104), « the generated tests of a command assume a field Id » et « hardslice-query --result filtered takes a single --parameter » (PB-105), « hardslice-command has no response "a DTO, or 404" » et « hardslice-query has no result "one DTO that a filter selects" » (PB-106), « no template for a value object of the domain » (PB-107), « testing the 409 of a token conflict on a command needs a hand-written pipeline behavior » (PB-108), « the handler of a recurring command does not know the instant of its cycle » (PB-109).
   - différées en section 9 (arbitrage 26) : la commande planifiée fabriquée avec ses paramètres, suggérée par « no documented place for the work a system command shares with its administration twin », dont la consigne est fermée par PB-103, et « no way to record the outcome of a cycle that fails », avec la boîte d'envoi.
   - écartée (arbitrage 26) : « second run of dotnet hardslice upgrade », qui ne touche qu'une solution sans génération enregistrée.

Contournements que Ghostline peut retirer, d'après les statuts de PB-099 à PB-109 :

- PB-099 : rien ne se retire, mais quatre commentaires générés avant la correction gardent l'article, `upgrade` ne reprenant pas les fichiers des templates d'élément : « changes an CollectionCycle », « an ObservationArchive » et « an ReconciledDay » à la ligne 11 de `CollectionCycleConfigurationTests.cs`, `ObservationArchiveConfigurationTests.cs` et `ReconciledDayConfigurationTests.cs`, et « Stores an ReconciledDayId » à la ligne 6 de `ReconciledDayIdConverter.cs`. Ils s'écrivent à la main comme le template les écrit maintenant (« changes the aggregate ReconciledDay », « Stores an identifier ReconciledDayId »).
- PB-100 : le second `dotnet new uninstall` que Ghostline avait dû lancer, remplacé par l'étape 2 ci-dessus.
- PB-102 : les années réservées 2091 à 2099 d'`ArchiveObservationsTests` et l'ordre de ses tests dans une seule classe. Essayé sur le clone : chaque test commence par `await using var isolated = await database.CreateIsolatedAsync()`, passe `isolated` à `new AppFactory(isolated)`, à `SeededDay.SaveAsync` et aux lectures `CountAsync` et `ArchiveExistsAsync`, qui prennent une `IsolatedDatabase`. Le check reste vert. Les filtres sur l'année deviennent inutiles, au choix de Ghostline.
- PB-108 : `HoldFirstPass` de `ReconcileServiceDayTests`, une fois `AppFactory.cs` fusionné. Essayé sur le clone : `using var hold = factory.HoldBeforeCommit<ReconcileServiceDayCommand>()` après la première passe, `await hold.WaitUntilHeldAsync(...)` puis `hold.Release()`, sans `WithWebHostBuilder` qui ajoutait le comportement ni sa constante `Timeout`. L'avance de l'horloge reste. Le check reste vert.
- PB-109 : `clock.GetUtcNow()` au début du handler de `CollectRealtimeFeeds`, une fois `RecurringCommand.cs` repris. Essayé sur le clone : le handler reçoit `RecurringCycleContext recurringCycle` (`cycle` nomme déjà la trace de la collecte) et prend `recurringCycle.Current?.Due ?? clock.GetUtcNow()`, l'horloge restant pour la commande que ses tests envoient par `IMediator`, où `Current` vaut `null`. Le check reste vert. La marge de 5 s de `CollectionCoverage` peut se réduire, au choix de Ghostline.
- PB-101, PB-103, PB-104, PB-105, PB-106 et PB-107 : aucun. Les formes de Ghostline sont celles que la consigne documente, ses slices gardent leurs tests, et l'étape 2 de son `AGENTS.md` passe à `--parameters` par la fusion.

**Résultat observable**

Les paquets de `artifacts/packages`, reconstruits sur ce commit, portent PB-099 à PB-109, la CI de la branche `ci/pb-110` est verte sur tous les groupes, et le statut de ce ticket donne à Ghostline la procédure de sa mise à niveau, essayée sur un clone jetable. Ghostline ayant enregistré sa génération (619b84e), c'est la première mise à niveau qui fusionne à trois voies depuis une base.

**Périmètre**

- `CHANGELOG.md` : une ligne par ticket. README racine, de l'outil et du paquet de templates : `hardslice-value-object`, `--parameters`, `--not-found`, `--result summary`, `HoldBeforeCommit`, `CreateIsolatedAsync`, `RecurringCycleContext`.
- Paquets reconstruits, `scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages`.
- CI de `ci/pb-110` : chaque groupe vert, puis `main`.
- Essai sur un clone jetable de Ghostline (jamais le dépôt lui-même), dans un dossier du bloc-notes, avec le home de `isolate_dotnet_cli_home` et un `NUGET_PACKAGES` à lui, comme PB-097 : purge des caches de `CONTRIBUTING.md`, réinstallation du template selon PB-100, `dotnet tool restore`, `dotnet hardslice upgrade`. Attendu : une fusion à trois voies depuis `.hardslice/generation/`, les fichiers que Ghostline n'a pas changés mis à jour d'office, les conflits listés. Une seconde mise à niveau sur le même clone, le résultat fusionné et commité, ne réécrit ni ne liste rien.
- Statut : la procédure pour Ghostline, les listes vues sur le clone, les contournements que Ghostline peut retirer d'après les statuts de PB-099 à PB-109, et la mise à jour de `docs/hardslice-friction.md` par Ghostline : les entrées fermées par PB-099 à PB-109, les deux entrées différées en section 9 (arbitrage 26) et l'entrée « second run of dotnet hardslice upgrade », écartée.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-110, chaque groupe vert
scripts/verify-published.sh 0.3.0-preview.1 --source artifacts/packages
```

### PB-111 : Vérifier une série de tickets en file par la CI de sa dernière tâche

Statut : terminé le 06/11/2026. Méthode de contribution demandée par le mainteneur le 06/11/2026 : chaque ticket attendait deux CI d'environ 12 min sur sa branche `ci/<ticket>` (commit de travail, puis commit de statut) avant de pousser `main`, soit environ 25 min d'attente pour des changements de quelques fichiers. Un ticket seul garde sa règle (`ci/<ticket>` et sa CI verte, puis `main`), mais pousse en une fois ses commits de travail et de statut, pour une seule CI. Dans une série de tickets en file, chaque ticket garde ses tests locaux (`dotnet build --no-restore`, `dotnet test --no-build`, groupes `--only` de sa zone), commite sur `main` en local avec son ticket à la fin du message et pousse tous ses commits en une fois sur `ci/<ticket>` (`git push origin HEAD:ci/<ticket>`), sans attendre la CI ni pousser `main`. La dernière tâche de la série lit la CI de chaque branche `ci/` dans l'ordre, corrige le premier rouge, puis vérifie la CI de sa propre branche, qui contient toute la série, et pousse `main`. La règle est écrite dans le paragraphe de vérification d'`AGENTS.md` (toujours 30 lignes), dans le paragraphe CI de `CONTRIBUTING.md` et dans la ligne « Vérification » des critères communs à PB-099 à PB-110, PB-110 faisant la vérification finale. Texte seul : ni `dotnet test` ni `scripts/test-template.sh`, aucune ligne de `CHANGELOG.md` (rien de livré), commit poussé directement sur `main`.

### Arbitrage validé le 06/11/2026, après PB-110

Pour PB-112, tiré de l'entrée « third run of dotnet hardslice upgrade, the first three-way merge in Ghostline » de `ghostline/docs/hardslice-friction.md`, la seule que la mise à niveau de Ghostline sur les paquets de PB-110 (068cce8) laisse ouverte. Validé par le mainteneur le 06/11/2026 : la recommandation, sans écart.

27. **Fichiers des templates d'élément et contrôle de la réinstallation (PB-112).** L'entrée constate que la fusion à trois voies marche (code 3, exactement les listes de PB-110, deux conflits lisibles d'emblée sous la forme diff3, check vert sur la fusion, 10 min en tout), et relève deux défauts de la procédure de PB-110. Sa liste des commentaires générés à reprendre à la main, écrite sans recherche, omettait `TripOutcomeConfigurationTests.cs`, que le constat de PB-099 nommait pourtant, et comptait « an ObservationArchive », qui est juste. Son étape 2 dit que `dotnet new uninstall` doit lister `HardSlice.Templates` une fois, mais la sortie le nomme aussi dans la commande de désinstallation de l'entrée : un `grep -c` compte 2. Elle suggère qu'`upgrade` liste les fichiers générés par un template d'élément que la nouvelle version écrirait autrement.
    - Option A : `upgrade` enregistre chaque appel d'un template d'élément (template, paramètres, fichiers écrits), les régénère à chaque mise à niveau et liste ceux qui diffèrent. Lourd : l'outil ne sait aujourd'hui ni quels fichiers viennent d'un template d'élément ni avec quels paramètres, `.hardslice/generation/` ne tenant que la base de `hardslice-api`, et l'application modifie ces fichiers presque tous.
    - Option B : la recherche plutôt que l'outil. Un ticket qui change ce qu'un template d'élément écrit donne le `git grep` qui retrouve les fichiers déjà générés, dans son statut et dans sa ligne de `CHANGELOG.md`, et le ticket qui revalide les paquets le recopie dans la procédure. `CONTRIBUTING.md` donne la commande exacte du contrôle de la réinstallation.
    - Décision : B. A va en section 9, à arbitrer sur un cas réel qui touche du code et non des commentaires. Le statut de PB-110, terminé, ne change pas, comme ceux de PB-088 et PB-097 pour PB-100.

### PB-112 : Retrouver par une recherche les fichiers des templates d'élément qu'une version change, et compter exactement la réinstallation

Statut : terminé le 06/11/2026. Ferme l'entrée « third run of dotnet hardslice upgrade, the first three-way merge in Ghostline » de `ghostline/docs/hardslice-friction.md` (arbitrage 27). « Try a local build of the packages » de `CONTRIBUTING.md` dit que `dotnet new uninstall` fait suivre chaque paquet de sa propre commande de désinstallation, qui le nomme une seconde fois, et donne le contrôle exact : `dotnet new uninstall | grep -cx '   HardSlice.Templates'` doit afficher `1`, pas `grep -c HardSlice.Templates`, qui compte aussi la ligne `dotnet new uninstall HardSlice.Templates`. Essai sur ce VPS (SDK 10.0.401, template installé une fois) : `1` pour le premier, `2` pour le second. Les conventions de `CONTRIBUTING.md` gagnent « Item templates » : `upgrade` ne reprend jamais un fichier qu'un template d'élément a généré, et un changement de ce qu'un tel template écrit donne dans sa ligne de `CHANGELOG.md` le `git grep` des fichiers à reprendre à la main, que la procédure de la reconstruction suivante répète. La section « Upgrading a generated solution » de `docs/getting-started.md` le dit aux utilisateurs, avec un lien vers `CHANGELOG.md`. La ligne de PB-099 dans `CHANGELOG.md` donne sa recherche, `git grep -nE '(changes|Stores) an? [A-Z]' -- '*.cs'`. Essai sur Ghostline à 068cce8, avant sa correction à la main (c061b80) : elle trouve les cinq fichiers que c061b80 a corrigés, `TripOutcomeConfigurationTests.cs` compris, et deux convertisseurs déjà justes (« Stores an ObservedTripId », « Stores a ScheduleVersionId »), à récrire au choix de l'application. Les critères communs de l'incrément gagnent la règle. Section 9 : la liste des fichiers des templates d'élément par `upgrade`, à arbitrer. Passages : `dotnet build --no-restore` et les tests de `ReadmeTests`. Texte seul, ni le code, ni le template, ni l'outil ne changent : paquets non reconstruits, aucun groupe de `scripts/test-template.sh`, commit poussé directement sur `main` (PB-111). Contournement que Ghostline peut retirer : aucun.

**Résultat observable**

Le contrôle de la réinstallation du template se lance tel quel et affiche `1`. Un utilisateur qui met à niveau sait que les fichiers de ses templates d'élément ne sont jamais repris, et trouve dans `CHANGELOG.md` la recherche de ceux qu'une version change.

**Constat**

Ghostline, entrée du 06/11/2026 : la liste de PB-110 manquait `TripOutcomeConfigurationTests.cs`, et le contrôle de son étape 2, lancé avec `grep -c`, comptait 2 pour un paquet installé une fois.

**Périmètre**

- `CONTRIBUTING.md` : le contrôle exact de la réinstallation, et la convention « Item templates ».
- `docs/getting-started.md` : une puce de « Upgrading a generated solution ».
- `CHANGELOG.md` : la recherche de la ligne de PB-099.
- Ce document : l'arbitrage 27, le critère commun de l'incrément, la ligne de la section 9.
- Hors périmètre : `dotnet hardslice upgrade`, et les statuts de PB-099 et PB-110, terminés.

**Cas vérifiés**

- `dotnet new uninstall | grep -cx '   HardSlice.Templates'` affiche `1` avec le template installé une fois.
- La recherche de la ligne de PB-099 trouve, sur Ghostline à 068cce8, les cinq fichiers que c061b80 a corrigés.

**Acceptation**

```text
dotnet build --no-restore
dotnet test tests/HardSlice.Analyzers.Tests --no-build --filter ReadmeTests
```

### Définition de fini

L'incrément est terminé lorsque PB-064 à PB-110 et PB-112 sont satisfaits, que les jobs CI build, template, démonstration et performance sont verts sur `main`, et que les contournements de Ghostline que ces tickets rendent inutiles sont listés dans leurs résumés. Ghostline se met alors à niveau sur le commit de PB-110, comme il l'a fait sur ceux de PB-088 et de PB-097. PB-051 a publié `0.3.0-preview.1` le 07/11/2026, sur le commit de PB-112.

### Après la publication : vers `0.3.0-preview.2`

Ajouté le 07/11/2026 à partir de l'entrée « moving to the packages published on NuGet.org » de `ghostline/docs/hardslice-friction.md`, la première après la publication. PB-113 ne fait pas partie de l'incrément terminé ci-dessus : il ouvre le travail de `0.3.0-preview.2`.

### Arbitrage validé le 07/11/2026, après PB-051

Validé par le mainteneur le 07/11/2026 : la recommandation, sans écart.

28. **Version d'un build local (PB-113).** L'entrée constate que les paquets publiés (470bc0f) et ceux que ce VPS avait en cache (a7a2478, fe62e7f pour les templates) portent tous `0.3.0-preview.1`. Les builds sont équivalents (seuls `.signature.p7s`, le commit du `.nuspec` et les `.dll` qui l'embarquent diffèrent), mais `~/.nuget/packages/` et le template installé gardaient le build local sans le dire : Ghostline croyait tester le paquet publié. C'est l'entrée du 04/11/2026 « a rebuild under the same version stays invisible to the NuGet cache », que PB-080 a fermée par la purge à la main. Ce choix tenait tant que rien n'était publié. Depuis PB-051, un build local sous le numéro publié laisse sur la machine du mainteneur une copie que NuGet.org ne remplace jamais, et la purge ne marche que si l'on y pense.
    - Option A : un build local porte toujours `<version>.dev.<n>`, et seul le workflow de release pose la version nue. Un seul script packe les trois paquets avec le même `<n>`, et un `dotnet pack` lancé sans lui échoue en disant d'utiliser le script, sauf dans la release. Rien ne peut plus remettre le numéro publié dans un cache local.
    - Option B : la version nue reste par défaut, et les commandes de `CONTRIBUTING.md` et des scripts ajoutent le suffixe. Moins de changements, mais un `dotnet pack` tapé à la main refait le cas de l'entrée.
    - Option C : la version reste la même, et un script packe puis purge les deux caches. Le build local reste indiscernable du paquet publié dans une solution qui le restaure.
    - Décision : A. Le suffixe s'ajoute à la version de `Directory.Build.props`, qui reste celle de la dernière publication tant que la suivante n'est pas préparée : un build local de `0.3.0-preview.1.dev.<n>` se classe après `0.3.0-preview.1` et avant `0.3.0-preview.2`. Le passage à `0.3.0-preview.2` reste au ticket de la publication suivante, pour que les lignes d'installation des README, que `ReadmeTests` compare à cette version, ne nomment jamais une version absente de NuGet.org. Coût accepté : une solution restaurée depuis un build local épingle une version `.dev.<n>` et a besoin du dossier local pour se restaurer, ce qui dit honnêtement ce qu'elle exécute.

### PB-113 : Donner à chaque build local des paquets une version que NuGet.org n'aura jamais

Statut : fait le 24/11/2026. Ferme l'entrée « moving to the packages published on NuGet.org » de `ghostline/docs/hardslice-friction.md` (arbitrage 28, option A). Purge faite à la main le 07/11/2026 sur ce VPS, avant le ticket : `hardslice.analyzers` et `hardslice.tool` retirés de `~/.nuget/packages/`, `hardslice.tool` de `~/.dotnet/toolResolverCache/1/`, template désinstallé puis réinstallé depuis NuGet.org (`dotnet new uninstall | grep -cx '   HardSlice.Templates'` affiche `1`), `dotnet restore` et `dotnet tool restore` de Ghostline sans `nuget.config`. Les trois paquets en cache sont identiques octet pour octet à ceux de NuGet.org (`cmp`).

`HardSliceVersion` de `Directory.Build.props` tient la version de la release. `-p:HardSliceDevBuild=<n>` lui ajoute `.dev.<n>`, `-p:HardSliceRelease=true` la garde nue, et la cible `RequireTheVersionOfALocalPack` fait échouer avant le nuspec un pack de la version nue sans la propriété de la release, avec un message qui nomme `scripts/pack-local.sh`. Le script prend le temps Unix en secondes, ou un de plus que le dernier pack du clone (`artifacts/.last-local-pack`), et imprime la version seule sur la sortie standard. `generate-app.sh` packe par lui et écrit la version dans `<work>/hardslice-version`, que lit `test-template.sh`, et les deux sondes `upgrade` qui packent un template passent `-p:Version` de ce pack. `ToolVersion.Release` et `RuleSheet` retirent `.dev.<n>` des liens de documentation. Cas vérifiés en local : deux packs de suite ont donné `0.3.0-preview.1.dev.1795542642` et `0.3.0-preview.1.dev.1795542652`, chacun porté par les trois paquets et épinglé par son template. Dans un home et un `NUGET_PACKAGES` isolés, le template du second pack a remplacé le premier (`grep -cx` affiche `1`), la solution générée depuis lui a restauré ses paquets sans purge et `dotnet hardslice --version` a donné sa version. Un `dotnet pack` de l'outil à la main échoue avec le message, et réussit sous la version nue avec `-p:HardSliceRelease=true`. `NuGet.Versioning` du SDK 10.0.401 classe `0.3.0-preview.1` < `.dev.1795542652` < `.dev.1795542653` < `.dev.4294967296` < `0.3.0-preview.2` < `0.3.0`. `VersionTests` couvre le lien d'un build local. Contournement que Ghostline peut retirer : la purge des caches à chaque reconstruction.

**Résultat observable**

`scripts/pack-local.sh` packe les trois paquets dans `artifacts/packages` sous `<version>.dev.<n>`, le même `<n>` pour les trois, et imprime la version. Deux packs de suite donnent deux versions, donc ni `~/.nuget/packages/` ni le template installé ne servent l'ancien build sans le dire. Un `dotnet pack` lancé à la main échoue avec un message qui nomme le script. Seul `release.yml` packe la version nue.

**Constat**

Ghostline, entrée du 07/11/2026 : les paquets publiés et ceux de ce VPS portaient le même numéro, `0.3.0-preview.1`, et rien ne disait que le cache servait le build local. Même cas que l'entrée du 04/11/2026, cette fois sur un numéro publié.

**Périmètre**

- `Directory.Build.props` : la version de base, le suffixe `.dev.<n>` par défaut, la version nue quand la release le demande, et l'erreur d'un pack sans `<n>`. `<n>` est fixé une fois par le script et passé aux trois packs : le template écrit à son pack la version des analyseurs et de l'outil qu'il épingle, et trois numéros calculés chacun par son projet divergeraient. `<n>` croît d'un pack au suivant et n'a pas de zéro en tête (SemVer 2.0 le refuse dans un identifiant numérique). Le temps Unix en secondes convient, à vérifier sur le classement de NuGet.
- `scripts/pack-local.sh` (nouveau), et `scripts/generate-app.sh` et `scripts/test-template.sh`, qui packent par lui ou avec le même `<n>`. Leurs contrôles de version (`hardslice_version`, noms attendus des paquets) lisent la version du pack, et la sonde `upgrade`, qui packe le template d'un commit antérieur sous la même version, lui passe la version courante.
- `release.yml` : la version nue au pack, et son contrôle de l'étiquette sur la version de base.
- Les liens de documentation de l'outil et des diagnostics (`blob/v<version>/...`) visent la version de base, jamais une étiquette `.dev.<n>` qui n'existe pas.
- `VersionTests` et `ReadmeTests` : la version de base, et la version de l'outil d'un build local qui porte le suffixe.
- `CONTRIBUTING.md`, « Try a local build of the packages » : le script à la place des trois `dotnet pack`, la réinstallation du template sous sa nouvelle version, et plus de purge des caches à chaque reconstruction. `docs/releasing.md`, étape 2 : la vérification locale des paquets de la release dans un dossier à elle, jamais dans `artifacts/packages` ni le cache global.
- `CHANGELOG.md` : une ligne, sous une section de la prochaine version.
- Hors périmètre : le passage de `Directory.Build.props` à `0.3.0-preview.2`, qui revient au ticket de cette publication.

**Cas vérifiés**

- Deux `scripts/pack-local.sh` de suite donnent deux versions, chacune portée par les trois paquets, et le template de chacune épingle les analyseurs et l'outil de son propre pack.
- Une solution générée depuis le second pack, dans un dossier avec le `nuget.config` de `CONTRIBUTING.md`, restaure les paquets du second pack sans purge, et `dotnet hardslice --version` donne sa version.
- `dotnet new install` du template du second pack remplace celui du premier : `dotnet new uninstall | grep -cx '   HardSlice.Templates'` affiche `1`.
- `dotnet pack` d'un des trois projets sans le script échoue avec le message qui le nomme, et réussit avec la propriété de la release, sous la version nue.
- NuGet classe `0.3.0-preview.1` < `0.3.0-preview.1.dev.<n>` < `0.3.0-preview.1.dev.<n+1>` < `0.3.0-preview.2`.
- Un lien de documentation imprimé par l'outil d'un build local vise `v<version de base>`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,upgrade
```

Contournement que Ghostline peut retirer : aucun dans le code. Sa règle de purger les caches à chaque reconstruction disparaît : une mise à niveau sur un build local reçoit une version qu'aucun cache ne connaît.

### Arbitrage validé le 24/11/2026, après la phase 1 d'Ottawa vs Gatineau

Ottawa vs Gatineau (`ottawavsgatineau`) est le second projet construit sur HardSlice, sur les paquets publiés de `0.3.0-preview.1`. Ghostline essayait une application chargée de données stockées. Celle-ci calcule : ses données de référence vivent dans des fichiers versionnés, embarqués dans l'API, et sa base ne tient qu'une liste d'attente. Son journal `ottawavsgatineau/docs/hardslice-friction.md` compte 23 entrées au 24/11/2026, toutes ouvertes. Validé par le mainteneur le 24/11/2026 : la recommandation, avec un écart sur `.claude/` (point 5).

29. **Contenu de `0.3.0-preview.2` (PB-114 à PB-120).** Les entrées se ramènent à cinq sujets, un ticket chacun, puis la revalidation et la publication.
    1. `hardslice-value-object` écrit un seul `decimal Value` (entrées de 1.3, 1.4, 1.12, 1.13, 1.14, 1.15 et 1.16). Aucun des quelque trente objets valeur d'Ottawa n'a cette forme : chaque fichier et chaque test est réécrit en entier, les tests générés cassent le build dès que le constructeur prend sa forme, le hook après édition répète leurs erreurs (une quarantaine de lignes) et l'ordre « tests des cas d'abord » devient impossible. Option A : `--fields <Name>:<Type>[,...]`, sur le modèle de `--parameters`, qui écrit la forme voulue dès la génération, ses règles et leurs tests. Option B : des tests générés qui compilent quelle que soit la forme, donc sans appel au constructeur, qui ne testent plus rien. Décision : A (PB-114). Sans `--fields`, le template garde un champ `Value:decimal`.
    2. Une valeur construite au démarrage à partir des fichiers d'un module, et lue par un autre (entrées de 1.4, 1.12 et 1.17). Pour qu'une donnée invalide arrête l'application, aussi sous `AppFactory`, qui retire les services hébergés, Ottawa construit ses catalogues pendant l'enregistrement des services et relit dans l'`IServiceCollection` l'instance qu'un autre module a enregistrée : l'ordre des lignes de `Program.cs` devient une règle que seules leurs exceptions font respecter. Option A : documenter ce contournement. Option B : une extension de `Shared/Persistence`, `AddSingletonBuiltAtStart<TService>(factory)`, qui enregistre une fabrique (l'ordre des modules redevient libre) et construit le service quand l'hôte démarre, avant la première requête, en production comme sous `AppFactory`. Décision : B (PB-115).
    3. Une requête qui calcule sans agrégat stocké (entrées de l'architecture, de 1.5 et de 1.17). Deux fois, l'agent a généré la slice contre un agrégat jetable, dans une copie jetable de la solution, pour recopier sa forme. Décision : `hardslice-query --result computed`, sans `--aggregate`, dont le handler calcule à partir des services du module et répond `Ok` seul, sans 404, avec ou sans filtres, et `--dto <Name>` pour nommer le DTO d'une liste au singulier (PB-116). Un filtre optionnel ne demande pas d'option : les filtres générés sont déjà nullables, `add-slice` dit comment retirer sa règle et son test du 400.
    4. Ce que la consigne ne dit pas (entrées de l'architecture, de 1.3, 1.4, 1.9, 1.12, 1.13, 1.15 et 1.16) : quand un calcul qui compose plusieurs objets valeur sort d'eux pour aller dans un service du domaine, et sa forme, une énumération du domaine, un service du contrat public d'un module, un objet valeur commun à plusieurs modules, deux objets valeur qui partagent un calcul, l'égalité d'un objet valeur qui tient une liste, le test d'un fichier de données, un module sans agrégat et le validateur qui lit un service. Décision : la consigne, sans template de plus (PB-117). `hardslice-domain-service`, `hardslice-enum` et `hardslice-contract-service` vont en section 9 : la forme qu'Ottawa a fixée tient en une phrase chacune, et un template n'écrirait qu'un fichier vide bien placé.
    5. Le dépôt existant et `.claude/` (entrées de 1.1). Le `.gitignore` généré n'ignore pas `.claude/settings.local.json`, et `docs/getting-started.md` ne dit rien d'une génération dans un dépôt qui a déjà ses fichiers. L'entrée suggère aussi de ne protéger que les fichiers que HardSlice écrit dans `.claude/`. Écart : la protection reste sur tout le dossier, parce qu'un fichier que HardSlice n'écrit pas peut quand même changer ses garde-fous (`settings.local.json` peut désactiver les hooks par `disableAllHooks`, un sous-agent de `.claude/agents/` ou une skill déclarent leurs propres hooks). La consigne dit où mettre le fichier d'un autre outil, comme Ottawa l'a fait (`.git/info/exclude`). Décision : `.gitignore`, `getting-started.md` et la phrase de `AGENTS.md` (PB-118).
    6. Hors de `0.3.0-preview.2`, en section 9 : une application sans PostgreSQL, des vérifications hors .NET dans `hardslice.json` (`extraChecks`), un hook de fin de tour qui saute la partie .NET quand rien de .NET n'a changé, un build après l'édition d'une ressource embarquée, l'e-mail d'une commande (la boîte d'envoi, déjà différée).
    7. PB-113 (arbitrage 28) fait partie de `0.3.0-preview.2` : il passe avant la revalidation. PB-119 revalide les paquets et essaie la mise à niveau sur un clone jetable d'Ottawa. PB-120 publie, l'étiquette n'étant posée qu'après l'accord du mainteneur.

Critères communs à PB-114 à PB-120, comme pour PB-099 à PB-110 :

- Une ligne de `CHANGELOG.md` par ticket qui change ce que les paquets livrent, sous `0.3.0-preview.2`, avec le `git grep` des fichiers déjà générés qu'un ticket change dans un template d'élément (PB-112).
- `AGENTS.md` généré sous 150 lignes, dans les deux variantes.
- Vérification : `dotnet build --no-restore`, `dotnet test --no-build` et les groupes `--only` de la zone en local, commits sur `main` en local, poussés en une fois sur `ci/<ticket>` sans attendre la CI (PB-111). PB-119 lit chaque CI dans l'ordre, corrige le premier rouge, attend la sienne et pousse `main`.
- Le statut de chaque ticket nomme les entrées d'Ottawa qu'il ferme et le contournement qu'Ottawa peut retirer.

### PB-114 : Générer un objet valeur avec ses champs, `hardslice-value-object --fields`

Statut : fait le 24/11/2026. Ferme les entrées « hardslice-value-object, one `decimal Value` for value objects of several fields » (1.3), « ten value objects of a calculation rewritten whole » (1.12, pour la forme), « generated tests that do not compile block the tests of the reference cases written first » (1.14) de `ottawavsgatineau/docs/hardslice-friction.md`, et pour la forme celles de 1.13, 1.15 et 1.16 (arbitrage 29, point 1).

Correction du périmètre : aucun type du domaine n'a de règle générée. Une énumération dont le membre vaut 0 (`BookingStatus.Confirmed`) serait refusée par `== default`, et le compilateur refuse déjà un `null` passé à un paramètre non nullable (`Nullable` et `TreatWarningsAsErrors`). `add-aggregate` dit de refuser une valeur qu'une énumération ne définit pas avec `Enum.IsDefined`. Seule une chaîne requise vide est refusée par le code généré, avec son test. Contournement qu'Ottawa peut retirer : la réécriture de chaque objet valeur généré et de ses tests, et la mise à l'écart des tests générés le temps d'un run.

**Résultat observable**

`dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Sources --name Interpretation --fields Level:InterpretationLevel,Justification:string,Note:string?` écrit un `sealed record` dont le constructeur prend `level`, `justification` et `note`, refuse un `Level` à sa valeur par défaut et une `Justification` vide, chaque refus par une `DomainException`, et expose trois propriétés sans setter. Ses tests construisent une valeur valide, vérifient ce qu'elle tient et son égalité avec une autre construite des mêmes valeurs, et testent chaque refus. Ils compilent tels que générés. Sans `--fields`, le template écrit `Value:decimal`.

**Constat**

Ottawa, entrées de 1.3 à 1.16 : chaque objet valeur généré a été réécrit en entier, et ses tests générés ont cassé le build jusqu'à leur réécriture, le hook répétant leurs erreurs après chaque édition.

**Périmètre**

- `--fields` : noms PascalCase, types `string`, `bool`, `int`, `long`, `decimal`, `double`, `Guid`, `DateOnly`, `TimeOnly`, `DateTimeOffset`, ou un type du domaine en PascalCase (un autre objet valeur, une énumération), chacun suivi de `?` quand il est optionnel. Règle générée : une chaîne requise ne peut être vide, un type du domaine requis ne peut valoir sa valeur par défaut (`null` pour un record, `0` pour une énumération). Un type de base autre que `string` et un champ optionnel n'ont pas de règle générée. Le marqueur `TODO(hardslice):` reste, pour les règles propres aux valeurs.
- Refus avec le code 105 : liste mal formée, nom en double, nom du type lui-même, nom d'un membre de tout record (`Equals`, `GetHashCode`, `ToString`, `GetType`, `Deconstruct`, `EqualityContract`, `PrintMembers`). Un nom dont la forme camelCase est un mot clé de C# devient un paramètre `@<nom>`.
- Tests générés : une valeur valide de chaque type de base, et pour un type du domaine une propriété du test qui lève `NotImplementedException` avec un marqueur `TODO(hardslice):` tant qu'elle ne rend pas une valeur valide.
- Les instructions affichées ne supposent plus une requête : une `DomainException` est répondue par 400 quand une slice construit l'objet valeur d'une requête, et arrête l'application quand il est construit au démarrage (PB-115).
- `add-aggregate` : `--fields`, l'égalité d'un objet valeur qui tient une liste (`Equals` et `GetHashCode` écrits à la main, avec l'exemple) et le changement de forme après la génération (ses tests se réécrivent dans la même édition). `docs/item-templates.md`, `AGENTS.md` (règle d'or 4, sans ligne de plus), `TemplatePackageTests`, la sonde `probe_value_object_template`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : chaque refus avec le code 105, la génération sans `--fields` (`Value:decimal`) et avec des champs de chaque sorte, le build sans diagnostic HardSlice, puis le check qui échoue sur les seuls marqueurs, et la complétion de référence qui le fait passer.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-115 : Construire au démarrage un service qu'un module lit, avec `AddSingletonBuiltAtStart`

Statut : fait le 24/11/2026. Ferme les entrées « a store loaded at startup that several modules read, placed in the public contract of a module » (1.4, pour la validation au démarrage), « a module whose registration translates the store that another module loads at startup » (1.12) et, pour l'ordre des modules, « HS012 and HS016, the central query composes three modules » (1.17) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 29, point 2).

`AddSingletonBuiltAtStart<TService>(factory)` enregistre la fabrique et un `IStartupFilter` qui reçoit le service : le serveur le construit en démarrant, après l'enregistrement de tous les modules, sous `AppFactory` aussi, qui ne retire que les services hébergés. Cinq tests du template (construit une fois depuis un service enregistré après lui, exception de la fabrique, `null` refusé, construit au démarrage sous `AppFactory`, `CreateClient()` qui lève l'exception de la fabrique). Contournement qu'Ottawa peut retirer : la construction des catalogues pendant l'enregistrement des services et la relecture de l'`IServiceCollection`, donc l'ordre imposé des lignes de `Program.cs`.

**Résultat observable**

`services.AddSingletonBuiltAtStart(provider => TaxationReference.From(provider.GetRequiredService<ReferenceCatalog>()))`, dans `Add<Module>Module`, enregistre la fabrique, quel que soit l'ordre des modules dans `Program.cs`, et construit le service quand l'hôte démarre : une exception de la fabrique arrête l'application avant sa première requête, et fait échouer la création de chaque `AppFactory` d'un test d'intégration.

**Constat**

Ottawa, entrées de 1.4, 1.12 et 1.17 : `AddTaxationModule` et `AddComparisonModule` relisent dans l'`IServiceCollection` les instances qu'un autre module y a enregistrées, et échouent si `Program.cs` change l'ordre de leurs lignes. Un service hébergé qui validerait au démarrage ne tourne jamais sous `AppFactory`.

**Périmètre**

- `src/MyApp/Shared/Persistence/BuiltAtStartServiceCollectionExtensions.cs` (nouveau) : la fabrique enregistrée en singleton, et un `IStartupFilter` qui la résout, que le serveur web exécute en démarrant, `AppFactory` compris, sans service hébergé.
- Tests : unitaires dans `tests/MyApp.Tests/Shared/Persistence/`, et d'intégration (une fabrique qui lève fait échouer le démarrage d'une `AppFactory`).
- `AGENTS.md` (la ligne `Shared/Persistence/` de la carte), `HS017.md` (le rôle de `Persistence`), `add-module` (un module qui construit ses valeurs depuis le contrat d'un autre).

**Cas vérifiés**

- Une fabrique qui lit le service d'un module enregistré après elle est construite au démarrage, une seule fois.
- Une fabrique qui lève arrête l'hôte au démarrage, et l'`AppFactory` d'un test échoue avec son exception.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-116 : Générer une requête qui calcule sans agrégat stocké, `hardslice-query --result computed`

Statut : fait le 24/11/2026. Ferme les entrées « hardslice-query, no form for a query that computes without a stored aggregate » (architecture), « a query without stored aggregate written by hand » (1.5), « the DTO of a list is named in the plural for each of its elements » (1.5) et « the central query written by hand on the form of `--result summary` » (1.17) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 29, point 3).

`--result computed` refuse `--aggregate`, que les autres résultats exigent désormais par un refus (`refuseMissingAggregate`), prend `--parameters` en filtres facultatifs et répond `Ok` seul. `--dto <Name>` nomme le DTO de tout résultat, et les deux templates de slice refusent `--route ""`, qui retombait sur le nom de la slice. `add-slice` dit aussi comment rendre un filtre facultatif et comment un validateur reçoit un service. La sonde `probe_computed_query`, jouée seule sur la solution d'exemple, couvre les refus, les deux formes, le check sur leurs seuls tests `TODO(hardslice):` et la complétion de référence. Contournement qu'Ottawa peut retirer : la slice générée contre un agrégat jetable puis recopiée, et le DTO renommé au singulier à la main.

**Résultat observable**

`dotnet new hardslice-query --project src/MyApp/MyApp.csproj --module Comparison --name CompareHouseholds --result computed --parameters Year:int,Income:decimal --route /` génère la slice sans `--aggregate` : son handler ne lit pas `AppDbContext` et calcule le DTO à partir des services du module qu'il reçoit (marqueur `TODO(hardslice):`), son endpoint répond `Ok<CompareHouseholdsDto>` seul, son validateur et ses tests du 400 couvrent ses filtres. Sans `--parameters`, la requête n'a ni filtre ni validateur. `--dto <Name>` nomme le DTO de toutes les formes, comme `--dto SourceDto` pour la liste de `GetSources`.

**Constat**

Ottawa, entrées de 1.5 et 1.17 : `GetSources` et `CompareHouseholds`, écrits à la main après une génération contre un agrégat jetable dans une copie jetable de la solution, le 404 de `--result summary` retiré faute de cas, et un DTO au pluriel pour chaque élément d'une liste.

**Périmètre**

- Le template `hardslice-query` : le choix `computed`, `--aggregate` refusé avec lui, `--dto`, et `--route ""` refusé (il retombait sans un mot sur le nom de la slice).
- `add-slice` : la forme `computed`, un validateur qui reçoit un service de son module par son constructeur et son test unitaire, un filtre rendu optionnel (sa règle et sa clé du test du 400 retirées, un test de la requête sans lui) et `--route /`.
- `AGENTS.md` (étape 2, sans ligne de plus), `docs/item-templates.md`, `TemplatePackageTests`, la sonde `probe_query_template`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : `--result computed` avec et sans filtres, refusé avec `--aggregate`, `--dto` sur une liste, `--route ""` refusé avec le code 105, le check qui échoue sur les seuls marqueurs puis passe après la complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-117 : Dire où vont un service du domaine, une énumération, un service du contrat et un test de données

Statut : fait le 24/11/2026. Ferme les entrées « no place for reference data that several modules read », « hardslice-value-object, no shared kernel for value objects every module uses », « no template nor guidance for the enumerations of the domain », « hardslice-module, a module made only of value objects works », « no template for a service of a module's public contract », « HS018, a test of data that follows no slice », « a domain service that composes several value objects has no form of its own », « a second plan computed like the first is duplicated whole » et « the federal tax of a resident of Quebec duplicates that of Ontario » de `ottawavsgatineau/docs/hardslice-friction.md`, pour la consigne (arbitrage 29, point 4).

Sans template de plus : `add-aggregate` a les sections « Enumerations of the domain », « A computation that composes several value objects » (une `static class` pure du domaine, ou un objet valeur que deux autres tiennent, jamais un record de base) et « A value object that several modules use ». `add-module` dit qu'un module peut commencer sans agrégat et a la section « The public contract of a module ». `HS017.md` et `AGENTS.md` placent un stockage qui construit les types du domaine d'un module dans le contrat de ce module, `HS018.md` place le test d'un fichier de données dans le dossier du module qui le lit, ou dans `tests/MyApp.Tests/Data/` tant qu'aucun ne le lit. Contournement qu'Ottawa peut retirer : aucun dans le code, ses compléments de D6 rejoignent la consigne.

**Résultat observable**

`add-aggregate` dit quand un calcul sort des objets valeur pour un service du domaine (il compose les résultats de plusieurs d'entre eux, ou deux objets valeur le partagent) et sa forme, celle d'une énumération du domaine, et où va un objet valeur que plusieurs modules utilisent. `add-module` dit qu'un module peut commencer par des objets valeur seuls, et ce que tient son contrat public, services compris. `HS018.md` dit où va le test d'un fichier de données qui ne suit aucun code.

**Périmètre**

- `add-aggregate`, `add-module`, `HS012.md` ou `HS017.md` (un service qui construit des types du domaine d'un module va dans le contrat de ce module, `Shared/Persistence` garde les stockages d'octets), `HS018.md`, `AGENTS.md` sans ligne de plus.
- `TemplatePackageTests` : les phrases nouvelles, dans les deux variantes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-118 : Générer dans un dépôt existant, et ignorer les réglages locaux de Claude Code

Statut : fait le 24/11/2026. Ferme les entrées « hardslice-api, the generated `.gitignore` leaves `.claude/settings.local.json` to be committed » et « generating into an existing repository is not documented, and `.claude/` is protected as a whole » de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 29, point 5).

Vérifié avant d'écrire la section : `dotnet new hardslice-api --output .` dans un dépôt qui tient déjà `README.md` et `docs/` ne touche pas ces fichiers, et avec un `AGENTS.md` et un `.gitignore` déjà là, il les liste en `Overwrite`, sort avec le code 73 et n'écrit rien. La sonde du `.gitignore` vérifie que git ne voit pas `.claude/settings.local.json`. Contournement qu'Ottawa peut retirer : la ligne `.claude/settings.local.json` de son `.gitignore`. `dotnet hardslice upgrade` fusionne `.gitignore` en trois voies, et l'essai de PB-119 sur un clone d'Ottawa y a laissé un conflit entre sa ligne et celle du template, résolu en gardant celle du template.

**Résultat observable**

Le `.gitignore` généré ignore `.claude/settings.local.json`. `docs/getting-started.md` a une section « Generating into an existing repository » : `--output .`, les fichiers qui entrent en collision (`dotnet new` refuse et n'écrit rien, code 73), les instructions d'un autre outil à déplacer, et pourquoi `.claude/` reste protégé en entier. `AGENTS.md` dit, dans sa liste des fichiers protégés, qu'un fichier qu'un autre outil écrit dans `.claude/` reste hors de git (`.git/info/exclude`).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-119 : Revalider les paquets après PB-113 à PB-118, pour la mise à niveau d'Ottawa vs Gatineau

Statut : fait le 24/11/2026. Comme PB-110 : README racine, de l'outil et du paquet de templates à jour des tickets, paquets reconstruits par `scripts/pack-local.sh` (PB-113), `scripts/verify-published.sh` sur eux, CI de chaque branche `ci/` lue dans l'ordre, puis `main`. Essai de `dotnet hardslice upgrade` sur un clone jetable d'Ottawa (jamais le dépôt lui-même), avec un home et un `NUGET_PACKAGES` à lui, et la procédure de sa mise à niveau, avec les contournements qu'il peut retirer d'après les statuts de PB-114 à PB-118.

Fait le 24/11/2026 : README racine, de l'outil et du paquet de templates à jour de `--fields`, `--result computed`, `--dto` et `AddSingletonBuiltAtStart`. Paquets reconstruits par `scripts/pack-local.sh` sous `0.3.0-preview.1.dev.1795543058`. `verify-published.sh` a d'abord échoué sur les notes de version, qu'il attendait à l'étiquette `v<version du pack>`, qui n'existe pas : `scripts/nupkg.py` vise désormais l'étiquette de la release qu'un build local précède (correctif de PB-113). Branches `ci/pb-113` à `ci/pb-118` poussées le 24/11/2026, chacune sur le commit de son ticket. Le correctif de la sonde de PB-116 a été remonté juste après lui avant la poussée, pour que les branches suivantes n'héritent pas de son échec.

Essai de mise à niveau sur un clone jetable d'Ottawa (commit `0cfa2ab`, ses modifications non commitées restées dans le dépôt), avec un home, un `NUGET_PACKAGES` et un `nuget.config` à lui, au-dessus du clone, qui sert `HardSlice.*` depuis le dossier du pack et nuget.org (l'outil `0.3.0-preview.1` d'avant vient de nuget.org) :

1. `dotnet tool restore`, puis `dotnet tool update hardslice.tool --local --version <version>` : seul `.config/dotnet-tools.json` change.
2. `dotnet hardslice upgrade`, code 3 : 10 fichiers HardSlice réécrits (les skills `add-aggregate`, `add-module` et `add-slice` dans `.claude/` et `.agents/`, `.config/dotnet-tools.json`, `Directory.HardSlice.props`, `HS017.md`, `HS018.md`), 3 fichiers ajoutés (`BuiltAtStartServiceCollectionExtensions.cs` et ses deux tests), `AGENTS.md` fusionné sans conflit avec les nouvelles consignes, et un conflit dans `.gitignore`, entre la ligne `.claude/settings.local.json` qu'Ottawa avait ajoutée et celle du template. Le résoudre en gardant celle du template.
3. `dotnet hardslice check` passe : 996 tests unitaires, 91 d'architecture et 43 d'intégration. Il ne lit pas `.gitignore` : seul le code 3 de l'upgrade signale son conflit, à résoudre avant le commit.

Après la mise à niveau sur les paquets publiés de `0.3.0-preview.2`, Ottawa peut retirer : sa ligne de `.gitignore` (PB-118), la construction de ses catalogues pendant l'enregistrement des services et l'ordre imposé de `Program.cs`, au profit de `AddSingletonBuiltAtStart` (PB-115), ses requêtes calculées écrites à la main, qui peuvent rester telles quelles ou être régénérées avec `--result computed` (PB-116), et les compléments de D6 que la consigne reprend (PB-117). Ses objets valeur existants restent tels quels : `--fields` sert aux suivants (PB-114). La CI a fait tomber, sur les branches de PB-115 à PB-118, le test `Fails_the_start_of_the_application_when_its_factory_throws` de PB-115 : `Program` libère l'hôte après l'échec de son démarrage, sur son propre thread, pendant que `AppFactory` puis `DeferredHost` de `WebApplicationFactory` lisent encore ses services, et `CreateClient` lève alors `ObjectDisposedException`. `AppFactory` démarre désormais l'hôte avant de lire son logger, et le test lit l'exception de la fabrique dans les journaux de l'hôte, écrits avant cette libération. La sonde de PB-116 attendait encore le refus de `dotnet new` pour `--aggregate` manquant, désormais celui de HardSlice. Les runs rouges de `ci/pb-113` et `ci/pb-115` à `ci/pb-119` ont été annulés : `ci/pb-114` puis `ci/pb-120`, sur `8b6b17f`, sont verts, et `main` y a été poussé.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-119, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### PB-120 : Publier `0.3.0-preview.2`

Statut : fait le 24/11/2026. Version, lignes d'installation, liens des README à l'étiquette `v0.3.0-preview.2`, paragraphe « Status » du README et section datée de `CHANGELOG.md` dans un seul commit. Aucune règle à déplacer dans `AnalyzerReleases.Shipped.md` : `Unshipped.md` ne tient que son en-tête, et `## Release 0.3.0` couvre les préversions de 0.3.0. Étiquette annotée `v0.3.0-preview.2` sur `8b6b17f` après la CI verte et l'accord du mainteneur, run de release 45463627380 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget`, `verify`), release GitHub en préversion avec la section du changelog. Prévu, comme PB-051 : `Directory.Build.props` à `0.3.0-preview.2`, les lignes d'installation des README, la section de `CHANGELOG.md` datée, l'étiquette annotée `v0.3.0-preview.2` sur le commit de PB-119 après l'accord du mainteneur, l'approbation de l'environnement `nuget` par le mainteneur, `verify` vert, et la release GitHub. Ottawa se met ensuite à niveau sur les paquets publiés.

**Acceptation**

```text
scripts/verify-published.sh 0.3.0-preview.2 <dossier> --clean
```

### Après la publication : vers `0.3.0-preview.3`

### Arbitrage validé le 25/11/2026, après la phase 2 d'Ottawa vs Gatineau

Ottawa vs Gatineau est passé à `0.3.0-preview.2` le 24/11/2026 (sa tâche 2.H), puis a mené les tâches 2.4, 2.5, 2.8, 2.14 et 2.15 de sa phase 2. Son journal `ottawavsgatineau/docs/hardslice-friction.md` compte 26 entrées de plus depuis l'arbitrage 29, toutes ouvertes au 25/11/2026. Validé par le mainteneur le 25/11/2026 : toute la recommandation.

30. **Contenu de `0.3.0-preview.3` (PB-121 à PB-128).** Les entrées se ramènent à six sujets, un ticket chacun, puis la revalidation et la publication.
    1. `hardslice-value-object --fields` ne prend pas de liste (entrées de 2.H, 2.4, 2.5, 2.8, 2.14 et 2.15, six fois). À chaque fois, la liste, sa copie, ses règles, `Equals` et `GetHashCode` sont écrits à la main, et les tests générés réécrits. En 2.15, le contournement déforme le domaine : les quatre réductions de l'allocation canadienne pour enfants sont devenues quatre champs nommés, ce qui ne tient que pour une liste de longueur fixe. Et un champ d'un type du domaine d'un autre module n'écrit pas son `using` (entrées de 2.8, 2.14 et 2.15, trois modules, 23 fichiers pour `Benefits`). Le journal dit que le template connaît le type : c'est faux, il ne vérifie que la forme PascalCase du nom et ne peut pas trouver son namespace. La cause est la décision de PB-117 (un objet valeur commun reste dans le premier module qui en a eu besoin). Option A : un type qualifié par son module, `Amount:Taxation.Money`, qui écrit le `using` du module dans l'objet valeur et dans ses tests. Option B : rouvrir le noyau partagé du domaine. Décision : `Name:Type[]` et l'option A (PB-121). Les valeurs valides générées qui suivraient le type (entrée de 2.4) ne sont pas reprises : le template ne connaît ni les membres d'une énumération ni la règle d'une année, et la propriété à marqueur de PB-114 dit déjà de fournir une valeur valide.
    2. `--result computed` ne rend qu'un DTO (entrée de 2.H). `GetSources` reste écrit à la main sur la forme de `--result filtered`, et la phase 4 d'Ottawa en ajoute un second (`GetHouseholdArchetypes`). Décision : une liste calculée, sans `--aggregate`, dont `--dto` nomme l'élément (PB-122).
    3. `AddSingletonBuiltAtStart` sous test (entrée de 2.H). Le logger qui lit l'exception d'un démarrage en échec est privé à `BuiltAtStartTests` (`ErrorLogs`), et Ottawa l'a recopié (`StartFailure`). Remplacer un stockage dans un test reconstruit au démarrage chaque service construit depuis lui, ce que rien ne dit : neuf tests d'Ottawa sont tombés à `CreateClient`. Décision : une méthode publique d'`AppFactory` qui rend l'exception d'un démarrage en échec, et la phrase dans `add-module` (PB-123).
    4. La mise à niveau (entrées de 2.H). Les templates d'élément installés restent à la version précédente après `dotnet hardslice upgrade` : un template refusé l'a montré, mais une option qui existait déjà génère l'ancienne forme sans un mot. Décision : la ligne `dotnet new install` à la fin de l'upgrade, la section « Upgrading a generated solution » et un avertissement de `check` quand les templates installés ne sont pas à la version de l'outil (PB-124). Ensuite, le paragraphe des fichiers protégés d'`AGENTS.md` tient sur une ligne, donc une phrase changée par le projet et une phrase ajoutée par le template font un conflit de 900 caractères de chaque côté. Et la phrase « un mainteneur lance l'upgrade, jamais un agent » contredit la règle qu'Ottawa a écrite, ce qui rejouera ce conflit à chaque mise à niveau. Décision : un agent peut lancer l'upgrade quand sa tâche le demande, aux conditions d'Ottawa (arbre git propre, conflits résolus dans les seuls fichiers de l'application, aucun fichier protégé édité à la main, un commit à lui qui liste les fichiers protégés changés). Le garde-fou reste la relecture de ce commit et l'étiquette `hardslice-approved` de la CI. Et ce paragraphe s'écrit une phrase par ligne (PB-125).
    5. La consigne ne suit pas la forme réelle du service de calcul. `HouseholdBudget` est passé de 19 à 27 puis à 33 paramètres de constructeur (entrées de 2.H, 2.8, 2.14 et 2.15), et la phase 3 en ajoutera. PB-117 donne deux formes (une `static class` pure, ou un objet valeur que deux autres tiennent), et ce service n'est ni l'une ni l'autre. Ottawa a trouvé la bonne forme en 2.15 avec `BenefitsParameters` : un objet valeur des paramètres d'une année par module. Décision : la troisième forme dans `add-aggregate` (un service sans état, construit une fois au démarrage depuis ce qu'il compose, qui tient un objet valeur de paramètres par module plutôt que des valeurs éparses), sans template (`hardslice-domain-service` reste en section 9). Avec elle, les autres manques de la consigne (entrées de 2.4, 2.5, 2.8, 2.14 et 2.15) : les records privés d'un service statique, un objet valeur partagé qui porte les étapes d'une trace, un champ ajouté à un objet valeur existant, un filtre facultatif qui en exige un autre, le nom de l'erreur d'un élément d'un filtre répété (`child[1]`), la classe des codes qu'un module lit et écrit (`ReferenceNames`), le lecteur des fichiers de référence dans le contrat du module qui possède le stockage, et un module dont le calcul prend en paramètres les résultats des autres (PB-126).
    6. Hors de `0.3.0-preview.3`, en section 9 : un type énumération et un type liste dans `--parameters` (entrées de 1.5, 2.4 et 2.14 : la chaîne vérifiée contre ses codes donne le 400 qui nomme le champ, la consigne de PB-126 suffit), une option qui ajoute un champ à un objet valeur existant (entrées de 2.4 et 2.15), la comparaison d'une slice à la forme de son template (`--dry-run`, entrée de 2.H). Les points différés par l'arbitrage 29 restent en section 9 : aucune entrée nouvelle ne les appuie.
    7. PB-127 revalide les paquets et essaie la mise à niveau sur un clone jetable d'Ottawa. PB-128 publie, l'étiquette n'étant posée qu'après l'accord du mainteneur.

Côté Ottawa, sans rien changer à HardSlice : l'entrée « a part of a response that is not a line item » (2.5) a pour verdict « rule working as intended » et peut se fermer, `HouseholdBudget` peut prendre la forme de `BenefitsParameters` sans attendre PB-126, et une friction qui revient gagnerait à compter ses occurrences sur son entrée d'origine plutôt qu'à en ouvrir une nouvelle.

Critères communs à PB-121 à PB-128, comme pour PB-114 à PB-120 :

- Une ligne de `CHANGELOG.md` par ticket qui change ce que les paquets livrent, sous `0.3.0-preview.3`, avec le `git grep` des fichiers déjà générés qu'un ticket change dans un template d'élément (PB-112).
- `AGENTS.md` généré sous 150 lignes, dans les deux variantes.
- Vérification : `dotnet build --no-restore`, `dotnet test --no-build` et les groupes `--only` de la zone en local, commits sur `main` en local, poussés en une fois sur `ci/<ticket>` sans attendre la CI (PB-111). PB-127 lit chaque CI dans l'ordre, corrige le premier rouge, attend la sienne et pousse `main`.
- Le statut de chaque ticket nomme les entrées d'Ottawa qu'il ferme et le contournement qu'Ottawa peut retirer.

### PB-121 : Donner à `hardslice-value-object --fields` un champ liste et un type d'un autre module

Statut : fait le 26/11/2026. Ferme les entrées « hardslice-value-object refuses a list field » (2.5, 2.8, 2.15), « a list field generated as a single value » (2.14), pour la liste celles de 2.H et 2.4 sur `HouseholdBudget` et `ComparisonResult`, et « a field of a domain type of another module generates no `using` » (2.8), « the `using` of another module missing again » (2.14), « twenty-three value objects of `Benefits` generated without the `using` of `Taxation` » (2.15) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 1).

`--fields` prend `<Type>[]` pour tout type de base ou du domaine, sans `?` sur la liste, avec `?` sur l'élément d'un type du domaine seul, et `<Module>.<Type>`, seul ou en liste. Une liste est prise en `IEnumerable<T>`, copiée par `ToList().AsReadOnly()` dans une propriété `IReadOnlyList<T>`, refusée absente, et refusée quand elle tient un élément manquant (`Contains(default!)`, qui couvre aussi le 0 d'une énumération) sauf pour un élément `?` ou d'un type de base valeur. Le record écrit alors `Equals` (`SequenceEqual` sur chaque liste, `Equals(a, b)` sur les autres champs) et `GetHashCode`, dans un bloc `#if (HasListField)`. Un type d'un autre module est écrit sans son préfixe, et le `using <App>.Domain.<Module>;` entre une fois par module dans l'objet valeur et ses tests, jamais pour son propre module. Les tests générés ont la valeur valide d'une liste de base (`[1]`, `["value"]`), un marqueur pour une liste du domaine, le test de chaque refus (`null!`, `[default!]`), et l'égalité de `Valid()` construit deux fois porte sur des listes égales mais distinctes. `[]` sur un type inconnu, `[]?`, `int?[]` et un préfixe mal formé sont refusés avec le code 105 par `refuseUnknownFieldType`, dont le message nomme les deux formes. `add-aggregate` (champs, égalité d'une liste, objet valeur de plusieurs modules) et `docs/item-templates.md` sont à jour. Tests : `Value_object_item_template_holds_a_list_and_a_type_of_another_module`, la théorie des refus et celle du message dans `TemplatePackageTests`, et la sonde `probe_value_object_lists`, appelée par `probe_value_object_template` : un module `Ledger` généré, un objet valeur sur `<module>.<held>` seul, en liste et en liste à élément `?`, des listes de `string` et d'`int`, cinq refus en 105, le build sans diagnostic HardSlice, le check qui échoue sur les seuls tests de `LedgerSchedule`, puis passe après la complétion de référence. `dotnet build --no-restore`, `dotnet test --no-build` (1509 tests) et `scripts/test-template.sh --only sample-items,blank-items` verts en local. La CI de `ci/pb-121` est verte sur chaque groupe (run 45730300696, lue par PB-127). Contournements qu'Ottawa peut retirer : la liste, sa copie, ses règles d'absence, son `Equals` et son `GetHashCode` écrits à la main (`HouseholdBudget`, `ComparisonResult`, `WithholdingBrackets`, `InstalmentSchedule`, `CashFlow`, `Household`, `CreditRateSchedule`), les quatre champs nommés des réductions de l'allocation canadienne pour enfants, qui peuvent redevenir `Reductions:CanadaChildBenefitReduction[]`, et le `using OttawaVsGatineau.Domain.Taxation;` ajouté à la main avec `Amount:Taxation.Money`. Un objet valeur déjà écrit garde sa forme : seul un objet valeur généré à nouveau en profite.

**Résultat observable**

`dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Childcare --name CreditRateSchedule --fields Tiers:CreditRateTier[],Ceiling:Taxation.Money` écrit un `sealed record` dont le constructeur prend un `IEnumerable<CreditRateTier>`, le copie dans une liste en lecture seule exposée en `IReadOnlyList<CreditRateTier>`, refuse une liste `null` ou qui tient un élément `null` par une `DomainException`, et écrit `Equals` et `GetHashCode` sur la séquence. `Ceiling` est un `Money`, et le fichier et ses tests commencent par `using MyApp.Domain.Taxation;`. Les tests générés compilent tels que générés, vérifient l'égalité de deux valeurs construites de listes égales mais distinctes, et chaque refus.

**Constat**

Ottawa, entrées de 2.H à 2.15 : six fois une liste écrite à la main avec son égalité, une fois aplatie en quatre champs nommés, et trois modules dont chaque fichier généré sur `Money` ou `Rate` n'a pas compilé avant l'ajout du `using` à la main.

**Périmètre**

- `--fields` : `<Type>[]` pour tout type déjà accepté (base ou domaine), sans `?` sur la liste (une liste vide dit l'absence), `?` permis sur l'élément d'un type du domaine si la règle « aucun élément manquant » ne s'applique pas. Une liste vide n'a pas de règle générée : le marqueur `TODO(hardslice):` reste pour les règles propres (au moins un élément, l'ordre).
- `<Module>.<Type>` pour un type du domaine d'un autre module, `Module` en PascalCase : le type écrit sans son préfixe, le `using MyApp.Domain.<Module>;` dans l'objet valeur et ses tests, une seule fois par module, jamais pour le module de l'objet valeur lui-même. Les deux formes se combinent (`Steps:Taxation.ComputationStep[]`).
- Refus avec le code 105 : `[]` sur un type inconnu, `[]?`, un préfixe de module mal formé. Le message du refus de type inconnu nomme les deux formes nouvelles.
- `add-aggregate` : la section de l'égalité d'un objet valeur qui tient une liste renvoie à `[]`, et l'objet valeur commun à plusieurs modules à `<Module>.<Type>`. `docs/item-templates.md`, `TemplatePackageTests`, la sonde `probe_value_object_template`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : une liste d'un type de base et d'un type du domaine, un type d'un autre module, seul et en liste, chaque refus nouveau avec le code 105, le build sans diagnostic HardSlice, puis le check qui échoue sur les seuls marqueurs et passe après la complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-122 : Générer une liste calculée sans agrégat stocké avec `hardslice-query`

Statut : fait le 26/11/2026. Ferme l'entrée « hardslice-query, no computed form for a list without stored aggregate (`GetSources`) » (2.H) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 2).

`--result computed-many` génère une query sans `--aggregate`, qu'elle refuse comme `computed` avec un message à elle (code 105). Sa query rend `IQuery<IReadOnlyList<Dto>>`, son handler ne lit pas `AppDbContext` et lève avec `TODO(hardslice):` jusqu'à ce qu'il reçoive les services du module et calcule chaque élément, et son endpoint répond `Ok<IReadOnlyList<Dto>>` seul. `--dto` nomme l'élément, `--parameters` reste facultatif avec son validateur, ses tests unitaires et le test du 400, et le test d'intégration lit `Dto[]` et échoue avec `TODO(hardslice):` jusqu'à ce qu'il vérifie chaque élément et leur ordre. `ResultIsComputed` couvre les deux choix, `ResultIsComputedMany` la liste, et les lignes d'enregistrement impriment `IRequestHandler<Query, IReadOnlyList<Dto>>`. Le refus d'un agrégat manquant et celui d'un `--parameters` inutile nomment `computed-many`. La commande du Résultat observable prend `--parameters Year:int,Status:string` : `--parameters` ne prend pas de `?`, un filtre facultatif reste la modification d'`add-slice` (« optional filter »), comme pour les autres résultats. `add-slice`, `AGENTS.md` (étape 2, sans ligne de plus) et `docs/item-templates.md` sont à jour. Tests : `Query_item_template_computes_a_list_of_dtos_from_the_services_of_its_module_without_aggregate` et les tests de `computed` et des choix mis à jour dans `TemplatePackageTests`, et la sonde `probe_computed_query`, appelée désormais dans `sample-items` et dans `blank-items` : la liste calculée avec un filtre et `--dto`, et sans filtre, refusée avec `--aggregate` avec et sans filtre, le check qui échoue sur les seuls tests `Computes_its_dtos_from_its_filters` et `Computes_its_dtos`, puis passe après la complétion de référence (chaque handler calcule sa liste depuis `TimeProvider`). `probe_query_template` attend le nouveau message de l'agrégat manquant. `dotnet build --no-restore`, `dotnet test --no-build` (1510 tests) et `scripts/test-template.sh --only sample-items,blank-items` verts en local. La CI de `ci/pb-122` est verte sur chaque groupe (run 45738102206, lue par PB-127). Contournement qu'Ottawa peut retirer : `GetSources` écrit à la main sur la forme de `--result filtered`, qui peut être régénéré avec `--result computed-many --parameters Year:int,Status:string --dto SourceDto` sans changer sa réponse HTTP, et `GetHouseholdArchetypes` de la phase 4 peut l'être d'emblée. Une slice déjà écrite garde sa forme.

**Résultat observable**

`dotnet new hardslice-query --project src/MyApp/MyApp.csproj --module Sources --name GetSources --result computed-many --parameters Year:int?,Status:string? --dto SourceDto` génère la slice sans `--aggregate` : son handler ne lit pas `AppDbContext` et calcule un `IReadOnlyList<SourceDto>` à partir des services du module (marqueur `TODO(hardslice):`), son endpoint répond `Ok<IReadOnlyList<SourceDto>>` seul, son validateur et ses tests du 400 couvrent ses filtres. Le nom du choix est fixé par le ticket, sur le modèle de `many` et `computed`.

**Constat**

Ottawa, entrée de 2.H : `GetSources` ne peut pas être régénéré avec `--result computed` sans envelopper sa liste dans un objet, ce qui change sa réponse HTTP. Il reste écrit à la main, et `GetHouseholdArchetypes` suivra en phase 4.

**Périmètre**

- Le template `hardslice-query` : le choix de la liste calculée, `--aggregate` refusé avec lui comme avec `computed`, `--dto` qui nomme l'élément.
- `add-slice`, `AGENTS.md` (étape 2, sans ligne de plus), `docs/item-templates.md`, `TemplatePackageTests`, les sondes `probe_query_template` et `probe_computed_query`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : la liste calculée avec et sans filtres, refusée avec `--aggregate`, le check qui échoue sur les seuls marqueurs puis passe après la complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-123 : Lire depuis `AppFactory` pourquoi une application n'a pas démarré

Statut : fait le 26/11/2026. Ferme l'entrée « AddSingletonBuiltAtStart between three modules: the order is free, and a test that replaces a store rebuilds every service built from it » (2.H) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 3).

`AppFactory.cs` gagne `app.StartFailure<TException>()`, une extension de `WebApplicationFactory<Program>` (classe `AppFactoryStartFailures`), donc valable sur une `AppFactory` comme sur une instance dérivée par `WithWebHostBuilder`, la forme des tests d'Ottawa qui remplacent un stockage. Elle démarre une instance dérivée de celle-ci avec un fournisseur de journaux qui garde les exceptions des erreurs, puis rend la première `TException` des journaux de l'hôte, ou de l'exception levée et de ses `InnerException` : la correction de PB-119 tient, l'exception est lue dans les journaux écrits avant que `Program` libère l'hôte. Elle lève une `InvalidOperationException` qui le dit quand l'application démarre, et qui nomme les exceptions reçues quand le démarrage échoue sans `TException`. `BuiltAtStartTests` s'en sert, son logger privé `ErrorLogs` disparaît, et deux tests s'ajoutent (`Tells_a_test_of_a_failed_start_that_the_application_started`, `Tells_a_test_of_a_failed_start_the_exceptions_of_another_type_that_stopped_it`). `add-module` dit, dans « Values built when the application starts », qu'un test qui remplace un stockage par `WithWebHostBuilder` reconstruit chaque service construit au démarrage depuis lui, dans son module et les autres, et qu'il donne donc à ce stockage des données que leurs fabriques acceptent, ou enregistre aussi ces services, avec l'exemple de `StartFailure`. La ligne de `tests/MyApp.IntegrationTests/` de la carte d'`AGENTS.md`, qui nomme `KeepHostedService`, nomme aussi `StartFailure` (aucune ligne de plus). Test : `AppFactory_reads_the_exception_that_stopped_the_start_of_the_application` dans `TemplatePackageTests`, dans les deux variantes. Les README des paquets, qui nomment `HoldBeforeCommit`, sont repris par PB-127 comme PB-120 l'a fait. `dotnet build --no-restore`, `dotnet test --no-build` (1514 tests) et `scripts/test-template.sh --only sample,blank` verts en local. La CI de `ci/pb-123` est verte sur chaque groupe (run 45739290915, lue par PB-127). Contournement qu'Ottawa peut retirer : son `StartFailure` recopié du logger privé de `BuiltAtStartTests`, au profit de `app.StartFailure<ReferenceDataException>()` après la mise à niveau, qui fusionne `AppFactory.cs`. La consigne dit désormais pourquoi neuf de ses tests de `GetSources` sont tombés à `CreateClient`, et ce qu'un test qui remplace un stockage doit lui donner.

**Résultat observable**

Un test d'intégration lit l'exception qui a arrêté le démarrage de l'application par une méthode publique d'`AppFactory` (nom fixé par le ticket, par exemple `app.StartFailure<ReferenceDataException>()`), qui rend l'exception de la fabrique d'`AddSingletonBuiltAtStart` avec son message. `BuiltAtStartTests` s'en sert, et son logger privé `ErrorLogs` disparaît. `add-module` dit qu'un test qui remplace un stockage construit au démarrage reconstruit chaque service construit depuis lui, et qu'il doit donc enregistrer ces services, ou des données que leurs fabriques acceptent.

**Constat**

Ottawa, entrée de 2.H : `StartFailure`, recopié du logger privé de `BuiltAtStartTests` pour prouver qu'une donnée invalide de `data/` arrête le démarrage avec son fichier et son chemin JSON, et neuf tests de `GetSources` tombés à `CreateClient` après le passage à `AddSingletonBuiltAtStart`, parce que leur petit catalogue faisait refuser à `TaxationReference` sa traduction.

**Périmètre**

- `tests/MyApp.IntegrationTests/AppFactory.cs` et `Shared/Persistence/BuiltAtStartTests.cs` du template, `add-module`, la ligne de `AppFactory` dans la carte d'`AGENTS.md` si elle nomme ses méthodes, `TemplatePackageTests`.
- La correction de PB-119 tient : l'exception est lue dans les journaux de l'hôte, écrits avant qu'il soit libéré.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-124 : Mettre à jour les templates d'élément avec la mise à niveau

Statut : fait le 26/11/2026. Ferme l'entrée « dotnet hardslice upgrade, the item templates of `HardSlice.Templates` stay at the previous version » (2.H) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 4). `dotnet hardslice upgrade` finit, sur ses codes 0 et 3, par la ligne « Before generating anything with dotnet new, run 'dotnet new install HardSlice.Templates@<version de l'outil>' from the root of the solution » avec sa raison : `dotnet new` sert sinon les templates d'élément de la version installée avant, et une option qui existait déjà génère le code de cette version sans un mot. Essai sur ce VPS (SDK 10.0.401) : `dotnet new install` remplace la version installée sans `--force`, depuis NuGet.org comme depuis une source locale. La version installée est lue, fixée par le ticket, dans la liste de `dotnet new uninstall` (`InstalledTemplates`) : la ligne indentée `HardSlice.Templates`, puis la ligne suivante `<mot> : <version>`, ce qui tient aussi pour la sortie française (« Version : »), la bannière du premier lancement et la commande de désinstallation qui nomme le paquet. `ICommandRunner.Capture` prend un délai : passé 5 secondes, `dotnet new` est arrêté avec ses processus et la lecture ne donne rien. Le check complet lit la version avant le build, puis écrit après son verdict, sans le changer, sur la sortie d'erreur, l'avertissement « the item templates of dotnet new are those of HardSlice.Templates <installée>, not <outil> » avec la même commande `dotnet new install`. Il ne dit rien quand la version est la même (à la casse près), quand le paquet n'est pas installé (un runner de CI), quand `dotnet new` échoue ou dépasse le délai, ou quand la liste ne se lit pas. `check --build`, lancé après chaque édition, ne lance jamais `dotnet new`. Le hook de fin de tour, qui lance le check complet, transmet l'avertissement à l'agent avec un check qui échoue. L'aide de `check` et d'`upgrade`, le README de l'outil, la section « Upgrading a generated solution » de `docs/getting-started.md` (la commande devient la troisième étape, avec sa raison et l'avertissement du check) et `CHANGELOG.md` suivent. Aucun fichier généré ne change. Tests : `A_passing_check_warns_after_its_verdict_when_the_item_templates_installed_are_at_another_version` (sorties anglaise et française de `dotnet new uninstall`, délai de 5 secondes), `A_failing_check_warns_too_and_keeps_its_code`, la théorie `Check_says_nothing_of_the_item_templates_when_they_are_at_its_version_or_their_version_cannot_be_read`, `Check_build_never_reads_the_item_templates`, les deux tests du délai de `ProcessRunnerTests`, la dernière ligne des cas d'`UpgradeCommandTests` (codes 0 et 3), l'aide de `CliTests`, et les commandes de `CheckCommandTests` mises à jour. Dans le groupe `upgrade`, `probe_upgrade` vérifie dans les deux variantes la dernière ligne exacte de la première et de la seconde mise à niveau, puis installe dans la ruche de `dotnet new` du lancement (le `DOTNET_CLI_HOME` de `isolate_dotnet_cli_home`) le template du commit de départ packé sous `0.0.1-installed`, et attend du check de la solution fusionnée le code 0 et l'avertissement en dernière ligne, avant de le désinstaller. `dotnet build --no-restore`, `dotnet test --no-build` (1528 tests) et `scripts/test-template.sh --only upgrade,sample-hooks` verts en local. La CI de `ci/pb-124` est verte sur chaque groupe (run 45741628140, lue par PB-127). Contournement qu'Ottawa peut retirer : la phrase de la section sur la préversion de son `AGENTS.md` qui dit de lancer `dotnet new install HardSlice.Templates@<version>` après la mise à niveau, que la dernière ligne de l'upgrade et l'avertissement du check disent maintenant.

**Résultat observable**

`dotnet hardslice upgrade` finit en affichant la ligne `dotnet new install HardSlice.Templates@<version de l'outil>` à lancer avant de générer quoi que ce soit, avec la raison (sinon `dotnet new` sert les templates d'élément de la version précédente). La section « Upgrading a generated solution » de `docs/getting-started.md` en fait une étape. `dotnet hardslice check` affiche un avertissement, sans échouer, quand les templates d'élément installés ne sont pas à la version de l'outil, avec la même ligne, et ne dit rien quand il ne peut pas lire la version installée.

**Constat**

Ottawa, entrée de 2.H : après l'upgrade, `dotnet new hardslice-query ... --result computed --dto ComparisonDto` a échoué (`'computed' is not a valid value for --result`) parce que `HardSlice.Templates` restait à `0.3.0-preview.1`. Une option qui existait déjà aurait généré l'ancienne forme sans un mot.

**Périmètre**

- `UpgradeCommand.cs` (la dernière ligne de sa sortie), `CheckCommand.cs` (l'avertissement, avec un délai court et aucun échec si `dotnet new` ne répond pas, la façon de lire la version installée fixée par le ticket), l'aide de l'outil, `docs/getting-started.md`, le README de l'outil, les tests de l'outil.
- Le groupe `upgrade` de `test-template.sh` vérifie la ligne affichée.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade,sample-hooks
```

### PB-125 : Laisser un agent lancer la mise à niveau, et écrire une phrase par ligne dans le paragraphe des fichiers protégés

Statut : fait le 26/11/2026. Ferme les entrées « dotnet hardslice upgrade, reserved to a maintainer, while the work after it is an agent's » et « a conflict in `AGENTS.md` on the paragraph of the protected files » (2.H) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 4).

Le paragraphe des fichiers protégés de « Forbidden » s'écrit en neuf lignes, une phrase chacune, rendu identique en Markdown, et la liste reste la première phrase de la ligne `Protected files: `, que lisent `ClaudeHookTests` et `ProtectedPaths()`. La phrase « Never run `dotnet hardslice upgrade` ... a maintainer does » devient quatre lignes : l'upgrade seulement quand la tâche le demande, depuis un arbre git sans modification, puis le `dotnet new install` de sa dernière ligne (PB-124), les conflits résolus dans les seuls fichiers de l'application sans éditer un fichier protégé à la main, le résultat dans un commit à lui qui liste chaque fichier protégé changé pour la relecture d'un mainteneur, et jamais de sa propre initiative. L'étiquette `hardslice-approved` reste. L'aide de `upgrade` (`Cli.Usage`, donc `upgrade --help`), `docs/getting-started.md`, `docs/agent-loop.md` et les README de l'outil et du paquet de templates disent la même chose. Le paragraphe fait passer le fichier de 142 à 150 lignes avec l'exemple et de 149 à 157 sans : comme le Périmètre le prévoit, les dix tests de la limite comptent les lignes rendues (`MarkdownLines` de `TemplatePackageTests`, où une ligne qui continue un paragraphe compte avec celle qu'elle continue, et un titre, une ligne de tableau, un élément de liste, une condition du template, une ligne indentée et chaque ligne d'un bloc de code comptent seuls), ce qui laisse 142 et 149. `AGENTS.md` racine et `CONTRIBUTING.md` le disent. Tests : `Protected_files_paragraph_holds_one_sentence_per_line_and_lets_an_agent_run_the_upgrade_its_task_asks_for` dans les deux variantes (neuf lignes d'une phrase, les quatre phrases de l'upgrade, le paragraphe compté pour une ligne, aucune page qui garde « never an agent »), le test du `.gitignore` qui lit le paragraphe entier, l'aide de `upgrade` dans `CliTests`, et dans le groupe `upgrade` la sonde `probe_three_way_upgrade` : l'application change la phrase de l'upgrade comme Ottawa, le template de l'étape 2 change la phrase des hooks du même paragraphe et la fusion passe sans conflit en gardant les deux, celui de l'étape 3 change aussi la phrase de l'upgrade et le seul conflit du paragraphe tient cette phrase, une ligne de chaque côté. `dotnet build --no-restore`, `dotnet test --no-build` (1530 tests) et `scripts/test-template.sh --only upgrade,sample,blank` verts en local. La CI de `ci/pb-125` est verte sur chaque groupe (run 45743493031, lue par PB-127). Contournement qu'Ottawa peut retirer : sa phrase de l'upgrade écrite à la main dans « Forbidden », que le template dit maintenant aux mêmes conditions (Ottawa peut garder sa précision sur `docs/product/roadmap.md` sur sa propre ligne). La mise à niveau vers `0.3.0-preview.3` rencontre ce conflit une dernière fois, puisque chaque ligne du paragraphe change : garder les lignes du template et réécrire sa phrase sur sa ligne, comme le dit `CHANGELOG.md`.

**Résultat observable**

Le paragraphe des fichiers protégés de l'`AGENTS.md` généré s'écrit une phrase par ligne, rendu identique en Markdown. Il ne dit plus « Never run `dotnet hardslice upgrade` ... a maintainer does » mais qu'un agent la lance seulement quand sa tâche le demande, depuis un arbre git sans modification, qu'il résout les conflits dans les seuls fichiers de l'application, n'édite jamais un fichier protégé à la main, et met le résultat dans un commit à lui qui liste les fichiers protégés changés, pour la relecture d'un mainteneur (l'étiquette `hardslice-approved` de la CI reste). L'aide de `dotnet hardslice upgrade` et `docs/getting-started.md` disent la même chose. La fusion à trois voies d'un projet qui a changé une phrase de ce paragraphe ne laisse en conflit que cette phrase.

**Constat**

Ottawa, entrées de 2.H : un conflit des deux versions du paragraphe entier (900 caractères chacune), parce qu'il tient sur une ligne et que le mainteneur d'Ottawa avait changé la phrase de l'upgrade, que le template garde et qui conflictera à chaque mise à niveau.

**Périmètre**

- `AGENTS.md` des deux variantes, l'aide de `UpgradeCommand`, `docs/getting-started.md`, `CONTRIBUTING.md` si elle reprend la règle, `TemplatePackageTests` (les tests qui lisent ce paragraphe par ligne).
- La limite de 150 lignes : si les phrases du paragraphe la font dépasser, le test compte un paragraphe continué sur plusieurs lignes pour une ligne, et le ticket le dit dans son statut.
- Le groupe `upgrade` : une solution dont une phrase du paragraphe a changé se met à niveau avec un conflit limité à cette phrase.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade,sample,blank
```

### PB-126 : Dire la forme d'un service de calcul qui tient ses paramètres, et ce que la phase 2 d'Ottawa a écrit sans consigne

Statut : fait le 26/11/2026. Ferme pour la consigne les entrées « add-aggregate, a domain service that holds the parameters of a year fits neither form of the guidance » (2.H), « the domain service `HouseholdBudget` grows to nineteen, twenty-seven, thirty-three parameters » (2.8, 2.14, 2.15), « the federal tax of four situations computed once on a value object of the amounts » (2.4), « an optional filter of an enumeration in a computed query stays a string » (2.4), « a value object of phase 1 gains an optional field » (2.4), « the withholdings are a domain service of three pure functions » (2.5), « two optional parameters of a second adult, linked to each other » (2.8), « a reader of reference files shared by the contracts of two modules » (2.14), « a repeated parameter of the query string and the index of the element at fault » (2.14) et « a module that the roadmap saw depending on two others depends on none at start » (2.15) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 30, point 5). Leur part d'option de template est ailleurs : la liste de `--fields` (2.H, 2.4) est fermée par PB-121, le type énumération ou liste de `--parameters` (2.4, 2.14) et l'option qui ajoute un champ à un objet valeur (2.4, 2.15) restent en section 9.

`add-aggregate`, dans « A computation that composes several value objects » : les records de travail d'un service du domaine sont des records `private` imbriqués, sans rôle (HS901), et la troisième forme, un service sans état, `sealed class` du domaine à champs `readonly`, construit une fois au démarrage par un service du contrat de son module (`AddSingletonBuiltAtStart`), dont le constructeur prend un objet valeur de paramètres par module qu'il compose (`BenefitsParameters`), jamais les valeurs éparses, avec l'exemple de `HouseholdBudget(TaxationParameters, ChildcareParameters, BenefitsParameters)` et de son record privé `AdultFigures`. Puis un objet valeur partagé peut porter les étapes de la trace que la réponse montre, le détenteur qui le construit sachant quel formulaire donne le montant, et la sous-section « A field added to an existing value object » : générer à nouveau avant toute édition, sinon le dernier paramètre facultatif quand les appelants gardent leur appel, sa règle, ses tests (valeur valide, refus, défaut), l'égalité d'une liste et la migration d'un objet valeur stocké. `add-slice`, à l'étape 6 : un filtre facultatif qui en exige un autre (`When` sur chacun, la règle du filtre donné seul en tête de `Cascade(CascadeMode.Stop)`, le 400 à son nom), un filtre répété (`string[]?` lié par `[AsParameters]`, `RuleFor` sur la liste, `RuleForEach` sur l'élément, l'erreur `child[1]`, un jeton par élément, jamais une liste d'objets dans la chaîne de requête), et le filtre d'une énumération (`string?`, vérifié contre les codes de la classe du contrat, traduit par le handler, le code écrit dans la réponse), l'étape 4 y renvoyant. `add-module` : la classe statique des codes du contrat (`ComparisonNames`) et ses tests, un module dont le calcul prend en paramètres de son domaine les résultats des autres, enchaînés par le service qui compose, et le lecteur des fichiers de référence partagé dans le contrat du module qui possède le stockage (`ReferenceReader` à côté de `ReferenceCatalog` dans `Sources`). Les descriptions d'`add-slice` et d'`add-module` nomment ces cas (sous 1024 caractères). `AGENTS.md` inchangé, aucun template de plus. Test : `Agent_guidance_says_the_form_of_a_service_that_holds_its_parameters_and_what_the_phase_2_of_Ottawa_wrote_alone`, dans les deux variantes, rouge avant la consigne. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank` verts en local. La CI de `ci/pb-126` est verte sur chaque groupe (run 45745034263, lue par PB-127). Contournements qu'Ottawa peut retirer : aucun code n'est à changer, ses choix suivent désormais la consigne. `HouseholdBudget` peut prendre un objet valeur de paramètres par module (comme `BenefitsParameters`) au lieu de ses 33 paramètres, et la justification de D6 et de ses compléments dans `docs/architecture.md`, comme celles des Résultats de 2.8 et 2.14 sur le filtre lié et le filtre répété, peuvent renvoyer à `add-aggregate`, `add-slice` et `add-module`.

**Résultat observable**

La section « A computation that composes several value objects » d'`add-aggregate` a une troisième forme : un service sans état, `sealed class` du domaine construit une fois au démarrage par le contrat de son module, qui tient un objet valeur des paramètres d'une année par module qu'il compose (l'exemple de `BenefitsParameters`), jamais des dizaines de valeurs éparses, et dont les records de travail restent privés. `add-aggregate` dit aussi : les records privés d'une `static class` du domaine, ce que porte un objet valeur partagé qui tient les étapes d'une trace, et comment ajouter un champ à un objet valeur existant (dernier paramètre facultatif quand ses appelants ne doivent pas changer, sa règle, ses tests). `add-slice` dit : un filtre facultatif qui en exige un autre (`When` sur l'autre, l'erreur au nom du filtre donné seul), un filtre répété (`string[]?`, `RuleForEach`, l'erreur nommée `child[1]`), et une énumération passée en chaîne vérifiée contre la classe des codes du contrat du module. `add-module` dit : la classe des codes qu'un module lit et écrit dans ses réponses, le lecteur des fichiers de référence dans le contrat du module qui possède le stockage, et un module dont le calcul prend en paramètres les résultats des autres plutôt que de lire leurs contrats au démarrage.

**Constat**

Ottawa, phase 2 : `HouseholdBudget` à 33 paramètres de constructeur, et chacun de ces cas tranché seul, sans consigne, puis noté dans le journal.

**Périmètre**

- `add-aggregate`, `add-slice`, `add-module` des deux kits (`.claude/` et `.agents/`), `AGENTS.md` sans ligne de plus, `TemplatePackageTests` : les phrases nouvelles, dans les deux variantes.
- Aucun template de plus : `hardslice-domain-service` reste en section 9.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-127 : Revalider les paquets après PB-121 à PB-126, pour la mise à niveau d'Ottawa vs Gatineau

Statut : fait le 26/11/2026. Comme PB-119 : README racine, de l'outil et du paquet de templates à jour des tickets, paquets reconstruits par `scripts/pack-local.sh`, `scripts/verify-published.sh` sur eux, CI de chaque branche `ci/pb-121` à `ci/pb-126` lue dans l'ordre, le premier rouge corrigé dans un commit qui finit par son ticket, puis la CI de `ci/pb-127` verte sur chaque groupe et `main` poussé. Essai de `dotnet hardslice upgrade` sur un clone jetable d'Ottawa (jamais le dépôt lui-même), avec un home, un `NUGET_PACKAGES` et un `nuget.config` à lui, par un agent comme PB-125 le permet, avec la ligne d'installation de PB-124. Le statut donne la procédure de sa mise à niveau, les conflits vus, et les contournements qu'il peut retirer d'après PB-121 à PB-126.

Fait le 26/11/2026 : README racine et du paquet de templates à jour d'un champ liste `<Type>[]` et d'un type d'un autre module `<Module>.<Type>` dans `--fields`, de `--result computed-many` et d'`app.StartFailure<TException>()`, que le README du paquet nomme à côté de `HoldBeforeCommit` (PB-123). Le README de l'outil l'était déjà de PB-124 et PB-125. `dotnet build --no-restore` et `dotnet test --no-build` (1532 tests) verts. Paquets reconstruits par `scripts/pack-local.sh` sous `0.3.0-preview.2.dev.1795661534`, et `scripts/verify-published.sh` vert sur eux. CI des branches `ci/pb-121` à `ci/pb-126` lues dans l'ordre, toutes vertes sur chaque groupe : aucun correctif, aucun ticket à accuser.

Essai de mise à niveau sur un clone jetable d'Ottawa (commit `90d5f1b`, son dossier non suivi `.hallmark/` resté dans le dépôt), avec un home, un `DOTNET_CLI_HOME`, un `NUGET_PACKAGES` et un `nuget.config` à lui, au-dessus du clone, qui sert le dossier du pack et nuget.org (l'outil et les templates d'élément `0.3.0-preview.2` d'avant viennent de nuget.org). La mise à niveau a été lancée par l'agent de PB-127, comme le permet PB-125 :

1. Depuis un arbre git propre, `dotnet tool restore`, puis `dotnet tool update hardslice.tool --local --version <version>` : seul `.config/dotnet-tools.json` change.
2. `dotnet hardslice upgrade`, code 3 : 8 fichiers HardSlice réécrits (les skills `add-aggregate`, `add-module` et `add-slice` dans `.claude/` et `.agents/`, `.config/dotnet-tools.json`, `Directory.HardSlice.props`), aucun fichier ajouté, 2 fichiers de l'application mis à jour sans fusion, qu'Ottawa n'avait pas changés (`AppFactory.cs`, qui gagne `StartFailure`, et `BuiltAtStartTests.cs`), et un seul conflit, dans `AGENTS.md`. La dernière ligne donne la commande `dotnet new install HardSlice.Templates@<version>`.
3. Le conflit est celui que PB-125 annonçait : le paragraphe des fichiers protégés, dont Ottawa avait réécrit la phrase de l'upgrade et dont chaque ligne change. Le résoudre en gardant les neuf lignes du template, puis en écrivant la précision d'Ottawa sur sa propre ligne, après celle de l'upgrade : « The task that asks for it is a task of `docs/product/roadmap.md` (decision of the maintainer, 2026-11-24), which runs `dotnet tool update hardslice.tool --local --version <version>` first, and never weakens a rule. » Le reste d'`AGENTS.md` (la ligne de la carte qui nomme `StartFailure`) a fusionné sans conflit.
4. `dotnet hardslice check` passe avant le `dotnet new install` (1951 tests unitaires, 91 d'architecture et 124 d'intégration), et finit par l'avertissement de PB-124, « the item templates of dotnet new are those of HardSlice.Templates 0.3.0-preview.2 », sans échouer. Après `dotnet new install HardSlice.Templates@<version>`, qui remplace la version installée, il passe sans avertissement.
5. Le résultat dans un commit à lui qui liste les fichiers protégés changés : les six skills, `.config/dotnet-tools.json`, `Directory.HardSlice.props` et les trois fichiers de `.hardslice/generation/` (`AGENTS.md`, `AppFactory.cs`, `BuiltAtStartTests.cs`), pour la relecture du mainteneur et l'étiquette `hardslice-approved`.

Sur le clone mis à niveau, ensuite : `StartFailure.cs` supprimé et ses deux tests (`ReferenceCatalogTests`, `TaxationReferenceTests`) réécrits en `app.StartFailure<ReferenceDataException>()`, sans `ConfigureLogging`, le check passe avec ses 124 tests d'intégration. `hardslice-value-object --module Benefits --fields Reductions:CanadaChildBenefitReduction[],Ceiling:Taxation.Money,Rates:decimal[]` écrit `using OttawaVsGatineau.Domain.Taxation;`, les deux listes en `IReadOnlyList<T>` et leurs refus, et `hardslice-query --module Sources --result computed-many --parameters Year:int,Status:string --dto TrialSourceDto` sa liste calculée : les deux compilent sans diagnostic une fois les lignes d'enregistrement imprimées appliquées (HS015 avant, comme attendu), et le check n'échoue que sur les marqueurs de leurs tests générés. Les fichiers de l'essai ont été retirés du clone.

Après la mise à niveau sur les paquets publiés de `0.3.0-preview.3`, Ottawa peut retirer : son `StartFailure` recopié du logger privé de `BuiltAtStartTests` (PB-123), la phrase de la section « HardSlice preview » de son `AGENTS.md` qui dit de lancer `dotnet new install` après la mise à niveau (PB-124), et sa phrase de l'upgrade écrite à la main dans « Forbidden », dont seule la précision sur `docs/product/roadmap.md` reste sur sa ligne (PB-125). Ses objets valeur à liste écrits à la main (`HouseholdBudget`, `ComparisonResult`, `WithholdingBrackets`, `InstalmentSchedule`, `CashFlow`, `Household`, `CreditRateSchedule`) et ses `using` ajoutés à la main restent tels quels, et un objet valeur généré à nouveau prend `<Type>[]` et `<Module>.<Type>`, comme les quatre réductions de l'allocation canadienne pour enfants, qui peuvent redevenir `Reductions:CanadaChildBenefitReduction[]` (PB-121). `GetSources` peut être régénéré avec `--result computed-many --parameters Year:int,Status:string --dto SourceDto`, et `GetHouseholdArchetypes` de la phase 4 l'être d'emblée (PB-122). Aucun code n'est à changer pour PB-126 : `HouseholdBudget` peut prendre un objet valeur de paramètres par module, et les justifications de D6 et des Résultats de 2.8 et 2.14 dans `docs/architecture.md` peuvent renvoyer à `add-aggregate`, `add-slice` et `add-module`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-127, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### PB-128 : Publier `0.3.0-preview.3`

Statut : fait le 26/11/2026. Version, lignes d'installation, liens des README à l'étiquette `v0.3.0-preview.3`, paragraphe « Status » du README, exemple de version locale de `CONTRIBUTING.md` et section datée de `CHANGELOG.md` dans un seul commit. Aucune règle à déplacer dans `AnalyzerReleases.Shipped.md` : `Unshipped.md` ne tient que son en-tête, et `## Release 0.3.0` couvre les préversions de 0.3.0. CI de `ci/pb-128` verte sur chaque groupe (run 45748862021). Étiquette annotée `v0.3.0-preview.3` sur `e081f7f` après l'accord du mainteneur, run de release 45771259491 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget`, `verify`), `scripts/verify-published.sh 0.3.0-preview.3 <dossier> --clean` vert en local depuis NuGet.org, release GitHub en préversion avec la section du changelog. Prévu, comme PB-120 : `Directory.Build.props` à `0.3.0-preview.3`, les lignes d'installation des README, les liens des README à l'étiquette `v0.3.0-preview.3`, le paragraphe « Status » du README et la section datée de `CHANGELOG.md` dans un seul commit, sa CI verte. L'étiquette annotée `v0.3.0-preview.3`, l'approbation de l'environnement `nuget`, `verify` et la release GitHub n'ont lieu qu'après l'accord du mainteneur. Ottawa se met ensuite à niveau sur les paquets publiés.

**Acceptation**

```text
scripts/verify-published.sh 0.3.0-preview.3 <dossier> --clean
```

### Arbitrage validé le 04/12/2026, après les phases 3 à 5 d'Ottawa vs Gatineau

Ottawa vs Gatineau est passé à `0.3.0-preview.3` le 26/11/2026 (sa tâche 3.H), puis a mené ses phases 3 à 5, jusqu'à la préparation de son déploiement (5.14). Son journal `ottawavsgatineau/docs/hardslice-friction.md` compte 19 entrées de plus depuis l'arbitrage 30, du 26/11 au 30/11/2026, toutes ouvertes. Validé par le mainteneur le 04/12/2026 : toute la recommandation, pour une `0.3.0-preview.4` publiée avant l'annonce publique de HardSlice. Chaque entrée est tranchée : un ticket la ferme, ou le point 8 dit pourquoi elle attend.

31. **Contenu de `0.3.0-preview.4` (PB-129 à PB-138).**
    1. La protection HTTP (entrées de 4.3 et 5.14). Pour l'autorisation, `HS015.md` donne une `FallbackPolicy` qui refuse un endpoint oublié. Pour la limite de débit, rien : Ottawa écrit la politique sur le groupe de chacun de ses sept modules, et un module généré par `hardslice-module` est ouvert. Derrière un proxy, la limite par adresse lit `RemoteIpAddress`, l'adresse du proxy, et tous les visiteurs partagent une fenêtre. Rien ne dit où s'applique CORS. Option A : la consigne seule. Option B : le code dans `Shared/Http` de la solution générée, réglé par la configuration. Décision : B, une limite globale par adresse (`GlobalLimiter`, le pendant de la `FallbackPolicy`), les en-têtes transférés lus avant elle depuis les seuls proxys que la configuration nomme, jamais toutes les adresses par défaut, la place de CORS, et une aide d'`AppFactory` qui donne son adresse distante à une requête (PB-129).
    2. Le déploiement (entrée de 5.14). Rien dans la solution générée ne mène en production : pas d'image, pas de health check, pas de migration de production. Ottawa a cherché seul ce que lit son build (`Directory.*.props`, `hardslice.json`, `.editorconfig`, les analyseurs en Release) et ce qu'il faut au runtime (les fuseaux horaires de `TimeZoneInfo`, ICU, le port de l'hôte). Décision : un `Dockerfile` et son `.dockerignore` dans `hardslice-api`, un health check dans `Shared/Http` hors du document OpenAPI, et la consigne du déploiement, dont la migration de production appliquée avant le déploiement de l'API qui en a besoin (PB-130).
    3. Le contrat HTTP (entrées de 4.3 et 4.4). Le document OpenAPI dit trois choses que l'API ne fait pas : les paramètres liés par `[AsParameters]` gardent le nom PascalCase de la propriété, chaque nombre est typé `["integer", "string"]` à cause des défauts JSON du web, et le 400 de validation manque. Le 400 généré nomme lui aussi la propriété (`Year`) plutôt que le paramètre (`year`). Décision : le document OpenAPI enregistré par la solution générée avec ses corrections, `ProducesValidationProblem()` généré avec chaque validateur, et le 400 au nom du paramètre (PB-131).
    4. `hardslice-value-object` (entrées de 3.H, 3.6 et 3.9). Un champ requis d'un type du domaine passe `null` alors qu'une liste est refusée, et une énumération n'est pas vérifiée par `Enum.IsDefined` alors qu'`add-aggregate` le demande. Décision : les deux refus générés avec leurs tests (PB-132). Les valeurs valides des tests d'objets valeur qui se composent sont réécrites autour d'une classe d'échantillons de la fonctionnalité. Décision : `--samples <Classe>`, dont chaque `Valid<Champ>` d'un type du domaine appelle la méthode (PB-133).
    5. L'outil et `hardslice-module` (entrées de 3.H et 3.14). `dotnet hardslice upgrade` refuse un fichier non suivi qu'aucun outil de la solution n'écrit. Le refus reste, parce que `git clean` défait la mise à niveau et effacerait ce fichier, mais il nomme les fichiers et donne la commande `git stash push --include-untracked` et sa reprise. Le contrat généré par `hardslice-module` commence par une ligne vide. Décision : les deux (PB-134). L'option `--built-at-start` de `hardslice-module` va en section 9 : l'enregistrement tient en une ligne qu'`add-module` donne.
    6. La consigne du domaine (entrées de 3.5, 3.6 et 4.2). La troisième forme de PB-126 dit où vont les paramètres d'un module, pas les valeurs qui viennent avec eux (les citations de chaque valeur). Les tarifs à périodes d'effet dans l'année n'ont pas de forme. Qu'un module lise la classe des codes du contrat d'un autre n'est pas dit. Décision : la consigne dans `add-aggregate` et `add-module` (PB-135).
    7. La consigne des slices (entrées de 3.6, 4.2, 4.4, 4.8, 4.11, 5.2 et 5.20). `--route` est relatif au groupe du module, et `--route /` sert le groupe lui-même, ce que ni `AGENTS.md` ni `add-slice` ne disent. Ensuite : faire évoluer la réponse d'une slice publiée sans changer ce qu'elle servait, une forme de réponse partagée par deux slices d'un module, une création sous une clé unique qui ne révèle pas le doublon, deux groupes de filtres exclusifs et une règle partagée par deux champs, le lien vers la requête d'une slice, et le test qui lit plusieurs slices. Décision : la consigne dans `AGENTS.md`, `add-slice`, `add-module` et `HS018.md` (PB-136). Vont en section 9 : une forme d'instantané des réponses dans `AppFactory`, une méthode `ToQueryString()` générée sur la requête, une option qui ajoute un champ au DTO d'une slice.
    8. Restent en section 9, sans entrée nouvelle qui les appuie : PostgreSQL facultatif pour une application qui calcule (attend un second cas réel), la boîte d'envoi d'un effet externe, les vérifications hors .NET dans `check` (`extraChecks`), les ressources embarquées hors du projet web que le hook ne surveille pas, et la comparaison d'une slice à la forme de son template (`--dry-run`).
    9. PB-137 revalide les paquets et essaie la mise à niveau sur un clone jetable d'Ottawa. PB-138 publie, l'étiquette n'étant posée qu'après l'accord du mainteneur.

Critères communs à PB-129 à PB-138, comme pour PB-121 à PB-128 :

- Une ligne de `CHANGELOG.md` par ticket qui change ce que les paquets livrent, sous `0.3.0-preview.4`, avec le `git grep` des fichiers déjà générés qu'un ticket change dans un template d'élément (PB-112). Un fichier de l'application de `hardslice-api` changé par un ticket arrive dans une solution existante par la fusion en trois voies de `dotnet hardslice upgrade` : la ligne le dit.
- `AGENTS.md` généré sous 150 lignes telles qu'affichées, dans les deux variantes. Ce qui n'y tient pas va dans un skill ou une fiche de `docs/`, qu'`AGENTS.md` nomme.
- Vérification : `dotnet build --no-restore`, `dotnet test --no-build` et les groupes `--only` de la zone en local, commits sur `main` en local, poussés en une fois sur `ci/<ticket>` sans attendre la CI (PB-111). PB-137 lit chaque CI dans l'ordre, corrige le premier rouge, attend la sienne et pousse `main`.
- Le statut de chaque ticket nomme les entrées d'Ottawa qu'il ferme et le contournement qu'Ottawa peut retirer.

### PB-129 : Protéger l'API générée derrière un proxy : limite de débit globale, en-têtes transférés et CORS

Statut : fait le 04/12/2026. Ferme l'entrée « HS015, a rate limiting policy on the group of each module, without a fallback that covers a module that forgets it » (4.3) et, pour les en-têtes transférés et la limite par adresse, la part de « no skill nor template to deploy a generated solution » (5.14) que PB-130 ne ferme pas, de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 1). `Shared/Http` de `hardslice-api`, dans les deux variantes, gagne `RateLimitingServiceCollectionExtensions.cs` (`AddRateLimitingPerAddress` : le `GlobalLimiter`, une fenêtre fixe par adresse distante sans file, 429 avec `Retry-After` et des problem details, options validées au démarrage) et `ForwardedHeadersServiceCollectionExtensions.cs` (`AddForwardedHeadersOfKnownProxies` et `UseForwardedHeadersOfKnownProxies` : `X-Forwarded-For` et `X-Forwarded-Proto` des seuls proxys et réseaux nommés, qui remplacent le loopback qu'ASP.NET Core croit par défaut, le middleware absent quand aucun n'est nommé, adresses et réseaux validés au démarrage). `Program.cs` les applique dans l'ordre en-têtes transférés, gestionnaire d'exceptions, place commentée d'`app.UseCors()`, limite. `AppFactory` lève la limite par défaut (`PostConfigure` à `int.MaxValue`), la garde avec `KeepRateLimits()`, et `app.CreateClientFrom(address)` donne son adresse distante à chaque requête d'un client, par un en-tête qu'un `IStartupFilter` des tests lit avant tout middleware. Tests d'intégration du template dans `tests/MyApp.IntegrationTests/Shared/Http/` : le 429 au-delà de la limite, deux adresses qui ne partagent pas leur fenêtre, la limite d'`appsettings.json` gardée, la limite levée par défaut, l'adresse lue dans `X-Forwarded-For` d'un proxy ou d'un réseau connu et ignorée d'un proxy inconnu comme du loopback sans configuration, le refus au démarrage d'une limite non positive ou d'un proxy illisible. `TemplatePackageTests` vérifie l'ordre de `Program.cs`, les sections d'`appsettings.json`, `AppFactory` et la consigne. `HS015.md` donne la limite globale comme le pendant de la `FallbackPolicy`, une politique plus stricte d'un module ou d'un endpoint (`RequireRateLimiting`, celle de l'endpoint remplaçant celle du groupe mais jamais la limite globale, `DisableRateLimiting()` jamais sur une slice), les en-têtes transférés et la place de CORS, `HS017.md` y ajoute les en-têtes transférés, `add-slice` une section « Limits of requests of a module or an endpoint », `AGENTS.md` (sans ligne de plus) et `docs/getting-started.md` la limite et les proxys. Choix tranchés par le ticket : sections `RateLimiting` (`PermitLimit` 100, `WindowSeconds` 60, les noms d'Ottawa) et `ForwardedHeaders` (`KnownProxies`, `KnownNetworks` en CIDR, `ForwardLimit` 1) dans un nouveau `src/MyApp/appsettings.json`, aucune politique CORS générée, ni `AddCors` ni `UseCors` dans `Program.cs`, seulement le commentaire qui marque sa place, `CreateClientFrom` plutôt qu'une option du constructeur, comme `CreateAuthorizedClient`. Contournement qu'Ottawa peut retirer : la politique `PerAddressPolicy` écrite sur le groupe de chacun de ses modules et sur `MapOpenApi`, le test qui exige la politique sur chaque `RouteEndpoint` (la limite globale couvre tout, seule `PerAddressWritesPolicy` reste sur ses écritures), l'`IStartupFilter` de ses tests qui donne l'adresse distante, et `ForwardedHeadersSettings.RailwayEdge` qui vidait les listes connues : Railway ne publiant pas l'adresse de son edge, il nomme dans `ForwardedHeaders:KnownNetworks` `0.0.0.0/0` et `::/0`, et `ForwardedHeaders:ForwardLimit` au nombre de sauts de Railway s'il en compte plus d'un, la confiance dans le chemin écrite dans sa configuration plutôt que dans le code, tant que rien d'autre ne se place devant l'API (sa décision D9). La mise à niveau d'Ottawa rencontrera des conflits sur `Shared/Http/RateLimitingServiceCollectionExtensions.cs`, `ForwardedHeadersServiceCollectionExtensions.cs`, `Program.cs`, `appsettings.json` et `AppFactory.cs`, que PB-137 décrit. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank` verts en local, la CI de `ci/pb-129` vérifiée par PB-137.

**Résultat observable**

Une solution générée par `hardslice-api` limite les requêtes par adresse sur toute l'API, sans rien écrire sur le groupe d'un module : un module généré ensuite est couvert sans une ligne de plus. Les limites se lisent dans une section de configuration, et `AppFactory` les lève par défaut dans les tests d'intégration, sauf dans le test qui les vérifie. L'adresse de la limite est celle du client, lue dans les en-têtes transférés des seuls proxys que la configuration nomme. `HS015.md` donne la limite globale comme le pendant de la `FallbackPolicy` et dit où s'applique CORS.

**Constat**

Ottawa, 4.3 : la politique écrite sur le groupe de chacun de ses sept modules, ceux sans endpoint compris. 5.14 : derrière le proxy de Railway, la limite par adresse aurait partagé une seule fenêtre entre tous les visiteurs, et rien ne disait où placer `UseForwardedHeaders`.

**Périmètre**

- `Shared/Http` de `hardslice-api`, dans les deux variantes : l'enregistrement de la limite globale (`GlobalLimiter` partitionné par adresse distante, réponse 429), et celui des en-têtes transférés (`ForwardedHeadersOptions` dont les proxys et réseaux connus viennent de la configuration, vides par défaut, jamais `KnownNetworks.Clear()` sans réseau nommé), appliqués dans `Program.cs` dans cet ordre : en-têtes transférés, puis limite. Sections de configuration dans `appsettings.json`, nommées par le ticket.
- `AppFactory` : les limites levées par défaut, une manière de les garder pour un test, et une aide qui donne son adresse distante à une requête (pour tester la partition par adresse).
- CORS : la politique par défaut, appliquée par `app.UseCors()` dans `Program.cs` quand l'application en a une, et sa place dans `HS015.md`, sans politique générée.
- `HS015.md`, `HS017.md` si les fichiers de `Shared/Http` changent ce qu'il autorise, `add-slice` (une politique propre à un module ou à un endpoint), `AGENTS.md` sans dépasser 150 lignes, `docs/getting-started.md`.
- Tests du template : le 429 au-delà de la limite, deux adresses qui ne partagent pas leur fenêtre, l'adresse lue dans `X-Forwarded-For` d'un proxy connu et ignorée d'un proxy inconnu.

**Cas vérifiés**

- Les tests d'intégration du template et `TemplatePackageTests`, rouges avant le ticket.
- Les groupes `sample` et `blank` : la solution générée passe son check avec la limite active en production et levée dans ses tests.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-130 : Mener une solution générée en production : image, health check et migration

Statut : fait le 04/12/2026. Ferme, avec PB-129 pour les en-têtes transférés et la limite par adresse, l'entrée « no skill nor template to deploy a generated solution: its image, the forwarded headers, the health check and the production migration by hand » (5.14) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 2). `hardslice-api`, dans les deux variantes, gagne à sa racine un `Dockerfile` et son `.dockerignore`, fichiers de l'application enregistrés dans `.hardslice/generation/` et jamais protégés : `docker build .` publie `src/MyApp` en Release depuis l'image `sdk:10.0`, les analyseurs de HardSlice actifs comme dans le check, puis l'exécute sur `aspnet:10.0` (fuseaux horaires et ICU, `InvariantGlobalization` jamais activé, fichiers rendus lisibles par `chmod -R a+rX` quelles que soient les permissions du clone), sous l'utilisateur `$APP_UID`, sur le port de `PORT`, 8080 sans elle. `Shared/Http/ApiHealthCheckServiceCollectionExtensions.cs` (`AddHealthCheckOfTheApi`, `MapHealthCheckOfTheApi`, `HealthPath`) mappe `GET /health` après `app.UseRateLimiter()` : `Healthy` dès que l'application a démarré, sans lire la base, `AllowAnonymous()` pour qu'une `FallbackPolicy` ne refuse jamais l'hôte, `ExcludeFromDescription()` pour le document OpenAPI de PB-131. Ses tests d'intégration (`tests/MyApp.IntegrationTests/Shared/Http/ApiHealthCheckTests.cs`) : la réponse `Healthy`, la réponse sans base joignable, les métadonnées anonyme et hors description, et le publieur des health checks gardé par `AppFactory`. Constat de la sonde d'isolation du groupe `sample` : `AddHealthChecks()` enregistre `HealthCheckPublisherHostedService`, service hébergé interne à ASP.NET Core qu'`AppFactory` retirait avec une ligne de log qu'aucun test ne pouvait suivre (`KeepHostedService<T>` exige un type visible). `AppFactory` le garde désormais, comme `GenericWebHostService`, puisqu'il ne publie rien sans `IHealthCheckPublisher` de l'application. La consigne est une fiche de la solution, `docs/deploying.md`, que `AGENTS.md` nomme sans ligne de plus (ligne `Shared/Http` de la carte, étape 3 de « Changing the database », paragraphe de « Running the API ») : l'image, les variables de l'hôte (`PORT`, `ConnectionStrings__Database`, `ForwardedHeaders`, `RateLimiting`), le health check, et la migration de production. `docs/getting-started.md` gagne une section « Deploying », `HS015.md` une puce sur le health check, `HS017.md` le health check dans la ligne `Http`, le `README.md` le `Dockerfile` et le health check dans « What you get ». La sonde `probe_container_image` de `scripts/test-template.sh`, dans les groupes `sample` et `blank`, construit l'image d'une copie de la solution (seule la copie reçoit un `nuget.config` et `HardSlice.Analyzers` du flux local), vérifie l'utilisateur, les fuseaux, ICU et l'absence d'`InvariantGlobalization`, applique les migrations de production par `dotnet ef database update --connection` dans une base à elles, lance le conteneur sur un réseau qui rejoint le PostgreSQL du scénario, attend `Healthy` sur le port de `PORT`, confirme une réservation avec l'exemple, puis vérifie qu'une violation de HS010 fait échouer `docker build`. Sans docker, elle le dit et ne construit rien. `TemplatePackageTests` vérifie le `Dockerfile`, le `.dockerignore`, `Program.cs`, le health check et ses tests, la fiche, `HS015.md`, `AGENTS.md` sous 150 lignes et la section du getting started. Les groupes ont aussi montré une course préexistante de `scripts/test-template.sh` : sous `set -o pipefail`, `printf '%s\n' "$liste" | grep -Fq` échoue par SIGPIPE quand `grep` trouve sa ligne avant la fin de l'écriture, ce qui devenait fréquent avec la liste plus longue des tests d'intégration (« has no test ProgramTests... » alors que le test existe). Les 15 occurrences passent à `grep -Fq ... <<< "$liste"`, la forme du reste du script. Choix tranchés par le ticket : la route `/health` et les noms d'Ottawa (`ApiHealthCheckServiceCollectionExtensions`, qui évite la collision CS0104 avec la classe d'ASP.NET Core), la migration de production par la commande `dotnet ef database update --project src/MyApp --connection '<...>'` depuis un clone du commit à déployer, précédée de `dotnet ef migrations list` qui marque les migrations `(Pending)`, plutôt qu'un bundle EF Core, l'ordre écrit dans la fiche (migrer, déployer, retirer ce que la version précédente lit au déploiement suivant), une fiche `docs/deploying.md` que l'application possède plutôt qu'un skill, et un `COPY . .` filtré par `.dockerignore` plutôt qu'une restauration en couche des seuls `.csproj`, pour qu'un projet ajouté sous `src/` ou le `nuget.config` d'une solution n'exige aucun changement du `Dockerfile`. Contournement qu'Ottawa peut retirer : son `Dockerfile` et son `.dockerignore` écrits à la main (il garde dans `.dockerignore` ses exclusions de `web/`, `tools/`, `data/captures/` et `data/reference-cases/`, et `data/` reste copié pour ses ressources embarquées), son `ApiHealthCheckServiceCollectionExtensions` et ses `ApiHealthCheckTests`, dont la `RequireRateLimiting` de `/health` n'a plus lieu d'être depuis la limite globale de PB-129, et la section de la migration de `docs/operations/deploiement.md` peut renvoyer à `docs/deploying.md`. L'exclusion de `/health` par son nom dans son `ApiDocumentTests` reste jusqu'à PB-131. La mise à niveau d'Ottawa rencontrera des conflits sur `Dockerfile`, `.dockerignore`, `Shared/Http/ApiHealthCheckServiceCollectionExtensions.cs`, `tests/OttawaVsGatineau.IntegrationTests/Shared/Http/ApiHealthCheckTests.cs`, `Program.cs` et `AppFactory.cs`, que PB-137 décrit. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank` verts en local, la CI de `ci/pb-130` vérifiée par PB-137.

**Résultat observable**

Une solution générée par `hardslice-api` a un `Dockerfile` et un `.dockerignore` à sa racine : `docker build .` produit l'image de l'API, dont le build lit les fichiers de HardSlice qu'il lui faut et dont le runtime a les fuseaux horaires et ICU, et écoute sur le port que donne la variable `PORT` quand elle existe. L'API répond à un health check dans `Shared/Http`, absent du document OpenAPI de PB-131. Une consigne dit comment appliquer la migration de production avant de déployer l'API qui en a besoin.

**Constat**

Ottawa, 5.14 : le `Dockerfile`, le health check et la migration écrits à la main, après avoir cherché ce que le build et le runtime lisent, et le health check qui a heurté deux conventions de la solution (le nom de son extension et sa place).

**Périmètre**

- `Dockerfile` et `.dockerignore` de `hardslice-api`, dans les deux variantes : build en Release avec les analyseurs, image runtime avec `tzdata` et ICU (`InvariantGlobalization` jamais activé), port de l'hôte. Fichiers de l'application, pas des fichiers protégés.
- Health check dans `Shared/Http`, sur une route que le ticket fixe, qui ne dépend pas de la base sauf choix contraire écrit dans la consigne, et son test d'intégration.
- La migration de production : la forme choisie par le ticket (bundle de migrations EF Core ou commande avant le démarrage), jamais appliquée par l'API à son démarrage, dans la consigne.
- La consigne du déploiement dans un skill ou une fiche que `AGENTS.md` nomme, sans dépasser 150 lignes, et `docs/getting-started.md` (une section « Deploying »).
- La sonde du template construit l'image quand `docker` est là, et le dit sinon, sans échouer.

**Cas vérifiés**

- `TemplatePackageTests` : le `Dockerfile` et le `.dockerignore` livrés dans les deux variantes, le health check et son test.
- Les groupes `sample` et `blank` : la solution générée construit son image et passe son check.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-131 : Publier un document OpenAPI fidèle à l'API, et nommer le 400 comme le paramètre

Statut : fait le 04/12/2026. Ferme l'entrée « no skill nor template for the OpenAPI document, which comes out of `[AsParameters]` and the web JSON defaults with three faults » (4.3) et, pour le nom du 400, « hardslice-query --result computed-many, a second slice that serves citations repeats the DTOs of the first, and the generated 400 names the property rather than the parameter » (4.4) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 3). `hardslice-api`, dans les deux variantes, référence `Microsoft.AspNetCore.OpenApi` 10.0.14 (paquet de l'application, version d'ASP.NET Core, ajouté aussi au `Directory.Packages.props` du dépôt pour `BookingsReferenceTests`) et gagne `Shared/Http/ApiDocumentServiceCollectionExtensions.cs` : `AddApiDocument` enregistre le document avec trois transformateurs, `NameQueryParametersInCamelCase` (un paramètre de la chaîne de requête lié par `[AsParameters]` nommé `year`, pas `Year`), `TypeNumbersAsNumbers` (`["integer", "string"]` et son motif ramenés à `integer`, `null` gardé) et `LeaveOutOfRequiredWhatJsonOmits` (un champ `[JsonIgnore(Condition = WhenWritingNull)]` ou `WhenWritingDefault` hors de `required`), et `app.MapApiDocument()` le sert après `app.UseRateLimiter()`. Le 400 nomme le champ en camelCase dans sa clé et dans son message : `Shared/Http/ValidationFieldNames.cs` règle par un `[ModuleInitializer]` le `DisplayNameResolver` global de FluentValidation (`'year' must not be empty.`, `'roomId'` au lieu de `'Room Id'`), et `ValidationExceptionHandler` convertit chaque membre du chemin par la politique de nommage du JSON (`children[1].age`). `ConfirmBooking` et `CancelBooking` de l'exemple déclarent leur 400 par `.ProducesValidationProblem()`, `GetBooking` non. `hardslice-command` le chaîne sur les douze branches d'endpoint dont la requête a un validateur (toutes sauf `--parameters none`), `hardslice-query` sur les quatre (`filtered`, `summary`, `computed` et `computed-many` avec filtres), avant `.RequireAuthorization` le cas échéant, avec un commentaire qui dit pourquoi, et leurs tests d'intégration du 400 vérifient que chaque message nomme sa clé. Tests du template, rouges avant le ticket : `tests/MyApp.IntegrationTests/Shared/Http/ApiDocumentTests.cs` lit le document de l'application (chaque endpoint des modules y est, hors document et health check, et dans l'exemple le 400 des deux commandes) et celui d'une application sonde à un endpoint `[AsParameters]` (noms, nombres, champ omis), `ApiDocumentServiceCollectionExtensionsTests` et `ValidationFieldNamesTests` dans `MyApp.Tests`, `ExceptionHandlersTests` avec un chemin d'élément, `ConfirmBookingTests` avec le message. `TemplatePackageTests` vérifie le paquet et sa version, `Program.cs`, les deux fichiers, les branches des templates d'élément (avec et sans validateur), la consigne et `AGENTS.md` sous 150 lignes. `scripts/test-template.sh` suit le nouvel endpoint dans les groupes `sample-items` et `blank-items` (lignes attendues, et aucun 400 déclaré par une requête calculée sans filtre). `HS015.md` (le 400 d'un validateur, écrit par le pipeline, déclaré par `ProducesValidationProblem()`, le document et ce qu'il dit), `HS017.md`, `add-slice` (l'endpoint garde `.ProducesValidationProblem()`, section « The OpenAPI document »), `add-module` (`.WithTags("<Module>")` sur le groupe pour regrouper ses endpoints), `AGENTS.md` (sans ligne de plus), `docs/item-templates.md` et `docs/getting-started.md`. Choix tranchés par le ticket : le document servi dans tous les environnements, à `/openapi/v1.json` (la route par défaut d'ASP.NET Core, celle d'Ottawa), sous la limite globale et sous une `FallbackPolicy` éventuelle, la consigne disant comment le réserver à Development, les noms d'Ottawa (`ApiDocumentServiceCollectionExtensions`, `DocumentPath`) avec `MapApiDocument`, les nombres par transformateur plutôt que `JsonNumberHandling.Strict`, qui changerait la liaison d'un corps (`"12"` refusé), le troisième défaut d'Ottawa (le champ omis listé comme requis) corrigé aussi, pour fermer l'entrée entière, le nom du 400 par le `DisplayNameResolver` global plutôt qu'un `OverridePropertyName` par règle, pour que les messages soient les mêmes dans l'API et dans les tests unitaires des validateurs, et le `PropertyName` des échecs inchangé (`ShouldHaveValidationErrorFor` et les tests de `ValidationException` des slices générées gardent `Year`), ni `.WithTags` généré par `hardslice-module` ni 429 ou 401 déclarés. Contournement qu'Ottawa peut retirer : son `ApiDocumentServiceCollectionExtensions` et ses tests unitaires (il garde un transformateur de document pour son titre « Ottawa vs Gatineau »), la ligne `MapOpenApi` de `Program.cs` et sa `RequireRateLimiting`, l'exclusion de `/health` par son nom dans `ApiDocumentTests`, et `JsonNumberHandling.Strict` s'il ne tient pas à refuser un nombre écrit en chaîne. Ses instantanés de réponses (`Responses/` de chaque slice, dont les 400 de `JoinWaitlist` et des filtres `year`) et du document (`ApiDocumentResponsesTests`, qui gagne les 400 déclarés) changent à la mise à niveau : il les régénère par `OTTAWAVSGATINEAU_UPDATE_RESPONSES=1`, puis les types du site. La mise à niveau d'Ottawa rencontrera des conflits sur `Shared/Http/ApiDocumentServiceCollectionExtensions.cs`, `tests/OttawaVsGatineau.IntegrationTests/Shared/Http/ApiDocumentTests.cs`, `tests/OttawaVsGatineau.Tests/Shared/Http/ApiDocumentServiceCollectionExtensionsTests.cs` (ajoutés des deux côtés), `Program.cs`, `Directory.Packages.props` et le projet de l'API, que PB-137 décrit. Les groupes `sample-items` et `blank-items` ont aussi montré une régression de PB-129 dans `scripts/test-template.sh` : la sonde des slices protégées ajoutait `using <App>.Shared.Http;` en tête d'`AppFactory.cs`, qui l'importe depuis PB-129, d'où CS0105 et le rouge de `blank-items` sur `ci/pb-129`. Elle ne l'ajoute plus que s'il manque, comme pour `Program.cs`. Les exécutions enregistrées de `demos/add-feature/` posent leur propre `Program.cs` sur la solution générée : le job `demo` de la CI, déjà rouge sur `ci/pb-129`, est à revoir par PB-137 avec les trois tickets. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank,sample-items,blank-items` verts en local, la CI de `ci/pb-131` vérifiée par PB-137.

**Résultat observable**

Une solution générée sert son document OpenAPI. Les paramètres d'une requête liée par `[AsParameters]` y portent le nom que la chaîne de requête et les erreurs écrivent (`year`), chaque nombre y est typé sans `string`, et l'endpoint d'une requête qui a un validateur y déclare son 400 (`ProducesValidationProblem()`), généré avec le validateur par `hardslice-command` et `hardslice-query`. Le 400 nomme le champ fautif en camelCase, comme le paramètre ou la propriété JSON qu'il lie.

**Constat**

Ottawa, 4.3 : le site génère ses types TypeScript du document, qui disait trois choses que l'API ne fait pas, corrigées par des transformateurs écrits à la main. 4.4 : le 400 généré nommait `Year` alors que l'API et sa documentation écrivent `year`.

**Périmètre**

- `hardslice-api`, dans les deux variantes : `Microsoft.AspNetCore.OpenApi` et l'enregistrement du document dans `Shared/Http`, avec les corrections des noms et des nombres (transformateurs, ou réglage JSON si le ticket montre qu'il ne change pas la liaison), le document servi en développement au moins, et le test d'intégration qui lit le document.
- `hardslice-command` et `hardslice-query` : `ProducesValidationProblem()` sur l'endpoint d'une requête qui a un validateur, et ce que `HS015.md` en dit.
- Le nom du 400 : le pipeline de validation ou `ValidationExceptionHandler` écrit le nom en camelCase, le chemin d'un élément compris (`children[1].age`), et les tests du template.
- `add-slice`, `add-module`, `docs/item-templates.md`, `docs/getting-started.md`.

**Cas vérifiés**

- `TemplatePackageTests` et les tests d'intégration du template, rouges avant le ticket : le document, ses noms, ses nombres, le 400 déclaré, le nom du 400.
- Les groupes `sample`, `blank`, `sample-items` et `blank-items`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-items,blank-items
```

### PB-132 : Refuser dans un objet valeur généré un champ du domaine manquant et une énumération non définie

Statut : fait le 04/12/2026. Ferme les entrées « hardslice-value-object, a required field of a domain type is not refused when missing, unlike a list » (3.H, revenue en 3.5, 3.6, 3.9, 3.14 et 4.2) et « hardslice-value-object, a field of an enumeration of the domain is not refused when it is not defined » (3.6) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 4). `hardslice-value-object` lit déjà les fichiers du domaine et de ses tests (`HardSliceDomainFiles`) : il en tire la nature de chaque champ d'un type du domaine, sans forme nouvelle de `--fields`. Un type qui a ses tests (`tests/<App>.Tests/Domain/<Module>/<Type>Tests.cs`, à côté de `src/<App>.Domain/<Module>/<Type>.cs`), objet valeur, agrégat ou entité, requis, est refusé quand il manque (`if (ceiling is null)`, « Ceiling cannot be missing. ») avec son test `Refuses_a_missing_Ceiling` (`null!`). Un identifiant, `<Nom>Id.cs` à côté de `<Nom>.cs`, n'est jamais manquant et n'a pas de règle. Tout autre type, sans tests, est une énumération, écrite à la main comme le dit `add-aggregate` : requise, `if (!Enum.IsDefined(city))`, optionnelle, `if (workplace.HasValue && !Enum.IsDefined(workplace.Value))`, « City cannot be a value that City does not define. », avec son test `Refuses_an_undefined_City` (`(City)(-1)`). Un champ `?` d'un type qui a ses tests n'a pas de règle, une liste garde les siennes, la valeur valide d'une énumération dans les tests reste le marqueur `TODO(hardslice):`. Le module d'un type préfixé (`Taxation.Money`) est celui où le template cherche son fichier, celui de l'objet valeur sinon. Quand le fichier d'un type du domaine n'existe pas, le template ne peut pas décider : il refuse en 105 (`refuseUndecidedField`), en nommant le champ et le fichier cherché, et dit d'écrire le type d'abord. Symboles `FieldKindsProbe`, `FieldKindsQualified`, `FieldKinds` (`<Nom>:<Type>:<nature>`, R, E, F, B ou U), `FieldIsUndecided`, `UndecidedFieldName`, `UndecidedFieldFile` et `FieldRulesProbe` dans `template.json`, `FieldRules` et `FieldRefusalTests` lus à travers eux. `TemplatePackageTests`, rouges avant le ticket : les natures, les règles et les tests générés (chemins Unix et Windows, type d'un autre module, identifiant, liste, champ optionnel), le refus d'un type sans fichier et son message, `Accepted` et le compte des refus. La sonde `probe_value_object_template`, dans `sample-items` et `blank-items`, refuse un type sans fichier du module et d'un autre module, puis `probe_value_object_fields` écrit l'énumération `<Nom>Kind` à la main et génère l'objet valeur avec l'objet valeur complété, l'énumération et l'énumération optionnelle : les trois règles et leurs tests, le build sans diagnostic HardSlice, le check qui échoue sur les seuls tests de l'objet valeur qui attendent leurs valeurs valides, puis passe après la complétion de référence. `probe_value_object_lists` vérifie le refus d'un type d'un autre module manquant. `add-aggregate` (étapes 1 et 2 des objets valeur, « Enumerations of the domain » qui renvoie au template), `docs/item-templates.md` et l'aide de `--fields`. Choix tranchés par le ticket : la nature lue dans le domaine plutôt qu'une forme de `--fields`, comme le Résultat observable l'écrit (`--fields Ceiling:Taxation.Money,City:City`), ce qui suit la convention d'Ottawa (ses 16 énumérations n'ont pas de tests, et hors d'elles seuls son identifiant et une classe statique qu'aucun champ ne tient), le refus en 105 d'un type sans fichier, qui oblige à écrire l'énumération avant l'objet valeur qui la tient, la valeur hors de l'énumération `(<Type>)(-1)`, jamais définie et valable pour une énumération qui a un membre 0 comme `BookingStatus`, le refus aussi d'une énumération optionnelle qui tient une valeur, et les messages « cannot be missing. » comme pour une liste, « cannot be a value that <Type> does not define. » pour l'énumération. Un struct ou une classe écrits à la main sans tests seraient pris pour une énumération, et la règle générée ne compilerait pas : `docs/item-templates.md` le dit. Contournement qu'Ottawa peut retirer : aucun fichier, ses refus écrits à la main restent dans ses objets valeur, que la mise à niveau ne reprend pas. Ses prochains objets valeur naissent avec ces refus et leurs tests, qu'il n'écrit plus après chaque génération. Ses fichiers générés se retrouvent par `git grep -l '^// A value object of module ' -- 'src/*.Domain/'`. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample-items,blank-items` verts en local, la CI de `ci/pb-132` vérifiée par PB-137.

**Résultat observable**

`hardslice-value-object --fields Ceiling:Taxation.Money,City:City` écrit le refus d'un `Ceiling` `null` par une `DomainException`, comme pour une liste, et celui d'une `City` que l'énumération ne définit pas (`Enum.IsDefined`), chacun avec son test (`null!`, une valeur hors de l'énumération). Un champ `?` n'a pas le refus de l'absence.

**Constat**

Ottawa, 3.H : les quatre montants requis de `CanadaChildBenefit` acceptaient `null`, refusé ensuite par chaque règle écrite à la main. 3.6 : les quatre refus `Enum.IsDefined` des objets valeur de `Housing` et `Comparison` écrits à la main avec leurs tests.

**Périmètre**

- Le template distingue une énumération d'un autre type du domaine : par une forme de `--fields` que le ticket fixe, ou par ce qu'il sait déjà du module, avec son refus en 105 quand il ne peut pas décider. Une énumération d'un autre module suit `<Module>.<Type>` (PB-121).
- Les tests générés, le marqueur `TODO(hardslice):` de la valeur valide d'une énumération inchangé.
- `add-aggregate` (« Enumerations of the domain » renvoie au template), `docs/item-templates.md`, `TemplatePackageTests`, la sonde `probe_value_object_template`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : un champ requis d'un type du domaine et une énumération, leurs refus et leurs tests, le build sans diagnostic HardSlice, le check qui échoue sur les seuls marqueurs, puis passe après la complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-133 : Tirer les valeurs valides des tests d'un objet valeur d'une classe d'échantillons

Statut : fait le 05/12/2026. Ferme l'entrée « hardslice-value-object, the generated tests of value objects that compose others are rewritten around a shared sample » (3.9, revenue en 3.14, 4.4 et 5.20) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 4). `hardslice-value-object` prend `--samples <Classe>` : la valeur valide de chaque champ d'un type du domaine (objet valeur, agrégat, entité, identifiant ou énumération, du module ou d'un autre) appelle la méthode de la classe nommée d'après son type (`ValidIndex => SalesTaxSamples.PriceIndex()`), un champ optionnel la même méthode, une liste une liste de cette valeur (`[SalesTaxSamples.CategorySpending()]`), et la valeur valide d'un type de base reste celle d'aujourd'hui. La classe est `tests/<App>.Tests/Domain/<Module>/<Classe>.cs`, une `internal static class` du namespace des tests du domaine du module, la place des classes d'échantillons d'Ottawa (`SalesTaxSamples`, `TransportationSamples`, `HomeSamples`). Quand elle n'existe pas, le template la crée avec une méthode par type, une seule pour un type que plusieurs champs tiennent, `public static PriceIndex PriceIndex()` derrière un marqueur `TODO(hardslice):`, et la consigne imprimée dit de les remplacer par des valeurs qui s'accordent. Quand elle existe, il la laisse telle quelle (un modificateur de `sources` l'exclut) et imprime les méthodes à ajouter parmi celles que ses champs demandent, `public static PriceIndex PriceIndex(), ...`, avec le using d'un type d'un autre module : il ne lit pas le contenu d'un fichier, et les tests ne compilent qu'une fois les méthodes ajoutées (CS0117 avant). Sans champ d'un type du domaine, `--samples` ne change rien, et sans `--samples` rien ne change (la consigne d'origine reste, sous `(Accepted && !SamplesUsed)`). Refusées en 105 : une classe qui n'est pas PascalCase (`refuseInvalidSamples`), et une classe nommée comme l'objet valeur, un type du domaine du module ou une classe de tests terminée par `Tests` (`refuseTakenSamples`), qu'elle cacherait dans les tests du module. `Directory.Build.targets` de `hardslice-api` liste tous les fichiers des tests du domaine (`*.cs` au lieu de `*Tests.cs`) pour que le template trouve la classe : une solution générée avant le reçoit par `dotnet hardslice upgrade`, et sans lui `dotnet new` refuse d'écraser une classe qui existe et ne crée rien. Symboles `Samples`, `SamplesClass`, `HasSamples`, `SamplesIsPascalCase`, `SamplesProbe`, `SamplesIsTaken`, `SamplesExist`, `SampleTypes` (les types du domaine sans doublon, dans l'ordre des champs), `HasSampleType`, `SamplesUsed`, `CreatesSamples`, `CompletesSamples`, `SampleMethods`, `SampleSignatures`, `FieldValuesProbe` et `FieldValuesFromSamples`, qui réécrit les marqueurs de `FieldSamples`. `TemplatePackageTests`, rouges avant le ticket : les valeurs tirées de la classe, les méthodes et leurs signatures, le dédoublonnage, les refus, l'existence de la classe (chemins Unix et Windows), `Accepted`, les modificateurs, les trois consignes, les fichiers du template, `Directory.Build.targets` et `add-aggregate`. La sonde `probe_value_object_samples`, appelée par `probe_value_object_template` dans `sample-items` et `blank-items` : les quatre refus en 105 sans rien créer, `<Objet>Span` qui crée la classe `<Module>Samples` avec la méthode de l'objet valeur complété, `<Objet>Pair` qui tient les deux et laisse la classe intacte en imprimant les méthodes à ajouter, la classe complétée de la méthode imprimée et le build sans diagnostic HardSlice, puis la complétion de référence et le check qui passe. `add-aggregate` (section « Value objects that compose each other » et étape 3 des objets valeur), `docs/item-templates.md` et l'aide de `--samples`. Choix tranchés par le ticket : la classe dans le dossier des tests du domaine du module, une méthode sans paramètre nommée d'après le type, une liste d'un seul échantillon pour un champ liste, l'énumération et l'identifiant tirés de la classe comme tout type du domaine, `<Module>Samples` comme nom conseillé, l'option sans effet plutôt que refusée quand aucun champ n'a un type du domaine, et les valeurs valides des types de base inchangées : un marqueur sur une valeur de base dont la règle n'est pas connue (le `ValidYear => 1` d'Ottawa) ferait échouer les tests générés d'un objet valeur sans type du domaine, qui passent aujourd'hui, et la règle reste au marqueur du constructeur. Contournement qu'Ottawa peut retirer : aucun fichier, ses classes d'échantillons écrites à la main restent, et leurs méthodes nommées autrement (`Survey()`, `Income()`, `Basket()` pour `PriceIndex`) restent les siennes. Ses prochains objets valeur, générés avec `--samples` et la classe de leur module, naissent avec leurs valeurs valides tirées de cette classe : il n'y ajoute que les méthodes imprimées, plutôt que de réécrire chaque test généré. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample-items,blank-items` verts en local, la CI de `ci/pb-133` vérifiée par PB-137.

**Résultat observable**

`hardslice-value-object --fields Index:PriceIndex,Spending:CategorySpending --samples SalesTaxSamples` écrit des tests dont chaque `Valid<Champ>` d'un type du domaine appelle la méthode de `SalesTaxSamples` qui rend ce type (`SalesTaxSamples.PriceIndex()`), et imprime la méthode à ajouter à la classe quand elle manque, ou crée la classe dans le dossier de tests de la fonctionnalité si elle n'existe pas. Sans `--samples`, rien ne change.

**Constat**

Ottawa, 3.9 : les 13 objets valeur des taxes de vente se composent, leurs valeurs valides doivent s'accorder pour que les règles entre eux passent, et chaque test généré a été réécrit autour d'une classe d'échantillons partagée.

**Périmètre**

- `--samples <Classe>` sur `hardslice-value-object` : nom PascalCase refusé sinon (105), place de la classe fixée par le ticket et dite dans `add-aggregate`, méthode nommée d'après le type.
- La valeur valide d'un type de base reste celle d'aujourd'hui, avec son marqueur quand la règle du domaine n'est pas connue.
- `add-aggregate`, `docs/item-templates.md`, `TemplatePackageTests`, la sonde `probe_value_object_template`.

**Cas vérifiés**

- La sonde, dans `sample-items` et `blank-items` : deux objets valeur générés avec la même classe, la classe créée puis complétée, le build sans diagnostic HardSlice, le check qui passe après la complétion de référence.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-134 : Dire comment mettre de côté un fichier non suivi avant la mise à niveau, et générer un contrat de module sans ligne vide

Statut : fait le 05/12/2026. Ferme les entrées « dotnet hardslice upgrade refuses an untracked file that no tool of the solution writes » (3.H) et « hardslice-module, the generated contract starts with a blank line » (3.14, revenue en phase 4 sur `WaitlistModule.cs`) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 5). `dotnet hardslice upgrade` refuse toujours un fichier non suivi, mais son refus ajoute, quand l'arbre en tient : « Git does not track <chemins>: the upgrade refuses them too, since 'git clean' undoes the files that it adds and would delete them with them », puis la commande `git stash push --include-untracked -- <chemins>` à lancer depuis la racine de la solution avant la mise à niveau, et `git stash pop` une fois la mise à niveau commitée. Choix tranchés par le ticket : les chemins viennent d'un second `git status --untracked-files=normal`, si bien qu'un dossier que git ne suit pas du tout est nommé une fois (`.hallmark/`) plutôt que fichier par fichier, sauf s'il tient `.config/dotnet-tools.json`, que la mise à jour de l'outil change et que le stash doit laisser, nommé alors par ses autres fichiers. Un chemin qui tient autre chose que lettres, chiffres et `. _ / -` est mis entre apostrophes. Les changements suivis restent hors de la commande, la phrase « Fix: commit or stash them » les couvre, et le début du message ne change pas. `UpgradeCommandTests` : le message attendu du refus d'un dossier non suivi, et deux tests nouveaux, qui échouaient avant : `.hallmark/salt` refusé avec les deux commandes, puis le stash lancé tel qu'imprimé, la mise à niveau, son commit et `git stash pop` qui rend le fichier, et la commande qui nomme un fichier non suivi d'un dossier suivi seul, met entre apostrophes un chemin à espaces et laisse le manifeste de l'outil en place. Le groupe `upgrade` de `scripts/test-template.sh` lance de même le stash imprimé pour `notes.txt`, puis le `git stash pop` après le commit de la mise à niveau. `docs/getting-started.md` (« Upgrading a generated solution ») dit le refus, sa raison et les deux commandes. La ligne vide du contrat ne s'est pas reproduite : `hardslice-module` de `main` comme celui du paquet `0.3.0-preview.3` publié écrit `namespace` au premier octet de `<Module>Module.cs`, avec et sans `--route`, dans une solution générée comme dans un clone d'Ottawa au commit qui précède `af534df` (3.14). La ligne vide venait donc d'ailleurs, sans doute du script qui ajoutait les `using`. Ce qui la garde : `TemplatePackageTests.Item_templates_generate_no_file_that_starts_with_a_blank_line` lit chaque fichier des templates d'élément et refuse une ligne vide qu'aucune ligne de code ne peut précéder, quelles que soient les options (une ligne d'un `#if` ne compte que pour sa branche, et après `#endif` seulement quand chaque branche d'une chaîne terminée par `#else` en écrit une), avec ses cas dans `A_blank_line_that_may_come_first_is_found`, et `expect_no_leading_blank_line` des groupes `sample-items` et `blank-items` vérifie qu'aucun fichier C# de la solution ne commence par une ligne vide après `hardslice-module`, puis après le module `Rooms`, son agrégat, ses entités, ses slices et ses événements. L'option `--built-at-start` va en section 9, comme l'arbitrage le dit. Contournement qu'Ottawa peut retirer : le `git stash push -u -- .hallmark` écrit à la main avant chaque mise à niveau, que le refus donne désormais, et pour le contrat aucun : sa vérification de la première ligne avant d'y ajouter des `using` reste une prudence de ses scripts. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only upgrade,sample-items,blank-items` verts en local, la CI de `ci/pb-134` vérifiée par PB-137.

**Résultat observable**

Quand `dotnet hardslice upgrade` refuse un arbre qui tient des fichiers non suivis, son message les nomme et donne `git stash push --include-untracked -- <chemins>` à lancer avant, puis `git stash pop` après le commit de la mise à niveau, et dit pourquoi le refus reste (`git clean` défait la mise à niveau). Le contrat généré par `hardslice-module` commence par sa première ligne de code.

**Constat**

Ottawa, 3.H : le dossier `.hallmark/` d'un outil de design, mis de côté à la main par `git stash push -u`. 3.14 : un script ancré sur le début du fichier a raté la ligne vide, et le build a échoué en CS1061.

**Périmètre**

- `UpgradeCommand` et ses tests, `docs/getting-started.md` (« Upgrading a generated solution »).
- `hardslice-module` dans les deux variantes, et un test qui vérifie qu'aucun fichier généré par un template d'élément ne commence par une ligne vide.

**Cas vérifiés**

- `UpgradeCommandTests` : le message nomme les fichiers non suivis et donne les deux commandes.
- Les groupes `upgrade`, `sample-items` et `blank-items`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade,sample-items,blank-items
```

### PB-135 : Dire où vont les valeurs qui accompagnent les paramètres d'un module, les périodes d'effet, et les codes lus par un autre module

Statut : fait le 05/12/2026. Ferme pour la consigne les entrées « add-aggregate, the third form of a domain service says where the parameters of a module go, not the values that come with them » (3.5, revenue en 3.9 et 3.14) et « hardslice-value-object, tariffs with periods of effect: the list comes out of `--fields`, the rules of the sequence are written by hand » (3.6, revenue en 3.9, 3.14, 5.2 et 5.20), et, pour la classe des codes, « hardslice-query --result computed, a dwelling of four optional parameters added by hand, its codes in the contract of another module » (3.6), dont la propriété omise quand elle est absente revient à PB-136, de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 6). `add-aggregate`, dans « A computation that composes several value objects », après l'exemple de `HouseholdBudget` : les valeurs qu'un module donne à côté de ses paramètres et dont seul le service qui compose a besoin, comme les citations de chaque valeur, vont dans un objet valeur du module qui compose par module composé, `CitedTaxation` de `Comparison` généré avec `--fields Parameters:Taxation.TaxationParameters,OntarioValues:Sources.CitedValue[],...`, jamais dans les paramètres du module, dont le domaine dépendrait alors de `Sources`, ni en second paramètre par module. Une liste de ces valeurs que le calcul ne peut lire vide refuse la liste vide à la place du marqueur, et des valeurs parmi lesquelles le calcul choisit (le quintile d'un ménage) portent ce à quoi elles appartiennent, dans un objet valeur à elles. Puis l'en-tête d'un constructeur ou d'une méthode au-delà de 120 caractères, un paramètre par ligne, avec son exemple. Nouvelle sous-section « Values that change on a date within a year » : la liste dont chaque élément tient sa période d'effet (`EffectivePeriod`, `ElectricityPeriod`, `ElectricityTariff` et leurs commandes), la période objet valeur à elle, la suite vérifiée sur la liste par une méthode statique de la période (`CheckSequence`), la couverture de l'année par qui connaît l'année (`CheckCovers`), la lecture d'une date par une méthode de la liste, jamais par un index, et les tests (fin avant début, trou, chevauchement, année non couverte, valeur au dernier jour d'une période et au premier de la suivante). `add-module`, après la classe des codes : un autre module peut lire cette classe, pour vérifier et traduire un paramètre qui nomme un code du module (`HousingNames` lu par une requête de `Comparison`), HS012 le permettant, jamais une copie des codes ni une classe de codes de plus pour la même énumération. Les descriptions des deux skills le nomment (`add-aggregate` à 1007 caractères, `add-module` à 673), `AGENTS.md` ne change pas. `TemplatePackageTests.Agent_guidance_says_where_the_values_beside_parameters_the_periods_of_effect_and_the_codes_read_by_another_module_go`, dans les deux variantes, rouge avant le ticket. Choix tranchés par le ticket : une seule période au jour (`From:DateOnly,Until:DateOnly`, bornes comprises), une source par mois lue comme le premier jour de son premier mois et le dernier de son dernier, si bien que « chaque période commence le mois qui suit la précédente » devient « le jour qui suit la fin de la précédente » et qu'un seul type tient les deux grains d'Ottawa (`EffectivePeriod` de `Housing` au mois, `SalesTaxPeriod` de `Taxation` au jour), la largeur de 120 caractères, et aucun changement de l'en-tête ni de la troisième instruction de `hardslice-value-object`, que le ticket exclut (aucun template de plus). Contournement qu'Ottawa peut retirer : aucun code, ses `Cited*` de `Comparison` sont la forme dite, et le complément de sa décision D6 dans `docs/architecture.md` peut renvoyer à `add-aggregate`, comme la lecture des codes de `Housing` par `Comparison` à `add-module`. Ses deux périodes à deux grains peuvent converger vers une seule au jour, à son rythme. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank` verts en local, la CI de `ci/pb-135` vérifiée par PB-137.

**Résultat observable**

`add-aggregate`, dans la troisième forme : les valeurs qu'un module donne à côté de ses paramètres, quand le service qui compose en a besoin (les citations de chaque valeur), vont dans un objet valeur du module qui compose, un par module composé, qui tient ses paramètres et ces valeurs, et un en-tête de constructeur écrit un paramètre par ligne au-delà d'une largeur. Puis une sous-section sur les valeurs qui changent à une date dans l'année : une période d'effet tenue par chaque élément d'une liste, les règles de la suite sur la liste (chaque période commence le mois qui suit la précédente), la couverture de l'année vérifiée par qui connaît l'année. `add-module` : un autre module peut lire la classe des codes du contrat d'un module (HS012 le permet), pour valider et traduire un paramètre qui nomme un code de ce module.

**Constat**

Ottawa, 3.5 : 19 listes de valeurs citées lues à côté des objets valeur de paramètres, sans forme. 3.6 : `EffectivePeriod` et ses règles de suite écrites seules, et les codes de `Housing` lus par `Comparison` sans que la consigne le dise.

**Périmètre**

- `add-aggregate` et `add-module` des deux kits (`.claude/` et `.agents/`), leurs descriptions sous 1024 caractères, `AGENTS.md` sans ligne de plus, `TemplatePackageTests` dans les deux variantes.
- Aucun template de plus.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-136 : Dire la route d'une slice à la racine de son module, et faire évoluer les slices publiées

Statut : fait le 05/12/2026. Ferme pour la consigne les entrées « hardslice-command, `--route` of a command at the root of its module » (4.11), « add-slice, a creation under a unique key that must not reveal the duplicate » (4.11), « add-slice, a field added to the DTO of a computed list » (4.8), pour la réponse, « hardslice-query --result computed, a dwelling of four optional parameters added by hand » (3.6, dont PB-135 a fermé la classe des codes), pour la forme partagée, « hardslice-query --result computed-many, a second slice that serves citations repeats the DTOs of the first » (4.4, dont PB-131 a fermé le nom du 400), « add-slice and add-module, the contract of a module writes the query string of a slice of its own » (4.2), « HS018 and AppFactory, a contract test of the responses of every slice » (5.2) et « hardslice-query --result computed, two modes of a household exclusive of each other » (5.20) de `ottawavsgatineau/docs/hardslice-friction.md` (arbitrage 31, point 7). L'instantané des réponses (5.2), `ToQueryString()` (4.2) et l'option qui ajoute un champ au DTO (4.8) restent en section 9. `AGENTS.md`, sans ligne de plus dans aucune variante : `--route` relatif au groupe du module, `--route /` pour le groupe lui-même (`POST /waitlist` du module `Waitlist`, là où `--route waitlist` sert `/waitlist/waitlist`). `add-slice` : le même mot dans le paragraphe de `--route` de l'étape 4, un renvoi depuis le cas de la création sous une clé unique, un cas de plus à l'étape 6 pour deux groupes de filtres facultatifs exclusifs (le 400 sous chaque champ du groupe que la slice a reçu en second, par une règle de sa propre propriété, la règle aussi dans l'objet valeur du domaine, et la règle de deux champs écrite une fois dans une méthode du validateur qui prend une `Expression<Func<<Slice>Query, int?>>`), un renvoi de l'étape 7, et cinq sections : « A creation whose duplicate answers like a creation » (une réponse de valeurs que le doublon rend aussi, le verrou `pg_advisory_xact_lock({LockClass}, hashtext({address}))` pris sur la valeur unique normalisée, jamais sur une constante seule, l'index unique gardé, et les tests du doublon séquentiel et du doublon concurrent par `HoldBeforeCommit` et l'attente dans `pg_locks`), « A response shape that two slices of a module serve » (déclarée dans chaque slice sous ses propres noms, jamais dans le contrat, ce qui est commun dans le domaine ou un service du contrat qui rend des valeurs du domaine), « A link to the request of a slice » (une méthode de la classe des codes du contrat, `ComparisonNames.QueryOf`, les clés au nom que lie `[AsParameters]`, et un test unitaire dans le dossier de la slice qui fait passer chaque lien par le validateur puis par la traduction du handler), « Tests that read several slices » (découpés par slice, l'aide partagée à côté d'`AppFactory`, le document OpenAPI dans `Shared/Http/`) et « Changing the response of a published slice » (un champ ou une partie ajoutés facultatifs et omis à `null` par `[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`, jamais un champ renommé, retiré ou retypé, les clients prévenus de régénérer leurs types depuis le document OpenAPI, et un test qui compare le corps entier d'une requête d'avant à la réponse servie avant). Sa description les nomme en 996 caractères. `add-module` : la classe des codes construit aussi le lien vers la requête d'une slice du module, après le paragraphe de PB-135, et sa description le nomme. `docs/rules/HS018.md` : un test qui lit plusieurs slices est découpé par slice, jamais une classe à la racine d'un projet de test ni hors de `Features/`. `TemplatePackageTests.Agent_guidance_says_the_route_of_the_group_and_how_published_slices_evolve`, dans les deux variantes, rouge avant le ticket, et les textes attendus de deux tests plus anciens (PB-065 et le cas de la concurrence) suivent la nouvelle phrase. Choix tranchés par le ticket : les descriptions de `--route` de `hardslice-command` et `hardslice-query` ne changent pas, puisqu'elles disent déjà « under the group of the module » et « / for the group itself » (aucun template ne change, aucun `git grep` à donner), le 400 de deux groupes exclusifs sous le groupe reçu en second pour que les requêtes du premier gardent leurs 400, le verrou à deux clés (une constante `int` de classe et `hashtext` de la valeur), le test des réponses d'avant écrit dans le test d'intégration plutôt qu'un instantané, qui reste en section 9, et la forme partagée jamais dans le contrat, même pour deux slices d'un module. Contournement qu'Ottawa peut retirer : aucun code, puisque ses formes sont celles que la consigne donne (`--route /` de `JoinWaitlist`, le verrou par adresse, les DTOs répétés par slice, `ComparisonNames.QueryOf` et son test, ses `<Slice>ResponsesTests` dans le dossier de chaque slice, les champs omis à `null`, le 400 de l'owner sous les prix). Ses notes de ces tâches peuvent renvoyer à `add-slice`, `add-module` et `HS018.md` au lieu de décrire la forme. `dotnet build --no-restore`, `dotnet test --no-build` et `scripts/test-template.sh --only sample,blank` verts en local, la CI de `ci/pb-136` vérifiée par PB-137.

**Résultat observable**

`AGENTS.md` et `add-slice` disent que `--route` est relatif au groupe du module, et que `--route /` sert le groupe lui-même (`POST /waitlist` dans le module `Waitlist`). `add-slice` dit aussi :

- changer la réponse d'une slice publiée : un champ ajouté est facultatif et omis quand il est absent (`[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`), une partie ajoutée de même, le document OpenAPI régénéré pour ses clients, et un test qui garde les réponses d'avant.
- une forme de réponse que deux slices d'un module servent : répétée dans chaque slice, comme HS016 l'implique.
- une création sous une clé unique dont le doublon répond comme une création, sans révéler qu'il existe : le verrou pris sur la valeur unique (`pg_advisory_xact_lock` sur son hachage), jamais sur une constante, et son test de concurrence.
- deux groupes de filtres facultatifs exclusifs : le 400 sous les champs du groupe donné en second, la règle aussi dans le domaine, et une règle partagée par deux champs écrite une fois sur une `Expression`.
- le lien vers la requête d'une slice construit par le contrat de son module : une méthode à côté de la classe des codes, et le test qui le fait passer par le validateur de la slice.

`HS018.md` et `add-slice` disent où va un test qui lit les réponses de plusieurs slices : découpé par slice, dans le dossier de chacune.

**Constat**

Ottawa, phases 3 à 5 : chacun de ces cas tranché seul, sans consigne, puis noté dans le journal, et `POST /waitlist/waitlist` généré par un `--route waitlist` que la consigne semblait demander.

**Périmètre**

- `AGENTS.md` sans dépasser 150 lignes, `add-slice` et `add-module` des deux kits, leurs descriptions sous 1024 caractères, `HS018.md`, la description de `--route` dans `hardslice-command` et `hardslice-query` si elle ne le dit pas, `TemplatePackageTests` dans les deux variantes.
- Aucun template de plus : l'instantané des réponses dans `AppFactory`, `ToQueryString()` généré et l'ajout d'un champ au DTO d'une slice vont en section 9.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-137 : Revalider les paquets après PB-129 à PB-136, pour la mise à niveau d'Ottawa vs Gatineau

Statut : fait le 05/12/2026. Comme PB-127 : README racine, de l'outil, des analyseurs et du paquet de templates à jour des tickets, paquets reconstruits par `scripts/pack-local.sh`, `scripts/verify-published.sh` sur eux, CI de chaque branche `ci/pb-129` à `ci/pb-136` lue dans l'ordre, le premier rouge corrigé dans un commit qui finit par son ticket, puis la CI de `ci/pb-137` verte sur chaque groupe et `main` poussé. Essai de `dotnet hardslice upgrade` sur un clone jetable d'Ottawa (jamais le dépôt lui-même), avec un home, un `DOTNET_CLI_HOME`, un `NUGET_PACKAGES` et un `nuget.config` à lui. Le statut donne la procédure de sa mise à niveau, les conflits vus (les fichiers de `Shared/Http`, `Program.cs` et `appsettings.json` qu'Ottawa a déjà écrits pour la limite, les en-têtes, OpenAPI et le health check), et les contournements qu'il peut retirer d'après PB-129 à PB-136.

Fait le 05/12/2026. README du paquet de templates à jour de la limite de requêtes par adresse, des en-têtes transférés, du document OpenAPI, du health check et du `Dockerfile` de la solution générée, de `KeepRateLimits()` et `app.CreateClientFrom(address)` d'`AppFactory`, du 400 que déclare chaque slice à validateur, des deux refus et de `--samples` de `hardslice-value-object`. README de l'outil à jour du refus d'un fichier non suivi par `upgrade` et de ses deux commandes `git stash`, README racine de la limite et du document OpenAPI dans « What you get ». Le README des analyseurs n'avait rien à suivre : aucun ticket de la série ne change une règle.

CI lues dans l'ordre. `ci/pb-129` rouge (run 47348836598) sur `demo`, `sample-items` et `blank-items`. Les deux groupes d'éléments échouaient sur un second `using` de `Shared.Http` qu'ajoutait à `AppFactory.cs` la sonde des slices protégées de `scripts/test-template.sh` (CS0105), que PB-131 a corrigée de lui-même : verts dès `ci/pb-131`. `demo` est resté rouge de `ci/pb-129` à `ci/pb-136`, de deux causes. La première, de PB-129 : `verify-recorded` de `demos/add-feature` posait le `Program.cs` de chaque run enregistré, celui du template du 01/11/2026 avec l'enregistrement du module de l'agent, sur la solution générée, et reprenait ce que le template y enregistre depuis (la limite et les en-têtes, puis le health check et le document OpenAPI de PB-130 et PB-131), dont les tests d'intégration échouaient en 404 au lieu de 429. Corrigé dans `5b3b428` (PB-129) : chaque run garde dans `changes.base/` le fichier tel que le template de son run le générait, et `merge_template_changes` de `scripts/demo-common.sh` fusionne les changements de l'agent dans le fichier d'aujourd'hui par `git merge-file`, un conflit échouant. `DemoScriptTests` couvre la fusion, le conflit et la base de chaque run qui a changé `Program.cs`, rouges avant. La seconde, de PB-131, que la première masquait à partir de `ci/pb-131` : les fixtures, références et contournement de `demos/agent-fix` qui recopient `ConfirmBooking.cs` et `CancelBooking.cs` gardaient l'endpoint sans `.ProducesValidationProblem()`, et la référence de HS001 échouait `ApiDocumentTests`. Corrigé dans `59dd02b` (PB-131), la ligne ajoutée à chacune des quatorze copies. `scripts/demo-add-feature.sh verify-recorded` (`claude-opus-2`) et `scripts/demo-agent-fix.sh verify-reference` (HS001, HS005, HS007, HS010, HS011, HS016) verts en local, `dotnet build --no-restore` et `dotnet test --no-build` (1599 tests) verts, CI de `ci/pb-137` verte sur chaque groupe (run 47541278125). Paquets reconstruits par `scripts/pack-local.sh` sous `0.3.0-preview.3.dev.1796487534`, et `scripts/verify-published.sh` vert sur eux.

Essai de mise à niveau sur un clone jetable d'Ottawa (commit `9af7e40`, sans remote, son dossier non suivi `.hallmark/` recopié), avec un home, un `DOTNET_CLI_HOME`, un `NUGET_PACKAGES` et un `nuget.config` à lui, au-dessus du clone, qui sert le dossier du pack et nuget.org, et `HardSlice.Templates` `0.3.0-preview.3` installé d'abord comme chez Ottawa. Procédure :

1. Depuis un arbre git propre, `dotnet tool restore`, puis `dotnet tool update hardslice.tool --local --version <version>` : seul `.config/dotnet-tools.json` change.
2. `dotnet hardslice upgrade` refuse `.hallmark/` (code 1, rien d'écrit) et donne `git stash push --include-untracked -- .hallmark/`, puis `git stash pop` une fois la mise à niveau commitée (PB-134) : la première lancée telle quelle, puis `dotnet hardslice upgrade` à nouveau.
3. Code 3 : 12 fichiers HardSlice réécrits (les skills `add-aggregate`, `add-module` et `add-slice` dans `.claude/` et `.agents/`, `.config/dotnet-tools.json`, `Directory.Build.targets` de PB-133, `Directory.HardSlice.props`, `HS015.md`, `HS017.md`, `HS018.md`), 3 ajoutés (`docs/deploying.md`, `Shared/Http/ValidationFieldNames.cs` et son test), 2 mis à jour sans fusion, qu'Ottawa n'avait pas changés (`ValidationExceptionHandler.cs`, `AppFactory.cs`, qui gagne `KeepRateLimits()`, `CreateClientFrom` et la limite levée par défaut), 2 fusionnés sans conflit (`OttawaVsGatineau.csproj`, qui référençait déjà `Microsoft.AspNetCore.OpenApi`, et `ExceptionHandlersTests.cs`), 3 conflits, et 12 fichiers sans génération enregistrée, laissés tels quels avec leur diff : ceux qu'Ottawa avait écrits sous les noms que le template prend.
4. Les conflits. `Directory.Packages.props` : le même `Microsoft.AspNetCore.OpenApi` 10.0.14 des deux côtés, seul le commentaire diffère, celui d'Ottawa gardé. `Program.cs` : ses enregistrements et son pipeline contre ceux du template, résolus dans l'ordre d'Ottawa (en-têtes transférés, compression, gestionnaire d'exceptions, `app.UseCors()`, limite, document, health check, modules) avec les noms du template, `AddForwardedHeadersOfKnownProxies` et `UseForwardedHeadersOfKnownProxies` au lieu de `...OfTheEdge`, `app.MapApiDocument()` au lieu de `app.MapOpenApi(...).RequireRateLimiting(...)`, CORS et compression gardés. `AGENTS.md` : la ligne `Shared/Http` de la carte, réécrite pour dire la limite globale, la politique des écritures, les en-têtes des réseaux nommés, le document, CORS, la compression et le health check, et la ligne des tests d'intégration, qui garde celle d'Ottawa et gagne la phrase de `KeepRateLimits()` et `CreateClientFrom`. Le reste d'`AGENTS.md` (`--route /`, le 400 au nom du champ, la migration de production, les proxys) a fusionné sans conflit.
5. Les 12 fichiers, repris de `.hardslice/generation/` puis complétés de ce qui est à Ottawa. `RateLimitingServiceCollectionExtensions.cs` : celui du template, plus la politique des écritures d'Ottawa (`WritePermitLimit`, `WriteWindowSeconds`, `PerAddressWritesPolicy` par `limiter.AddPolicy`), `PerAddressPolicy` retirée avec sa `.RequireRateLimiting` sur le groupe des huit modules. `ForwardedHeadersServiceCollectionExtensions.cs` : celui du template, `ForwardedHeaders__RailwayEdge` remplacé dans `.railway/railway.ts` et `web/scripts/rehearse-deployment.ts` par `ForwardedHeaders__KnownNetworks__0=0.0.0.0/0` et `__1=::/0`, `ForwardLimit` laissé à 1 puisque l'edge réécrit `X-Forwarded-For` avec le seul visiteur, à vérifier après le déploiement par l'étape « 120 réponses 200 puis des 429 » de `docs/operations/deploiement.md`, et à monter si Railway ajoute des sauts. `ApiDocumentServiceCollectionExtensions.cs` : celui du template, plus le transformateur du titre « Ottawa vs Gatineau ». `ApiHealthCheckServiceCollectionExtensions.cs` : celui du template. `appsettings.json` : `Cors` et `RateLimiting` d'Ottawa (120 par 60 s, 10 par 600 s) et `ForwardedHeaders` du template. `Dockerfile` et `.dockerignore` : ceux du template, plus les exclusions d'Ottawa (`web/`, `tools/`, `tmp/`, `data/captures/`, `data/reference-cases/`), le reste de `data/` copié pour ses ressources embarquées. Tests : `ForwardedHeadersTests`, `ApiHealthCheckTests`, `ApiDocumentServiceCollectionExtensionsTests` et `RateLimitingTests` du template, ce dernier avec les tests d'Ottawa réécrits par `KeepRateLimits()` et `CreateClientFrom` (le 429 et ses en-têtes CORS, la politique des écritures sur chaque écriture, la fenêtre des écritures à part, les valeurs d'`appsettings.json`, le refus des réglages des écritures). `ApiDocumentTests` d'Ottawa gardé tel quel.
6. `dotnet new install HardSlice.Templates@<version>`, comme le dit la dernière ligne, puis `dotnet hardslice check` : build sans avertissement, 3326 tests unitaires et 91 d'architecture verts, et 4 des 316 tests d'intégration rouges, les instantanés `400-year-missing.txt` de `GetCities`, `GetNeighbourhoods`, `GetBeyondMoney` et `GetHouseholdArchetypes`, où le 400 écrit désormais `'year' must not be empty.` au lieu de `'Year' ...` (PB-131). Un changement voulu de l'API publiée : régénérés par `OTTAWAVSGATINEAU_UPDATE_RESPONSES=1`, et dit dans le « Résultat » de la tâche, comme `AGENTS.md` d'Ottawa le demande. Le check passe ensuite, ses 316 tests d'intégration compris.
7. Le résultat dans un commit à lui qui liste les fichiers protégés changés, pour la relecture du mainteneur et l'étiquette `hardslice-approved` : les six skills, `.config/dotnet-tools.json`, `Directory.Build.targets`, `Directory.HardSlice.props` et 22 fichiers de `.hardslice/generation/`. Puis `git stash pop`, qui rend `.hallmark/`.

Ottawa peut ensuite retirer, d'après PB-129 à PB-136 et ce que l'essai a fait : la politique `PerAddressPolicy` de ses huit groupes, de `MapOpenApi` et de `/health`, et le test qui l'exige sur chaque `RouteEndpoint` (seule `PerAddressWritesPolicy` reste, sur ses écritures), l'`IStartupFilter` de ses tests qui donnait l'adresse distante, `ForwardedHeadersSettings.RailwayEdge` et `AddForwardedHeadersOfTheEdge` (PB-129), son `Dockerfile` et son `.dockerignore` écrits à la main pour ceux du template et ses exclusions, son `ApiHealthCheckServiceCollectionExtensions` et ses tests pour ceux du template, et la section de la migration de `docs/operations/deploiement.md`, qui peut renvoyer à `docs/deploying.md` (PB-130), son `ApiDocumentServiceCollectionExtensions` et ses tests unitaires pour ceux du template, plus son titre, la ligne `MapOpenApi` de `Program.cs`, et `JsonNumberHandling.Strict` s'il ne tient pas à refuser un nombre écrit en chaîne (PB-131, gardé dans l'essai), et le `git stash push -u -- .hallmark` écrit à la main avant chaque mise à niveau, que le refus donne désormais (PB-134). Aucun code pour PB-132, PB-133, PB-135 et PB-136 : ses refus, ses classes d'échantillons, ses `Cited*` et ses formes de slices écrits à la main restent, et D6 de `docs/architecture.md` peut renvoyer à `add-aggregate` et `add-module`. Les fichiers de l'essai sont restés dans le dossier jetable, hors du dépôt d'Ottawa.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-137, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### PB-138 : Publier `0.3.0-preview.4`

Statut : fait le 07/12/2026. Version, lignes d'installation, liens des README à l'étiquette `v0.3.0-preview.4`, paragraphe « Status and limitations » du README, exemple de version locale de `CONTRIBUTING.md` et section datée de `CHANGELOG.md` dans un seul commit. Aucune limite du README racine n'est levée par la préversion : ses limites (l'adoption d'une solution existante, PostgreSQL seule base, les effets externes sans boîte d'envoi, Gemini CLI au niveau de repli, les garde-fous qui ne sont pas une frontière de sécurité) restent, PB-129 à PB-136 n'en touchant aucune, et ce qu'ils livrent est déjà dit par « What you get » (PB-130, PB-137) et par la section « Limitations » de `docs/item-templates.md`. Aucune règle à déplacer dans `AnalyzerReleases.Shipped.md` : `Unshipped.md` ne tient que son en-tête, et `## Release 0.3.0` couvre les préversions de 0.3.0. CI de `main` verte sur ce commit (run 47545347052). PB-140 s'est ajouté ensuite (arbitrage 32), revalidé par PB-141. Étiquette annotée `v0.3.0-preview.4` sur `5209e1c`, tête de `main` après PB-141, CI et performance vertes sur elle (runs 47800366796 et 47800366998), après l'accord du mainteneur le 07/12/2026. Run de release 47803009144 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget`, `verify`), `scripts/verify-published.sh 0.3.0-preview.4 <dossier> --clean` vert en local depuis NuGet.org, release GitHub en préversion avec la section du changelog, qui n'a aucun lien relatif. La section de `CHANGELOG.md` garde sa date du 05/12/2026, celle du commit de version : la changer aurait déplacé l'étiquette après la CI. Prévu, comme PB-128 : `Directory.Build.props` à `0.3.0-preview.4`, les lignes d'installation des README, les liens des README à l'étiquette `v0.3.0-preview.4`, le paragraphe « Status and limitations » du README, l'exemple de version locale de `CONTRIBUTING.md` et la section datée de `CHANGELOG.md` dans un seul commit, sa CI verte. Le README racine retire des limites ce que la préversion livre. L'étiquette annotée `v0.3.0-preview.4`, l'approbation de l'environnement `nuget`, `verify` et la release GitHub n'ont lieu qu'après l'accord du mainteneur. Ottawa se met ensuite à niveau sur les paquets publiés. Depuis l'arbitrage 32 (07/12/2026), l'étiquette attend PB-140 et PB-141, et se pose sur la tête de `main` après PB-141. Depuis PB-141 (07/12/2026), elle se pose sur le commit du statut de PB-141, « docs(backlog): record the revalidation of the packages after PB-140, its CI green on every group and the packs verified, and the commit that takes the tag of 0.3.0-preview.4 (PB-141) », tête de `main` une fois sa CI de `ci/pb-141` verte. Les paquets publiés tiennent alors PB-129 à PB-136 et PB-140, que dit la section `0.3.0-preview.4` de `CHANGELOG.md`.

**Acceptation**

```text
scripts/verify-published.sh 0.3.0-preview.4 <dossier> --clean
```

### Arbitrage validé le 07/12/2026, avant l'étiquette de `0.3.0-preview.4`

Avant de poser l'étiquette, le journal de Ghostline (`ghostline/docs/hardslice-friction.md`) a été relu. Quatre entrées y restaient ouvertes, dont deux du 17/11/2026 qu'aucun arbitrage n'avait vues. Celle du 07/11/2026 « moving to the packages published on NuGet.org » est fermée par PB-113. Validé par le mainteneur le 07/12/2026 : la recommandation ci-dessous, pour que la préversion qui mène l'API générée en production ne la livre pas avec deux défauts visibles dès le premier déploiement.

32. **Fin de `0.3.0-preview.4` (PB-140 et PB-141).** PB-139 est déjà réservé au cadrage de la boîte d'envoi.
    1. L'API générée hors de Development (entrée du 07/11/2026 « nothing for running the generated API outside Development »). PB-130 en a fait l'image : `Dockerfile` en Release, `chmod -R a+rX`, runtime `aspnet:10.0` avec les fuseaux horaires et ICU, port de `PORT`. Restent deux défauts. `appsettings.json` ne règle aucun niveau de `Logging` : hors de Development, EF Core écrit chaque commande SQL au niveau `Information`, celles des commandes récurrentes comprises, ce que Ghostline a vu dès la première requête. L'image runtime n'a pas `libgssapi-krb5-2`, et Npgsql le signale à chaque connexion. Décision : les niveaux de `Logging` dans `appsettings.json` et la bibliothèque dans l'image, chacun vérifié sur un conteneur lancé (PB-140).
    2. Vont en section 9, sur un seul cas réel chacune : un objet valeur calculé sur des collections par un service du module (entrée du 17/11/2026 « hardslice-value-object for a rule computed over collections »), et le changement d'une règle qui a calculé des agrégats déjà stockés (entrée du 17/11/2026 « nothing documents the change of a rule that stored aggregates were computed with »). Ni l'une ni l'autre ne touche ce que la préversion livre.
    3. PB-141 revalide les paquets après PB-140 et pousse `main`. L'étiquette de PB-138 se pose ensuite sur la tête de `main`, après l'accord du mainteneur.

Critères communs à PB-140 et PB-141 : ceux de PB-129 à PB-138, avec Ghostline à la place d'Ottawa. Le statut de chaque ticket nomme l'entrée de Ghostline qu'il ferme et le contournement que Ghostline peut retirer. Aucun ticket ne modifie le dépôt Ghostline.

### PB-140 : Régler les niveaux de journalisation de l'API générée et compléter son image pour Npgsql

Statut : fait le 07/12/2026. Ferme le reste de l'entrée « nothing for running the generated API outside Development » de `ghostline/docs/hardslice-friction.md` (arbitrage 32, point 1), dont PB-130 a fait l'image. Les deux défauts se reproduisent d'abord sur une solution générée depuis `main` (6305497) par `scripts/generate-app.sh`, paquets `0.3.0-preview.4.dev.1796636300`, avec l'exemple : son image construite par `docker build .`, ses migrations de production appliquées à un `postgres:18-alpine` jetable, le conteneur lancé en `Production`, puis `POST /bookings` et `GET /bookings/{id}`. Ses journaux tiennent chaque commande SQL d'EF Core au niveau `Information` (`Microsoft.EntityFrameworkCore.Database.Command[20101] Executed DbCommand`, la recherche du chevauchement, l'`INSERT`, la lecture par identifiant) avec chaque ligne de `Microsoft.AspNetCore.Hosting` et `Microsoft.AspNetCore.Routing` de la requête, et, à la première connexion, `Cannot load library libgssapi_krb5.so.2` suivi de `Error: libgssapi_krb5.so.2: cannot open shared object file: No such file or directory`, écrit sur la sortie d'erreur par le runtime de .NET quand Npgsql 10.0.3 (`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3) tente le chiffrement GSS. Il n'a paru qu'une fois ici, le pool gardant sa seule connexion. Ghostline l'a vu à chaque connexion. `src/MyApp/appsettings.json` gagne, dans les deux variantes, la section `Logging` du ticket : `Default` à `Information`, `Microsoft.AspNetCore` et `Microsoft.EntityFrameworkCore.Database.Command` à `Warning`. Une commande SQL en échec reste journalisée, au niveau `Error`. Choix tranché : `appsettings.Development.json` ne remet pas les commandes SQL à `Information` et garde la seule chaîne de connexion, comme l'entrée le proposait. Ghostline a lui-même mis ces commandes à `Warning` dans son `appsettings.Development.json`, et les tests d'intégration, dans leur environnement `IntegrationTests`, lisent les mêmes niveaux. Qui veut lire le SQL un moment règle `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command` à `Information`, ce que dit `docs/deploying.md`. Choix tranché pour Npgsql : `libgssapi-krb5-2` installé dans l'étape runtime du `Dockerfile`, avant `USER`, les listes d'apt retirées dans le même `RUN`, avec un commentaire qui dit pourquoi, plutôt que `GSS Encryption Mode=Disable`. La chaîne de connexion vient de l'hôte (`ConnectionStrings__Database`), et l'y écrire demanderait à chaque déploiement de s'en souvenir, ou du code dans `Shared/Persistence` qui retirerait Kerberos à une base qui le demande. L'image passe de 245 à 248 Mo. Vérifié à la main sur la même solution, ses deux fichiers changés, image reconstruite : après `POST /bookings` (201), `GET /bookings/{id}` (200) et un second `POST` (409), ses journaux ne tiennent plus que le démarrage (`Microsoft.Hosting.Lifetime`) et les lignes `ConfirmBookingCommand succeeded`, `GetBookingQuery succeeded` et `ConfirmBookingCommand failed with BookingConflictException` de `LoggingBehavior`, sans commande SQL ni `libgssapi_krb5`. `docs/deploying.md` de la solution gagne une section « The logs » et la bibliothèque dans l'étape runtime. `TemplatePackageTests` (`Generated_API_keeps_the_SQL_of_EF_Core_out_of_its_logs_and_its_image_holds_the_library_that_Npgsql_loads`, les deux variantes) vérifie les niveaux, l'absence de `Logging` dans `appsettings.Development.json`, l'installation avant `USER` et la fiche, rouge avant le ticket. `probe_container_image` de `scripts/test-template.sh` lit les journaux du conteneur après la réservation de l'exemple et échoue sur `Executed DbCommand` ou `libgssapi_krb5`, ou sans les journaux de l'application, vérifié sur les journaux d'avant (échec) et d'après (succès) du ticket. Une ligne de `CHANGELOG.md` sous `0.3.0-preview.4`. Contournement que Ghostline peut retirer à sa mise à niveau : les trois lignes de `libgssapi-krb5-2` de son `Dockerfile`, et dans son `appsettings.json` et son `appsettings.Development.json` les niveaux que le template donne désormais. Il garde `System.Net.Http.HttpClient` à `Warning`, propre à sa collecte. La mise à niveau rencontrera des conflits sur `Dockerfile` et `src/Ghostline/appsettings.json`, que Ghostline a écrits lui-même. `dotnet build --no-restore`, `dotnet test --no-build` (1601 tests) et `scripts/test-template.sh --only sample,blank` verts en local, l'image de `Demo` et celle de `Blank` construites, saines et sans commande SQL ni `libgssapi_krb5` dans leurs journaux, la CI de `ci/pb-140` vérifiée par PB-141.

**Résultat observable**

Une solution générée par `hardslice-api`, lancée hors de Development, dans son image comme par `dotnet run --environment Production`, n'écrit pas les commandes SQL d'EF Core à chaque requête ni à chaque cycle d'une commande récurrente, et garde les journaux de l'application au niveau `Information`. Son conteneur se connecte à PostgreSQL sans avertissement de Npgsql sur `libgssapi_krb5.so.2`.

**Constat**

Ghostline, 07/11/2026, image de sa roadmap 2.9 : sans `appsettings.json` qui règle `Logging`, le niveau par défaut `Information` journalise chaque commande de `Microsoft.EntityFrameworkCore.Database.Command`, cycles de collecte compris, dès la première requête du test de l'image. Npgsql journalise à chaque connexion que `libgssapi_krb5.so.2` manque dans l'image runtime. Ghostline a écrit un `appsettings.json` avec ses niveaux et installé `libgssapi-krb5-2` dans son `Dockerfile`. Le template de `0.3.0-preview.4` a un `appsettings.json` (limite de débit et en-têtes transférés, PB-129) sans `Logging`, et un `Dockerfile` sans la bibliothèque.

**Périmètre**

- Reproduire d'abord les deux défauts sur une solution générée depuis `main` : son image construite, lancée contre un PostgreSQL jetable, une requête qui lit la base, et les journaux du conteneur lus. Un défaut qui ne se reproduit pas n'est pas corrigé : le statut dit ce qui a été vu, avec la version de Npgsql.
- `appsettings.json` de `hardslice-api`, dans les deux variantes : une section `Logging` dont les niveaux valent dans tout environnement, `Default` à `Information`, `Microsoft.AspNetCore` et `Microsoft.EntityFrameworkCore.Database.Command` à `Warning`. Le ticket tranche si `appsettings.Development.json` remet les commandes SQL à `Information`, et l'écrit dans son statut.
- `Dockerfile` de `hardslice-api` : `libgssapi-krb5-2` installé dans l'étape runtime, avant `USER`, sans les listes d'apt, avec un commentaire qui dit pourquoi. Ou Npgsql réglé pour ne pas tenter GSS, si le ticket le juge meilleur, choix écrit dans le statut avec sa raison.
- `docs/deploying.md` de la solution générée, s'il parle des journaux ou de l'image.
- Une ligne de `CHANGELOG.md` sous `0.3.0-preview.4`, qui dit que `appsettings.json` et `Dockerfile` sont des fichiers de l'application, qui arrivent dans une solution existante par la fusion en trois voies de `dotnet hardslice upgrade`.

**Cas vérifiés**

- `TemplatePackageTests` : les niveaux de `Logging` d'`appsettings.json` et la bibliothèque du `Dockerfile`, dans les deux variantes, rouges avant le ticket.
- À la main, décrit dans le statut : l'image d'une solution générée, son conteneur lancé contre PostgreSQL, ses journaux sans commande SQL ni avertissement de Npgsql après une requête qui lit la base.
- Les groupes `sample` et `blank` : la solution générée construit son image et passe son check.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-141 : Revalider les paquets après PB-140

Statut : fait le 07/12/2026. Ne ferme aucune entrée de Ghostline à lui seul : il revalide ce que PB-140 ferme, le reste de l'entrée « nothing for running the generated API outside Development », dont Ghostline peut retirer les contournements que dit le statut de PB-140. README du paquet de templates relu : il dit que le `Dockerfile` construit l'image de production, ce qui reste vrai, et ne décrit ni les niveaux de `Logging` ni l'étape runtime de l'image. Rien à y suivre, pas plus que dans le README racine (« a `Dockerfile` and a health check for production »), celui de l'outil ou celui des analyseurs, aucune règle ni commande n'ayant changé. CI de `ci/pb-140` (run 47794520111, sur `0388d12`) verte sur chaque groupe, `demo` compris : aucun rouge à corriger. `dotnet build --no-restore` sans avertissement et `dotnet test --no-build` (1601 tests) verts en local. Paquets reconstruits par `scripts/pack-local.sh` sous `0.3.0-preview.4.dev.1796637297`, et `scripts/verify-published.sh` vert sur eux (`--source artifacts/packages`) : les analyseurs et l'outil restaurés depuis le dossier du pack, les solutions générées avec et sans `Bookings` passent `dotnet hardslice check` avant et après un module et une commande de leurs templates d'éléments. Ce commit, poussé seul sur `ci/pb-141` puisque PB-141 ne change aucun fichier livré, n'est poussé sur `main`, en avance rapide, qu'une fois sa CI verte sur chaque groupe. Prévu : comme PB-137, sans l'essai de mise à niveau d'Ottawa : README du paquet de templates à jour de PB-140 s'il décrit les fichiers changés, paquets reconstruits par `scripts/pack-local.sh`, `scripts/verify-published.sh` sur eux, CI de `ci/pb-140` lue et son rouge corrigé dans un commit qui finit par son ticket, puis la CI de `ci/pb-141` verte sur chaque groupe et `main` poussé. Le statut de PB-138 dit alors le commit où poser l'étiquette `v0.3.0-preview.4`. N'étiquette rien et ne publie rien.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-141, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### Arbitrage validé le 07/12/2026 : la boîte d'envoi (PB-139, puis PB-142 à PB-145)

Proposé au mainteneur et validé par lui le 07/12/2026 : les sept recommandations telles quelles, pour `0.3.0-preview.5`, avec deux ajouts du mainteneur, l'échec visible (point 8) et le nom stable de l'événement (point 9). Le même jour, le mainteneur a tranché deux questions que ces ajouts et le cas de référence posaient : le handler après validation écrit les agrégats de son module (point 2, qui ne diffère plus cette écriture), et le health check de la boîte d'envoi a son propre chemin, `/health` ne lisant toujours pas la base (point 8). Le 08/12/2026, il a ajouté un amendement au point 4 : la charge d'un message est effacée à sa publication. Chaque point garde ses options, et sa décision remplace la recommandation. Les noms de types, d'options et de clés de configuration ci-dessous sont ceux que PB-142 à PB-145 livrent. Deux projets réels attendent le mécanisme : Ghostline, dont l'entrée du 03/11/2026 « external effects of a command handler are not documented » a été fermée par PB-063 avec la boîte d'envoi différée, et Ottawa vs Gatineau, dont l'entrée du 24/11/2026 « no mechanism for the confirmation e-mail of a waitlist » reste ouverte : `JoinWaitlist` enregistre l'inscription et n'envoie rien, et la confirmation de l'adresse (double opt-in) attend le mécanisme. Le cas de référence est celui de la démo Brenier Demo Location (`brenier-demo-location/docs/socle.md`, §8.1, décidé le 07/12/2026), qui consomme la boîte d'envoi au lieu d'écrire la sienne : l'invitation d'un membre, envoyée après la commande qui l'invite, et la relance d'un retour manqué, envoyée après une commande récurrente, toutes deux par Resend avec une clé d'idempotence. Son gestionnaire note le résultat sur la ligne `OutgoingEmail` de l'e-mail (`Sent` avec l'identifiant de Resend, `Failed` après l'échec définitif), et l'échec définitif arrive dans Sentry. Aucun ticket ne modifie le dépôt de la démo.

33. **Boîte d'envoi des effets externes (PB-139).**
    1. Les réactions internes. Aujourd'hui, `DomainEventPublisher` publie chaque événement à ses `IDomainEventHandler<TEvent>` dans la transaction de la commande, avant sa validation, et une exception d'un handler annule toute la commande.
       - Option A : les réactions internes restent synchrones, dans la transaction, `IDomainEventHandler<TEvent>` inchangé. La boîte d'envoi ne porte que les réactions qui produisent un effet externe, par un second type de handler, appelé après la validation.
       - Option B : toutes les réactions deviennent asynchrones, publiées par la boîte d'envoi après la validation, chacune dans une transaction à elle.
       - B change le sens de tout ce qui est publié : une réaction qui tient un invariant entre deux agrégats ne valide plus avec la commande, une réaction en échec n'annule plus la commande ni son 409, chaque réaction doit devenir idempotente, et un test ne voit son effet qu'après la publication. Les solutions de Ghostline et d'Ottawa changeraient de comportement à leur mise à niveau sans un diagnostic. B est la forme qu'une base documentaire demande, mais celle-ci vient après v1.0, dans un second template de solution. A garde chaque contrat publié et en ajoute un. La table, le service de publication et la clé d'idempotence de A sont ceux que ce second template réutiliserait pour ses réactions internes : le prérequis de `plan.md` (« un outbox, avec des réactions asynchrones et idempotentes ») reste vrai.
       - Décision : A.
    2. La forme d'une réaction externe.
       - Le type : `IAfterCommitHandler<TEvent>` dans `Shared/Messaging`, `Task Handle(TEvent domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken)`, où `OutboxDelivery` donne la clé du message et le numéro de la tentative. Il vit seul dans une slice d'effet, `Features/<Module>/<Slice>/<Slice>.cs`, `internal`, enregistré par son module (`AddAfterCommitHandler<TEvent, TSlice>("<nom stable>")`, point 9), comme une slice de réaction. Le service de publication l'appelle dans un scope à lui, après la validation, hors de toute transaction pendant l'appel externe. Il lit la base par `AppDbContext`, appelle le port de l'effet, et n'envoie aucune requête par `IMediator`.
       - Amendement du 07/12/2026, tranché par le mainteneur pour le cas de référence : le handler peut changer les agrégats de son module par `AppDbContext`, comme une réaction synchrone, tel `OutgoingEmail` passé à `Sent` avec l'identifiant du fournisseur. Il n'appelle jamais `SaveChangesAsync`. Après son retour, le service de publication ouvre une transaction, publie les événements que ces changements ont levés (réactions synchrones et messages de la boîte d'envoi, comme pour une commande), enregistre, marque le message publié, et valide : les écritures du handler et la marque valident ensemble, et une exception, un conflit de jeton compris, annule les deux et compte une tentative. La marque ne vaut que si le bail est toujours celui de cette instance : sinon rien n'est validé, et l'instance qui a repris le message le publie. Après l'échec définitif, `OnFailedAsync(TEvent, OutboxDelivery, Exception, CancellationToken)`, une méthode de l'interface qui ne fait rien par défaut, est appelée une fois dans un scope à elle, et ses écritures valident avec la marque d'échec, tel `OutgoingEmail` passé à `Failed`. Si elle lève à son tour, le message est marqué en échec quand même, et les deux exceptions sont journalisées. Les options écartées : aucune écriture, ce que le cas de référence ne permet pas, ou une commande envoyée par `IMediator` depuis la slice d'effet, que HS016 interdit entre slices.
       - Le port de l'effet, tel `IEmailSender`, vit dans le contrat public du module qui en est propriétaire, comme `extract-to-domain` le dit déjà d'un port vers un service externe, son implémentation enregistrée par le module, et remplacée dans les tests. Il implémente une interface marqueur `IExternalEffect` de `Shared/Messaging`.
       - L'item template. Option A : une option booléenne `--after-commit` de `hardslice-event`, avec `--reaction` et `--reaction-only`, qui génère la slice d'effet et son test. Option B : un template à part, `hardslice-effect`. Décision : A. L'événement et sa réaction viennent déjà de `hardslice-event`, que la skill `add-domain-event` applique, et une option booléenne évite les valeurs de choix que `dotnet new` refuse sur une sous-commande.
       - Les règles. HS004 admet le handler après validation comme l'unique entrée d'une slice. HS014 et HS018 exigent son test. `hardslice.json` gagne deux contrats, `afterCommitHandler` et `externalEffect` : un changement délibéré d'un format publié, avec son test, que `dotnet hardslice upgrade` apporte aux solutions existantes. Pour interdire un effet externe dans la transaction, option A : la consigne seule, comme aujourd'hui. Option B : un test d'architecture. Option C : une règle d'analyseur HS020, qui signale, dans un handler de commande, un handler de requête et un `IDomainEventHandler<TEvent>`, un paramètre de constructeur, constructeur primaire compris, dont le type implémente le contrat `externalEffect`, et `System.Net.Mail.SmtpClient`. Décision : C, au build et dans le hook après édition, comme les autres règles à contrat. Sa limite est écrite dans `docs/rules.md` : un effet qui ne passe pas par un port marqué, tel un `POST` par un `HttpClient`, n'est pas détecté, et un `HttpClient` n'est pas signalé, une commande pouvant lire au dehors (PB-063).
    3. L'idempotence. La publication est au moins une fois : un handler qui a produit son effet et dont l'instance s'arrête avant d'avoir marqué le message le reverra.
       - Option A : une clé par message, l'identifiant de sa ligne, stable d'une tentative à l'autre, donnée au handler par `OutboxDelivery`. Le handler la passe au service externe quand celui-ci en accepte une (en-tête `Idempotency-Key`, identifiant de message d'un fournisseur d'e-mail ou d'un autre système), sinon il accepte un doublon rare.
       - Option B : une table des messages traités, lue et écrite par le service de publication. Elle ne protège qu'une écriture dans la base faite dans la même transaction que la marque, pas un effet au dehors : un e-mail envoyé puis une instance arrêtée avant la marque repart quand même. Elle servirait aux réactions internes asynchrones de l'option B du point 1, pas ici.
       - Option C : laissée au handler, sans clé fournie. Le cas de référence passe à Resend l'identifiant de `OutgoingEmail`, stable lui aussi : un handler qui a déjà une clé à lui la garde.
       - Décision : A, avec une ligne par événement et par handler, pour qu'un handler en échec ne rejoue jamais l'effet d'un autre. La consigne de `add-domain-event` dit « au moins une fois » et montre la clé passée au port.
    4. La publication.
       - L'écriture : `DomainEventPublisher`, dans la transaction, ajoute pour chaque événement, de chaque tour, et pour chaque `IAfterCommitHandler<TEvent>` enregistré pour son type exact, une ligne `OutboxMessage` (identifiant `Guid.CreateVersion7` de l'instant du `TimeProvider`, nom stable de l'événement et du handler, charge JSON par `System.Text.Json`, instant d'écriture, tentatives, instant de la prochaine, bail, instant de publication, instant d'échec définitif, dernière erreur). Le même `SaveChangesAsync` l'enregistre, et un rollback l'efface avec la commande. Un événement sans handler après validation n'écrit rien. La table est mappée par `AppDbContext` dans `Shared/Persistence`, hors du domaine, comme `HS902.md` le prévoit déjà. Le nom de l'événement et celui du handler sont des noms stables, jamais des noms de types .NET (point 9).
       - La lecture concurrente. Option A : une réservation par bail, dans une transaction courte, `SELECT ... WHERE published_at IS NULL AND failed_at IS NULL AND next_attempt_at <= @now AND (lease_until IS NULL OR lease_until <= @now) ORDER BY id LIMIT @batch FOR UPDATE SKIP LOCKED`, puis `lease_until = @now + bail` et la validation, puis les handlers hors transaction, puis la marque. Sous SQL Server, le même `UPDATE TOP (@batch)` sur une CTE ordonnée, avec `WITH (UPDLOCK, READPAST, ROWLOCK)` et `OUTPUT`. Option B : le verrou de ligne tenu pendant le handler, une transaction et une connexion du pool ouvertes pendant chaque appel externe. Option C : une seule instance élue qui publie, par un verrou consultatif, écartée comme l'aide de verrou consultatif de la section 9 et sans équivalent direct sous SQL Server. Décision : A, le SQL de la réservation dans une seule classe de `Shared/Persistence`, la seule à changer pour SQL Server en v1.0. Le handler reçoit un jeton annulé à la fin du bail (`Outbox:Lease`, 5 minutes par défaut), et une instance arrêtée laisse ses messages à une autre quand le bail expire.
       - Le réveil : une lecture toutes les `Outbox:PollInterval` (5 secondes par défaut), et une lecture immédiate quand `TransactionBehavior` valide une commande de la même instance qui a écrit un message. `LISTEN`/`NOTIFY` est écarté, propre à PostgreSQL et inutile avec ce réveil.
       - Les nouvelles tentatives : un délai qui double à chaque tentative depuis `Outbox:RetryDelay` (10 secondes) jusqu'à `Outbox:MaxRetryDelay` (1 heure), au plus `Outbox:MaxAttempts` tentatives (10). Au-delà, le message est en échec définitif : `failed_at` rempli, la dernière erreur gardée (type et message de l'exception), une ligne de journal au niveau `Error` (point 8). Une tentative en échec qui sera reprise est journalisée au niveau `Warning`, pour qu'un collecteur d'erreurs ne reçoive que l'échec définitif. Il n'est jamais purgé, et `docs/deploying.md` de la solution donne l'instruction SQL qui le remet en file. Aucun endpoint d'administration généré.
       - L'ordre : aucun garanti. Les messages sont réservés par identifiant, donc à peu près dans l'ordre de leur écriture, mais plusieurs instances, les nouvelles tentatives et les baux le défont. Un handler qui dépend de l'ordre lit l'état courant. Un ordre par agrégat est écarté : un message en échec bloquerait tous les suivants de sa clé.
       - La purge : les messages publiés depuis plus de `Outbox:Retention` (7 jours) sont supprimés par lots par le service de publication, au plus une fois par heure.
       - Amendement du 08/12/2026, tranché par le mainteneur : la charge effacée à la publication. Un événement peut porter une donnée que la base ne garde pas en clair, tel le jeton du double opt-in d'Ottawa, généré par la commande, dont l'agrégat ne garde que l'empreinte et que l'e-mail porte, ou celui d'une invitation de Brenier. Gardée jusqu'à la purge, la charge le tiendrait en clair 7 jours dans `outbox_messages`. La marque de publication met donc la charge à `null`, dans la même transaction que les écritures du handler, et la purge ne supprime plus que des métadonnées. Un message en échec définitif garde la sienne, que sa remise en file demande, et que le health check signale déjà. Les options écartées : la charge gardée jusqu'à la purge, et une rétention raccourcie, qui réduit la durée sans l'annuler.
       - Le service est un `BackgroundService` de `Shared/Messaging`, réglé par la section `Outbox` validée au démarrage, comme `AddRecurringCommand`. Il ne lit rien quand aucun `IAfterCommitHandler<TEvent>` n'est enregistré : une solution sans effet externe ne fait aucune requête de plus.
    5. Le temps. Chaque instant de la boîte d'envoi vient du `TimeProvider` du conteneur : l'identifiant, l'instant d'écriture, la prochaine tentative, le bail et la purge. Aucun `now()`, `CURRENT_TIMESTAMP` ni `SYSUTCDATETIME()` dans son SQL : l'instant est un paramètre, pour qu'un test sur `FakeTimeProvider` avance les tentatives et les baux sans attendre. Les attentes passent par `Task.Delay(delay, timeProvider, cancellationToken)`, sans `PeriodicTimer`.
       - Option A : HS010 garde sa portée, le domaine et les slices, où vit le handler après validation. Le service de `Shared` est prouvé par ses tests sur `FakeTimeProvider`, rien ne partant avant l'instant attendu.
       - Option B : HS010 étendue à `Shared`. Elle signalerait à leur mise à niveau le code que les solutions existantes ont écrit dans `Shared`, un changement de la portée d'un diagnostic publié, pour du code que le template écrit lui-même.
       - Décision : A.
    6. Les tests. `AppFactory` retire déjà les services hébergés de l'application : le service de publication ne tourne dans aucun test qui ne le garde pas.
       - Option A : `await app.PublishOutboxAsync()` sur `AppFactory`, qui fait une passe de publication dans le fil du test, par le même code que le service (réservation, handlers, marque), et rend ce qui a été publié et ce qui a échoué. Elle ne publie que les messages écrits par les commandes de cette instance, dont `AppFactory` relève les identifiants par un service de test, comme `HoldBeforeCommit`, pour qu'un test sur la base partagée ne lance jamais l'effet d'un autre.
       - Option B : une base à part pour chaque test d'un effet (`CreateIsolatedAsync`, PB-102), plus lourde, et exigée de chaque slice d'effet.
       - Option C : le service gardé par `KeepHostedService`, et le test qui attend son passage, sans fin déterministe.
       - Décision : A. Le test généré d'une slice d'effet remplace le port par un faux qui enregistre ses appels, envoie la commande par l'API, vérifie que rien n'est parti avant la publication, appelle `PublishOutboxAsync`, puis vérifie l'effet, dont le contenu métier reste un `TODO(hardslice):`, et qu'une seconde passe n'envoie rien. Les tests du template prouvent le reste une fois : une commande qui échoue après avoir levé l'événement n'écrit aucun message, une commande retenue par `HoldBeforeCommit` n'est pas publiée tant qu'elle n'est pas validée, puis, relâchée après la validation d'une commande concurrente, échoue en 409 sans message. Un handler en échec n'est repris qu'une fois `FakeTimeProvider` avancé au délai, puis échoue définitivement après la dernière tentative. Deux instances d'`AppFactory` qui publient en même temps publient chaque message une fois.
    7. La version cible.
       - Option A : la prochaine préversion, `0.3.0-preview.5`, avant le benchmark v0.4. Deux projets réels attendent, et le benchmark mesure les agents sur la solution dans la forme qu'elle gardera. Le SQL propre à PostgreSQL est isolé pour SQL Server.
       - Option B : avec v1.0, en même temps que SQL Server : écrit et vérifié une fois sur les deux bases, mais les projets attendent des mois, et v1.0 grossit.
       - Option C : après v1.0, avec les bases documentaires : la version stable sortirait sans mécanisme pour un e-mail.
       - Décision : A, découpé en quatre tickets : le mécanisme, avec le health check et les noms stables (PB-142), la slice d'effet et ses règles (PB-143), la documentation et la mise à niveau d'une solution existante (PB-144), puis la revalidation des paquets, qui rejoue le cas de référence (PB-145). La trace durable de chaque cycle d'une commande récurrente reste en section 9 : c'est une écriture qui survit à un rollback, pas un effet après la validation.
    8. L'échec visible, ajouté par le mainteneur.
       - Un health check `outbox`, enregistré par `AddHealthCheckOfTheApi` dans `Shared/Http` avec l'étiquette `outbox`, rend `Degraded` quand un message est en échec définitif, ou quand le plus ancien message en attente a été écrit il y a plus de `Outbox:MaxPendingAge` (15 minutes par défaut, validé au démarrage), selon le `TimeProvider`. Sa description donne le nombre de messages en échec et l'âge du plus ancien en attente, jamais leur contenu. Une base injoignable le rend `Degraded` aussi, jamais `Unhealthy`.
       - Son chemin, tranché par le mainteneur le même jour. Option A : `GET /health/outbox`, à lui seul, qui répond 200 quand il est `Healthy` et 503 quand il est `Degraded`, pour qu'un moniteur (Sentry, l'hôte) l'alerte, `/health` excluant l'étiquette `outbox`. Option B : dans `/health`, `Degraded` seulement, qui répond 200 et ne gêne aucun déploiement, mais qui ferait lire la base à `/health`, contre ce que PB-130 a écrit dans `docs/deploying.md`. Décision : A. `/health` garde sa promesse : il ne lit jamais la base, et un hôte ne redémarre pas l'API pour une boîte d'envoi en retard.
       - L'échec définitif est journalisé au niveau `Error`, avec l'exception, le nom stable de l'événement, celui du handler, l'identifiant du message et le nombre de tentatives, jamais la charge : Sentry, par son intégration à `ILogger`, ou tout collecteur réglé sur `Error` le reçoit. Le template ne prend aucune dépendance à Sentry.
    9. Le nom stable de l'événement, ajouté par le mainteneur. Le message stocke le nom stable de l'événement, jamais le nom de son type .NET, pour qu'un renommage du type ou de son espace de noms ne perde aucun message en attente.
       - L'événement porte son nom par un attribut `[DomainEventName("members.member-invited")]`, déclaré dans le projet du domaine, qui ne dépend que de la bibliothèque de base (HS001). Le handler a le sien, donné à son enregistrement : `AddAfterCommitHandler<TEvent, THandler>("members.send-invitation")`. Au démarrage, un événement qui a un handler après validation sans nom, deux types sous le même nom, ou deux handlers sous le même nom, arrêtent l'application avec un message qui les nomme, ce que lit `app.StartFailure<TException>()`.
       - Changer un événement qui a des messages en attente, consigne de `docs/deploying.md` de la solution et de la skill `add-domain-event` : renommer le type ou le déplacer ne change rien, son nom reste. Ajouter une propriété demande une valeur par défaut, qu'un message ancien n'a pas. Retirer une propriété ne change rien, la charge l'ignore. Renommer une propriété, changer son type ou le sens de l'événement demande un nouvel événement sous un nouveau nom : l'ancien type et son handler restent jusqu'à ce qu'aucun message de l'ancien nom ne soit en attente, ce que dit une requête SQL de `docs/deploying.md`, puis sont retirés. Un nom n'est jamais réutilisé pour un autre sens. Un message dont le nom est inconnu, ou dont la charge ne se relit pas, échoue définitivement à sa première tentative, ce que le health check montre.
       - Écarté : le nom du type .NET, même sans assembly, que tout renommage casse, et un nom tiré du nom de la slice, qui casse au déplacement d'une slice.

### PB-139 : Déclencher un effet externe après une commande par une boîte d'envoi

Statut : cadrage fait le 07/12/2026. Arbitrage 33 proposé puis validé par le mainteneur le même jour, avec ses deux ajouts, l'échec visible et le nom stable de l'événement, et l'amendement du point 2, qui laisse le handler après validation écrire les agrégats de son module. Découpé en PB-142 à PB-145, pour `0.3.0-preview.5`, qui portent le périmètre, les cas vérifiés et l'acceptation de la livraison. Le cas de référence est celui de la démo Brenier Demo Location (§8.1 de son socle) : l'invitation d'un membre et la relance d'un retour manqué, envoyées par Resend avec une clé d'idempotence.

**Résultat observable**

Une solution générée par `hardslice-api` déclenche un effet externe, tel un e-mail, un appel HTTP ou un message vers un autre système, à la suite d'une commande, endpoint ou commande récurrente, sans jamais le produire pour une commande annulée ni le perdre après sa validation. `dotnet new hardslice-event --reaction <Module>/<Slice> --after-commit` génère une slice d'effet et son test. Le message, sous le nom stable de l'événement, est écrit dans une table de boîte d'envoi dans la transaction de la commande, puis publié après la validation par un service hébergé, au moins une fois, au handler de la slice, qui reçoit une clé d'idempotence et peut noter son résultat dans un agrégat de son module. Une tentative en échec est reprise avec un délai, puis le message passe en échec définitif, journalisé au niveau `Error` et montré par `GET /health/outbox`. Plusieurs instances de l'application se partagent la publication sans publier deux fois un message, sauf quand une instance s'arrête pendant un handler. Une commande, une requête ou une réaction synchrone qui reçoit le port d'un effet externe échoue au build avec HS020. Le mécanisme tient sous PostgreSQL, et seule la requête de réservation change pour SQL Server.

**Constat**

- Décision du 31/10/2026 (arbitrages de l'incrément 4, `plan.md`, `specifications.md`) : les événements de domaine sont publiés à leurs handlers dans la transaction de la commande, sans boîte d'envoi ni bus. `DomainEventPublisher` les publie avant `SaveChangesAsync` et la validation de `TransactionBehavior`, et `IDomainEventHandler<TEvent>` interdit un effet externe, qui survivrait au rollback. `docs/rules.md` dit qu'un effet externe dans un handler n'est pas détecté.
- La limite est écrite dans le README (« an external effect that a rollback must cancel, such as an e-mail, has no mechanism yet ») et dans `CHANGELOG.md`. `add-slice` demande à l'agent de s'arrêter et de le dire à l'utilisateur au lieu d'écrire un tel effet. PB-138 n'a levé aucune de ces limites.
- `plan.md`, section « Après v1.0 : bases documentaires » (9d0f311) : un outbox, avec des réactions asynchrones et idempotentes, est le prérequis des bases documentaires, comble sous PostgreSQL la limite des effets externes, et se planifie comme un livrable à part.
- Ghostline, 03/11/2026, « external effects of a command handler are not documented » : fermée par PB-063, la boîte d'envoi différée en section 9 (« à arbitrer après PB-063 »). Son archive est rendue inoffensive par un nom tiré de son contenu, ce qu'un e-mail ne peut pas faire.
- Ottawa vs Gatineau, 24/11/2026, « no mechanism for the confirmation e-mail of a waitlist », ouverte : un second projet confirme la limite, et le double opt-in de sa liste d'attente l'attend.
- Le seul service hébergé du template est `RecurringCommandService`, sur le `TimeProvider` du conteneur. `AppFactory` retire les services hébergés que le test ne garde pas, et `HoldBeforeCommit<TCommand>()` retient une commande après son handler, avant la publication de ses événements et sa validation.

**Périmètre**

Celui de PB-142 à PB-145. Hors périmètre : les réactions internes asynchrones, un bus de messages, un endpoint d'administration des messages, la trace durable des cycles d'une commande récurrente (section 9), SQL Server (v1.0).

**Acceptation**

Arbitrage 33 validé par le mainteneur le 07/12/2026, et PB-142 à PB-145 faits.

### Critères communs à PB-142 à PB-145

- Ceux de l'incrément 4 : tout ticket qui modifie le template étend `scripts/test-template.sh` dans les deux variantes, le code généré compile sans diagnostic HS, seuls les tests `TODO(hardslice):` d'une slice générée échouent avant sa complétion, le contenu livré est en anglais sans tiret cadratin, et le `AGENTS.md` généré reste sous 150 lignes avec et sans l'exemple.
- La solution générée ne prend aucune dépendance de runtime à HardSlice, ni à Sentry, ni à un fournisseur d'e-mails. Le port d'un effet et son adaptateur sont des fichiers de l'application.
- Ce que les paquets ont publié ne change que délibérément, avec un test : le format de `hardslice.json`, la liste des fichiers protégés, les textes des diagnostics et des fiches.
- Chaque instant vient du `TimeProvider` du conteneur, et aucun test n'attend une durée réelle : ceux des tentatives, des baux, de la purge et de l'âge du health check avancent un `FakeTimeProvider`.
- Une constatation corrigée a un test qui échouait avant la correction.
- Série en file : chaque ticket vérifie en local `dotnet build --no-restore`, `dotnet test --no-build` et les groupes de son domaine (`scripts/test-template.sh --only`, table de `CONTRIBUTING.md`), commite sur `main` en local avec son statut, et pousse ses commits sur `ci/<ticket>` sans attendre sa CI. PB-145 lit la CI de chaque `ci/<ticket>` dans l'ordre, corrige le premier rouge, attend la sienne, qui tient toute la série, et pousse `main`.
- Aucun ticket ne modifie le dépôt de la démo Brenier Demo Location, ni ceux de Ghostline et d'Ottawa vs Gatineau. Le cas de référence est rejoué sur une solution générée, Resend remplacé par un faux gestionnaire HTTP.

### PB-142 : Écrire les messages de la boîte d'envoi dans la transaction de la commande et les publier après sa validation

Statut : fait le 08/12/2026, en local, poussé sur `ci/pb-142` sans attendre sa CI (série en file). `Shared/Messaging` : `IAfterCommitHandler<TEvent>` (`Handle`, et `OnFailedAsync` sans effet par défaut), `OutboxDelivery(Key, Attempt, IsLastAttempt)`, `IExternalEffect`, `AddOutbox()` (ligne ajoutée à `Program.cs`, après `AddPipelineBehaviors`), qui valide la section `Outbox` au démarrage, et `AddAfterCommitHandler<TEvent, THandler>(name)`. Le registre `AfterCommitHandlers`, construit au démarrage par `AddSingletonBuiltAtStart`, arrête l'application sur un événement sans `[DomainEventName]`, deux types ou deux handlers sous le même nom, avec un message qui les nomme. `DomainEventPublisher` ajoute un `OutboxMessage` par handler du type exact de chaque événement de chaque tour, et `TransactionBehavior` réveille `OutboxPublisher` après la validation. `OutboxProcessor`, le code commun au service et à `PublishOutboxAsync`, réserve par lots de 10 sous un bail (`OutboxClaims.ClaimAsync`, seul SQL propre à PostgreSQL, `FOR UPDATE SKIP LOCKED`, instants en paramètres), appelle le handler hors transaction avec un jeton annulé à la fin du bail, puis valide dans une transaction la marque conditionnée au bail (`lease_id`), les événements levés par le handler et ses écritures. La marque de publication efface la charge. Une tentative en échec est journalisée en `Warning` et reprise après un délai doublé, l'échec définitif en `Error` sans la charge, `OnFailedAsync` validé avec la marque d'échec, ou la marque seule et les deux exceptions journalisées s'il lève. Un nom inconnu ou une charge illisible échoue à la première tentative. Purge par lots au plus une fois par heure. Sans handler, `OutboxPublisher` s'arrête aussitôt et ne lit rien. `Shared/Http` : `OutboxHealthCheck`, sur `GET /health/outbox` (200 ou 503 avec sa description), que `/health` exclut. `Shared/Persistence` : la table `outbox_messages`, en snake_case pour le SQL de `docs/deploying.md`, et la migration `20261208161054_AddOutbox`. La variante sans exemple la garde désormais avec l'instantané : `template.json` n'exclut plus que les migrations de `Bookings` (`*_InitialCreate*`, `*_AddBooking*`), et l'instantané comme le `Designer` d'`AddOutbox` mettent le modèle de `Booking` sous `#if (!NoSample)`. `AppFactory` : `PublishOutboxAsync()`, extension de `WebApplicationFactory<Program>` qui ne publie que les messages écrits par l'instance et celles qui en dérivent, et rend `OutboxPublication` (publiés, repris, en échec, repris par une autre instance). `docs/deploying.md` de la solution : la section `The outbox`. Tests du template, sur un agrégat `OutboxProbe` et des handlers que seuls ces tests enregistrent, donc identiques avec et sans l'exemple : `OutboxPublisherTests` (21 cas, dont les deux instances concurrentes, le bail repris, les tentatives sur `FakeTimeProvider`, la remise en file par l'instruction de `docs/deploying.md` et la purge sur une base isolée), `OutboxHealthCheckTests` (4 cas, bases isolées) et `OutboxTests` (unitaires). Le cas de la commande récurrente ne passe pas par `RecurringCommandCycles`, dont `KeepHostedService` refuse une commande que le test enregistre lui-même : le test pilote `RecurringCommandService` par son moniteur et un `FakeTimeProvider`. `TemplatePackageTests` : les exclusions de la variante sans exemple, l'instruction de remise en file identique dans `docs/deploying.md` et dans le test, et aucun `now()` ni `CURRENT_TIMESTAMP` dans le code livré. `scripts/test-template.sh` : `GET /health/outbox` sur l'image des deux variantes, les migrations de la variante sans exemple réduites à `AddOutbox`, rétablies après le groupe `blank-items`, et ses tests de la boîte d'envoi listés. Démonstrations : les instantanés enregistrés des quatre runs de `demos/add-feature` et celui de la fixture de HS902 reçoivent l'entité `OutboxMessage`, un fichier que le template du run ne générait pas n'ayant pas de base pour `changes.base` (README de `demos/add-feature`). `dotnet build --no-restore` sans avertissement et `dotnet test --no-build` (1639 tests) verts en local. Les groupes `sample` et `blank` et les démonstrations n'ont pas tourné en local : le disque de la machine était plein (192 Go sur 193, 1,5 Go libres après la suppression de trois dossiers `/tmp/hardslice-template.*` abandonnés), trop peu pour générer, restaurer et construire les images. Leur vérification revient à la CI de `ci/pb-142`, que PB-145 lit. Le registre ne vérifie pas encore qu'un `IAfterCommitHandler<TEvent>` de l'application est enregistré : `ProgramTests` le fera avec la slice d'effet de PB-143.

**Résultat observable**

Dans une solution générée, avec et sans l'exemple, un événement qui a un `IAfterCommitHandler<TEvent>` enregistré écrit un message par handler dans la table `outbox_messages`, dans la transaction de la commande, sous le nom stable de l'événement. Après la validation, `OutboxPublisher` le publie au handler, au moins une fois, avec sa clé, enregistre ce que le handler a changé avec la marque du message, reprend une tentative en échec après son délai, et marque l'échec définitif, journalisé au niveau `Error` et montré par `GET /health/outbox`. `await app.PublishOutboxAsync()` publie dans un test d'intégration les messages de son instance.

**Constat**

Arbitrage 33, points 1 à 6, 8 et 9. Aujourd'hui, `DomainEventPublisher` ne publie qu'aux `IDomainEventHandler<TEvent>`, dans la transaction, `RecurringCommandService` est le seul service hébergé du template, et `/health` ne lit jamais la base (PB-130).

**Périmètre**

- `Shared/Messaging` : `IAfterCommitHandler<TEvent>` (`Handle` et `OnFailedAsync`, qui ne fait rien par défaut), `OutboxDelivery` (clé, tentative, dernière tentative ou non), `IExternalEffect`, `AddAfterCommitHandler<TEvent, THandler>(name)`, la section `Outbox` (`PollInterval`, `Lease`, `RetryDelay`, `MaxRetryDelay`, `MaxAttempts`, `Retention`, `MaxPendingAge`) validée au démarrage, et `OutboxPublisher`, un `BackgroundService` qui ne lit rien sans handler enregistré.
- `MyApp.Domain` : l'attribut `DomainEventName`. La vérification au démarrage des noms stables : manquant, en double pour deux types ou pour deux handlers.
- `DomainEventPublisher` écrit les messages, à chaque tour, et `TransactionBehavior` réveille le service après une validation qui en a écrit.
- `Shared/Persistence` : `OutboxMessage` mappé par `AppDbContext`, la classe de la requête de réservation (`FOR UPDATE SKIP LOCKED`, bail, instant en paramètre), et une migration `AddOutbox` à elle, dans les deux variantes, sans toucher les migrations publiées.
- La publication : handler hors transaction, puis, dans une transaction, les événements que ses changements ont levés, l'enregistrement et la marque conditionnée au bail. Tentatives doublées jusqu'au plafond, `Warning` pour une tentative reprise, `Error` pour l'échec définitif, `OnFailedAsync` dans la transaction de la marque d'échec. Charge mise à `null` par la marque de publication (amendement du 08/12/2026), gardée par la marque d'échec. Purge des messages publiés après `Outbox:Retention`, les messages en échec gardés.
- `Shared/Http` : le health check `outbox`, son étiquette, `GET /health/outbox` (200 ou 503 avec sa description), `/health` qui exclut l'étiquette.
- `AppFactory` : `PublishOutboxAsync()`, limitée aux messages de l'instance, qui rend les messages publiés et ceux en échec, et le commentaire d'en-tête qui la décrit.
- `docs/deploying.md` de la solution : la section `Outbox` (réglages, `GET /health/outbox` à donner à un moniteur, l'instruction SQL qui remet en file un message en échec, la requête qui compte les messages en attente d'un nom, et comment renommer ou changer un événement qui a des messages en attente).

**Cas vérifiés**

- Tests d'intégration du template, sur un événement et des handlers que seuls ces tests enregistrent, comme `DomainEventPublisherTests` : une commande validée écrit un message par handler, publié après la validation et jamais avant. Une commande en échec après avoir levé l'événement n'en écrit aucun. Une commande retenue par `HoldBeforeCommit` n'est pas publiée, puis, relâchée après la validation d'une commande concurrente, échoue en 409 sans message.
- Un handler qui change un agrégat : son changement et la marque valident ensemble. Un handler qui lève : ni l'un ni l'autre, et la tentative est comptée. Un bail expiré et repris par une autre instance : la marque de la première ne valide rien.
- Les tentatives sur `FakeTimeProvider` : reprise au délai, pas avant, échec définitif après `Outbox:MaxAttempts`, `OnFailedAsync` appelé une fois, ses écritures validées, une ligne `Error` qui nomme l'événement, le handler et le message sans sa charge.
- Deux instances d'`AppFactory` qui publient en même temps publient chaque message une fois.
- Une commande récurrente, par `RecurringCommandCycles` : son cycle écrit le message, publié après lui. Un cycle en échec puis repris par `WithRetries` n'écrit qu'un message.
- Les noms stables : un type renommé sous le même nom publie ses messages en attente. Un nom inconnu ou une charge illisible échoue à la première tentative. Le démarrage échoue sur un nom manquant ou en double, lu par `StartFailure`.
- `GET /health/outbox` : 200 sans message, 503 avec un message en échec, 503 quand le plus ancien en attente dépasse `Outbox:MaxPendingAge` sur `FakeTimeProvider`. `/health` répond 200 base arrêtée.
- La charge : effacée par la marque de publication, intacte quand un handler qui lève annule la marque, gardée par un message en échec définitif. Un message en échec remis en file par l'instruction SQL de `docs/deploying.md` se relit et se publie.
- La purge après `Outbox:Retention`. Sans handler après validation, aucune requête de la boîte d'envoi.
- `MigrationsTests` vert dans les deux variantes. Les groupes `sample` et `blank` : la solution générée construit, passe son check, et son image démarre.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-143 : Générer une slice d'effet après validation avec `hardslice-event --after-commit`, et refuser un effet externe dans la transaction

Statut : fait le 08/12/2026, en local, poussé sur `ci/pb-143` sans attendre sa CI (série en file). `hardslice-event --after-commit` (refusé sans `--reaction`, onzième refus du template) : l'événement porte `[DomainEventName("<module>.<événement>")]`, la slice d'effet un `internal sealed class <Slice>Handler : IAfterCommitHandler<TEvent>` seul, et son test d'intégration remplace le port par un faux, envoie la commande par l'API, vérifie que rien ne part avant `PublishOutboxAsync`, que l'effet part une fois avec la clé du message, que la seconde passe n'envoie rien, puis relit l'événement depuis son message (aller-retour JSON, noms stables). Le template affiche la ligne `AddAfterCommitHandler<TEvent, <Slice>Handler>("<module>.<slice>")`, et avec `--reaction-only` celle de l'attribut à ajouter à l'événement existant. Les noms stables sont en kebab-case par les générateurs `regex`, `join` et `casing`. Le `sourceName` `EventName` réécrirait `DomainEventName` et `AfterCommitRegistration.EventName` : deux symboles générés les écrivent, avec un `fileRename`, seul moyen que `applyFileRenamesToManualInstructions` les écrive aussi dans les lignes affichées (un `replaces` seul n'y suffit pas, vérifié sur un vrai `dotnet new`). Analyseurs : contrats facultatifs `afterCommitHandler` et `externalEffect` (une solution antérieure à la boîte d'envoi reste valide, PB-144 l'amène), HS004 admet la slice d'effet et nomme le rôle de chaque handler, HS020 nouvelle (`ExternalEffectAnalyzer`, erreur en `Recommended` et `All`, éteinte en `Minimum`) sur un paramètre de constructeur, primaire compris, d'un handler de commande, de requête ou de réaction synchrone dont le type implémente `externalEffect` ou est `SmtpClient`, lui-même ou porté par un type générique ou un tableau. HS900 la compte parmi les règles qui lisent les contrats. `ImmutableHashSet.Create` à trois arguments se liait à la surcharge `params ReadOnlySpan<T>` et ajoutait `System.Memory` à l'analyseur (`AnalyzerAssemblyTests`) : un tableau explicite. Template : `hardslice.json` et `HardSliceConfiguration` des tests d'architecture avec les deux contrats facultatifs, HS014 exige le test d'un handler après validation, `ProgramTests` vérifie que chaque handler après validation de l'application est enregistré pour son événement, fiche `HS020.md` et fiches HS004, HS014, HS018 et HS900 mises à jour. `OutboxPublisherTests.Reads_nothing_of_the_outbox_without_an_after_commit_handler`, de PB-142, échouait dès que l'application enregistrait son premier handler : le test retire désormais les enregistrements de l'application. Skills : `add-domain-event` gagne la section « An external effect after the commit » (le port du contrat du module, la clé `delivery.Key`, au moins une fois, le résultat noté dans un agrégat du module, `OnFailedAsync`, le nom stable et le changement d'un événement qui a des messages en attente, le secret gardé seulement jusqu'à la publication), `add-slice` y renvoie au lieu de « stop and tell the user ». `AGENTS.md` : les deux sortes de réaction, HS020 dans la liste des règles et des fiches, toujours sous 150 lignes avec et sans l'exemple. README (ligne de HS020), `docs/rules.md` (matrice et limite de HS020), `docs/item-templates.md`, `docs/agent-loop.md` et le README de l'analyseur suivent. `scripts/test-template.sh` : `probe_effect_template` (groupes `sample-items` et `blank-items`) génère le module `Members`, l'événement `MemberInvited` et sa slice d'effet `SendInvitation`, vérifie le refus, les lignes affichées, `--reaction-only`, que seul le test `TODO(hardslice):` échoue, puis la complétion de référence (l'agrégat `Member` et sa migration, la commande `InviteMember`, le port `IEmailSender : IExternalEffect` du contrat du module, un faux qui enregistre la clé et l'adresse) qui passe le check. `probe_external_effect` (groupes `sample-rules` et `blank-rules`) fait échouer les deux scripts sur HS020 et HS014 avec leur fiche et leur skill. `register_slice` lit la ligne `AddAfterCommitHandler`. `dotnet build --no-restore` sans avertissement et `dotnet test --no-build` (1663 tests) verts en local. Les deux sondes ont tourné seules, en local, sur la solution de l'exemple générée par les paquets du jour : elles passent. Les quatre groupes complets n'ont pas tourné en local (disque à 97 %, 6,7 Go libres) : leur vérification, la variante sans exemple comprise, revient à la CI de `ci/pb-143`, que PB-145 lit. Deux fichiers écrits par erreur à la racine du système de fichiers pendant la mise au point d'une sonde, `/MailOnEffectProbed.cs` et `/SendOnEffectProbed.cs`, restent à supprimer à la main : leur suppression a été refusée à l'agent.

**Résultat observable**

`dotnet new hardslice-event --project src/<App>/<App>.csproj --module <Module> --name <Event> --reaction <Module>/<Slice> --after-commit` génère l'événement avec son nom stable, la slice d'effet `<Slice>` qui implémente `IAfterCommitHandler<TEvent>`, et son test d'intégration, et affiche la ligne `AddAfterCommitHandler` à ajouter au module. Avec `--reaction-only`, la slice seule, et la ligne de l'attribut à ajouter à l'événement existant. La skill `add-domain-event` mène l'agent du port de l'effet à la clé d'idempotence. HS020 signale, au build, un port d'effet externe reçu par un handler de commande, de requête ou de réaction synchrone.

**Constat**

Arbitrage 33, points 2, 3, 6 et 9. Aujourd'hui, `add-slice` demande à l'agent de s'arrêter et de le dire à l'utilisateur devant un effet qu'un rollback doit annuler, et `docs/rules.md` dit qu'un effet externe dans un handler n'est pas détecté.

**Périmètre**

- `hardslice-event` : `--after-commit`, refusé sans `--reaction` (code de refus des templates), ses fichiers dans les deux variantes, sa complétion de référence dans `scripts/test-template.sh` (groupes `sample-items` et `blank-items`) : l'invitation d'un membre du cas de référence, un port `IEmailSender : IExternalEffect` du contrat du module, un faux qui enregistre ses appels, et la clé passée au port.
- Le test généré : le port remplacé par un faux, la commande envoyée par l'API, rien d'envoyé avant `PublishOutboxAsync`, l'effet après, rien de plus à une seconde passe, le contenu métier en `TODO(hardslice):`, et l'aller-retour JSON de l'événement.
- La skill `add-domain-event` : une section sur la réaction après validation (le port dans le contrat du module, la clé, au moins une fois, le résultat noté dans un agrégat du module, `OnFailedAsync`, le nom stable et comment changer un événement qui a des messages en attente, et qu'un événement ne porte un secret que si l'effet qui le lit en a besoin, la boîte d'envoi ne le gardant que jusqu'à la publication). `add-slice` : la phrase « stop and tell the user » remplacée par le renvoi à cette section. `AGENTS.md` : le point des événements dit les deux sortes de réaction, sous 150 lignes avec et sans l'exemple.
- `hardslice.json` : les contrats `afterCommitHandler` et `externalEffect`, dans le template et dans la lecture de la configuration par les analyseurs et l'outil (HS900 à HS902 compris), un changement délibéré d'un format publié, avec son test.
- Les règles : HS004 admet le handler après validation comme entrée d'une slice, HS014 et HS018 exigent son test, HS020 nouvelle (analyseur, fiche `HS020.md` dans le template et embarquée par l'outil, ligne du tableau des règles du README, `AnalyzerReleases.Unshipped.md`, skill nommée par le diagnostic). Sa limite écrite dans `docs/rules.md` : un effet qui ne passe pas par un port marqué n'est pas détecté.

**Cas vérifiés**

- Tests des analyseurs : HS020 sur un paramètre de constructeur, primaire compris, d'un handler de commande, de requête et de réaction synchrone, dont le type implémente `externalEffect`, et sur `SmtpClient`. Aucun diagnostic dans un handler après validation, ni pour un `HttpClient`. HS004, HS014 et HS018 sur une slice d'effet.
- `TemplatePackageTests` : les fichiers de `--after-commit` et son refus sans `--reaction`.
- Les groupes `sample-items` et `blank-items` : seuls les tests `TODO(hardslice):` échouent avant la complétion de référence, qui passe le check. Les groupes `sample-rules` et `blank-rules` : la violation de HS020 semée échoue avec son diagnostic, sa fiche et sa skill.
- Le test de longueur de `AGENTS.md` et `ReadmeTests`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items,sample-rules,blank-rules
```

### PB-144 : Documenter la boîte d'envoi et l'apporter à une solution existante par `dotnet hardslice upgrade`

Statut : fait le 08/12/2026, en local, poussé sur `ci/pb-144` sans attendre sa CI (série en file). README : la limite des événements retirée de « Status and limitations », la boîte d'envoi dans la ligne du template de « What you get », la ligne d'après v1.0 de la feuille de route, qui demande désormais des réactions asynchrones sur la boîte d'envoi, et la ligne de HS020 relue, inchangée. `docs/rules.md` : la limite des événements réécrite (réactions synchrones dans la transaction, effets après la validation par la boîte d'envoi, au moins une fois, sans ordre garanti, la clé du message passée au service externe), celle de HS020 déjà écrite par PB-143. `specifications.md` : un point sur l'effet externe à côté de celui des événements, et la version v2.5 de l'historique. `plan.md` : la décision du 31/10/2026 complétée par l'arbitrage 33, et le prérequis des bases documentaires réécrit, la boîte d'envoi existant et les réactions internes asynchrones restant à faire. `CHANGELOG.md` : la section `0.3.0-preview.5`, non datée, liée à la comparaison avec `v0.3.0-preview.4` jusqu'à la publication, avec ce que PB-142 et PB-143 livrent et « Upgrading from 0.3.0-preview.4 ». `Directory.Build.props` garde `0.3.0-preview.4`, que la publication change (`docs/releasing.md`). Les nouveaux fichiers de `Shared` n'entrent pas dans la liste des fichiers protégés, qui ne change pas : `Shared` appartient à l'application depuis le premier template, la mise à niveau les ajoute puis les fusionnera à trois voies comme le reste de `Shared`, et ce qui garde la boîte d'envoi, `hardslice.json`, les tests d'architecture et les fiches, est déjà protégé, HS020 vivant dans l'analyseur. Constat d'une mise à niveau à la main puis de la sonde, dans les deux variantes : l'upgrade ajoute 15 fichiers (ceux de `Shared/Messaging`, `Shared/Persistence` et `Shared/Http`, `DomainEventNameAttribute.cs`, leurs tests, `HS020.md` et la migration `AddOutbox` avec son `Designer`), réécrit 15 fichiers HardSlice, dont `hardslice.json` avec ses deux contrats, met à jour 9 fichiers de l'application, fusionne `Program.cs` sans conflit, et laisse l'instantané `AppDbContextModelSnapshot.cs` à résoudre : en conflit avec l'exemple, l'entité de l'application et `OutboxMessage` ajoutées au même endroit, listé à fusionner avec son diff sans l'exemple, dont la génération de `0.3.0-preview.4` n'avait pas d'instantané. Gardé tel que la solution l'a, il ne fait pas échouer `MigrationsTests` seul, comme le ticket le supposait : EF Core refuse de migrer la base des tests d'intégration (`PendingModelChangesWarning`), et tous échouent, ce que dit `CHANGELOG.md`, qui interdit aussi d'ajouter une migration pour l'instantané, `AddOutbox` créant déjà la table. `scripts/test-template.sh` : `probe_outbox_upgrade` (groupe `upgrade`), sur `Outboxless` sans l'exemple et `OutboxlessSample` avec, installe `HardSlice.Templates` `0.3.0-preview.4` depuis NuGet.org, génère la solution, le module `Fleet`, l'agrégat `Vehicle` et sa migration `AddVehicles`, met l'outil à jour, lance la mise à niveau (code 3), vérifie les fichiers ajoutés, `hardslice.json`, `Program.cs` avec `AddOutbox` et le module, et l'instantané seul laissé à résoudre, puis le check rouge sur l'instantané de la solution, avec `PendingModelChangesWarning` et `MigrationsTests`, et vert une fois l'instantané résolu comme le dit `CHANGELOG.md`, `dotnet ef migrations has-pending-model-changes` compris, avec les 21 tests de `OutboxPublisherTests` sur la table créée par `AddOutbox`. Le `nuget.config` de ses solutions associe `HardSlice.*` aux deux sources : associé au seul flux local, la sonde échouait à la restauration de `0.3.0-preview.4`, qu'un essai à la main avait masquée par le cache NuGet de la machine. La section 9 : la ligne de la boîte d'envoi retirée, celle de la trace durable des cycles mise à jour. `dotnet build --no-restore` sans avertissement et `dotnet test --no-build` (1663 tests) verts en local. Le groupe `upgrade` vert en local : ses quatre sondes existantes dans un premier passage, les deux nouvelles dans un second, après la correction du `nuget.config`, par une copie temporaire du script réduite à elles.

**Résultat observable**

La documentation ne dit plus qu'un effet externe n'a aucun mécanisme : le README, `CHANGELOG.md`, `docs/rules.md`, `specifications.md` et `plan.md` décrivent la boîte d'envoi et ses limites. Une solution générée par `0.3.0-preview.4`, avec ses propres migrations, passe à la boîte d'envoi par `dotnet hardslice upgrade`, et la consigne de `CHANGELOG.md` dit ce qu'elle a à faire.

**Constat**

Arbitrage 33, point 7. La limite est écrite dans le README, `CHANGELOG.md` (`0.3.0-preview.1`) et `docs/rules.md`, et la section 9 tient la ligne de la boîte d'envoi.

**Périmètre**

- README : la limite retirée de « Status and limitations », la boîte d'envoi dans « What you get », la ligne de HS020 vérifiée. `docs/rules.md` : la limite des événements réécrite (réactions synchrones dans la transaction, effets après la validation, au moins une fois, sans ordre), celle de HS020.
- `specifications.md` et `plan.md` : la décision du 31/10/2026 complétée par l'arbitrage 33. Le prérequis des bases documentaires dit que la boîte d'envoi existe, et que leurs réactions internes asynchrones restent à faire.
- `CHANGELOG.md`, section `0.3.0-preview.5` non datée : ce qui est livré, et la mise à niveau. Les fichiers de `Shared` arrivent par la fusion à trois voies, la migration `AddOutbox` aussi. L'instantané `AppDbContextModelSnapshot.cs` d'une solution qui a ses migrations entre en conflit, et la ligne dit comment le résoudre (garder ses entités, ajouter `OutboxMessage`, puis `dotnet ef migrations has-pending-model-changes`). `hardslice.json` gagne ses deux contrats.
- Le statut dit si les nouveaux fichiers de `Shared` entrent dans la liste des fichiers protégés, ce qui change une liste publiée.
- La section 9 : la ligne de la boîte d'envoi retirée, celle de la trace durable des cycles mise à jour.

**Cas vérifiés**

- Le groupe `upgrade` : une solution générée par les paquets de `0.3.0-preview.4`, avec une migration à elle, mise à niveau vers les paquets locaux : la fusion apporte les fichiers, `MigrationsTests` échoue tant que le conflit de l'instantané n'est pas résolu comme le dit `CHANGELOG.md`, puis le check passe, la table créée par la migration.
- `ReadmeTests` : le tableau des règles et les liens.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade
```

### PB-145 : Revalider les paquets après PB-142 à PB-144, sur le cas de référence de Brenier Demo Location

Statut : fait le 08/12/2026. La CI de la série, lue dans l'ordre : `ci/pb-142` (run 48106004308) rouge sur `demo`, `sample`, `blank`, `sample-items` et `blank-items`, puis `ci/pb-143` (run 48116639455) et `ci/pb-144` (run 48120423833) rouges sur les mêmes causes, `blank-rules` et `names` en plus par le même test. Trois causes, toutes de PB-142, corrigées dans un commit qui finit par PB-142. Un : `OutboxPublisherTests.Publishes_each_message_once_when_two_instances_publish_at_the_same_time` écrivait deux messages par sonde, que les deux instances traitaient parfois en même temps, et le jeton de concurrence `xmin` de la sonde, que le handler écrit, en faisait reprendre un après son délai (23 publiés sur 24, `DbUpdateConcurrencyException` dans le journal) : le test écrit un message pour chacune de ses 24 sondes, et vérifie qu'aucun n'est repris. Deux : `probe_integration_isolation` attendait la seule ligne de `ProbeHostedService` dans les journaux, où `AppFactory` dit aussi qu'il retire `OutboxPublisher` : la sonde attend les deux lignes, et celle de `OutboxPublisher` seule dans le test qui garde `ProbeHostedService`. Trois : dans le job `demo`, `AddOutbox()` vient après `AddPipelineBehaviors()`, la ligne après laquelle les runs enregistrés `claude-opus-2` et `codex` ont ajouté `AddCatalogModule()`, et `git merge-file` y voyait un conflit. `merge_template_changes` (`scripts/demo-common.sh`) garde désormais les deux côtés de deux insertions au même endroit, les lignes de l'agent d'abord, et échoue toujours sur tout autre conflit, ce que dit le README de `demos/add-feature`. `DemoScriptTests.Merge_template_changes_keeps_the_edits_of_the_agent_and_what_the_template_added_since_its_run` attendait l'échec de deux insertions : il vérifie la fusion de `AddOutbox()`, rouge avant la correction, et l'échec d'un conflit sur une ligne de la base. Les README des paquets relus : celui de `HardSlice.Analyzers` nomme HS020, celui de `HardSlice.Tool` n'a rien à changer, et celui de `HardSlice.Templates` ne disait rien de la boîte d'envoi. Il décrit désormais la boîte d'envoi et `/health/outbox`, `--after-commit` avec un exemple, et `app.PublishOutboxAsync()`, que `ReadmeTests.Templates_package_readme_describes_the_outbox_and_the_effect_slice` vérifie, rouge avant. Les paquets `0.3.0-preview.4.dev.1796751843` reconstruits par `scripts/pack-local.sh`, et `scripts/verify-published.sh` vert sur eux (`--source artifacts/packages --clean`). Le cas de référence rejoué à la main sur la solution `Brenier`, générée sans l'exemple depuis ces paquets, hors du dépôt : le module `Team`, les agrégats `Member` (`Invite`, une adresse unique), `Loan` (`Lend`, `RemindMissedReturn`) et `OutgoingEmail` (`Sent` avec l'identifiant de Resend, `Failed` avec l'erreur, sous la clé du message), leur migration `AddTeam`, la commande `InviteMember` (`--parameters Email:string`), la commande récurrente `RemindMissedReturns` (`--parameters none --every 00:01:00`), et les événements `MemberInvited` et `ReturnReminderDue` avec leurs slices d'effet `SendInvitation` et `SendReturnReminder`, générées par `--after-commit`, qui envoient par le port `IEmailSender : IExternalEffect` du contrat du module et notent le résultat sur `OutgoingEmail`. L'adaptateur `ResendEmailSender` appelle `POST /emails` avec `Authorization` et `Idempotency-Key`. HS019 suggère le passé pour `ReturnReminderDue`, le nom du ticket, sans bloquer. Ses tests d'intégration passent par un faux `HttpMessageHandler` de Resend, qui vérifie la clé du compte et `Idempotency-Key` et rend le même identifiant pour la même clé : rien n'est envoyé pour une invitation en double (409) ni pour un cycle annulé (`HoldBeforeCommit`, un conflit sur le prêt), un e-mail part par commande validée et rien de plus à la seconde passe, trois tentatives sous la même clé sur un `FakeTimeProvider` finissent `Sent`, l'échec définitif après `Outbox:MaxAttempts` est noté `Failed` par `OnFailedAsync`, journalisé une fois en `Error` et répondu par 503 sur `GET /health/outbox` d'une base isolée, et trois cycles de `RemindMissedReturns` relancent deux prêts manqués sur trois, dont les deux e-mails partent ensuite. `scripts/check.sh` vert du premier coup (96 tests unitaires, 93 d'architecture et 81 d'intégration). Puis l'image, construite par son `Dockerfile` avec l'analyseur du flux local comme `test-template.sh` le fait, lancée contre PostgreSQL 18 migré par `dotnet ef database update`, avec un faux Resend HTTP sur l'hôte : `ada`, invitée deux fois (200 puis 409), reçoit un seul e-mail, `flaky`, refusée une fois par Resend, reçoit le sien à la seconde tentative sous la même clé, et `refuse`, toujours refusée, échoue pour de bon après trois tentatives sous la même clé (deux `warn` puis un `fail` sans la charge), notée `Failed`, et `GET /health/outbox` répond 503 (`Degraded: 1 messages failed for good, no message pending.`) quand `GET /health` reste à 200. Le prêt dû la veille est relancé par un cycle de la commande récurrente et son e-mail part, pas celui du prêt dû le lendemain. Chaque `OutgoingEmail` a l'identifiant de son message, dont la charge est effacée une fois publié et gardée en échec. Une seule embûche, celle du faux et non de HardSlice : `JsonContent` part en `Transfer-Encoding: chunked`, que le premier faux en Python ne lisait pas. `dotnet build --no-restore` sans avertissement et `dotnet test --no-build` (1664 tests) verts en local. La CI de `ci/pb-145` verte sur chaque groupe, puis `main` poussé en avance rapide. Rien n'est étiqueté ni publié.

**Résultat observable**

Les paquets reconstruits tiennent la boîte d'envoi, vérifiée de bout en bout sur une solution générée depuis eux qui rejoue le cas de référence, la CI de chaque `ci/<ticket>` de la série est verte, et `main` est poussé. Rien n'est étiqueté ni publié.

**Constat**

Arbitrage 33, point 7, et le cas de référence (§8.1 du socle de Brenier Demo Location).

**Périmètre**

- La CI de `ci/pb-142`, `ci/pb-143` et `ci/pb-144` lue dans l'ordre, le premier rouge corrigé dans un commit qui finit par son ticket, puis la CI de `ci/pb-145` verte sur chaque groupe, et `main` poussé en avance rapide.
- README des trois paquets relus pour PB-142 à PB-144.
- Paquets reconstruits par `scripts/pack-local.sh`, `scripts/verify-published.sh` sur eux.
- À la main, décrit dans le statut, sur une solution générée depuis ces paquets, sans l'exemple : un module `Team` dont la commande `InviteMember` lève `MemberInvited`, et une commande récurrente `RemindMissedReturns` qui lève `ReturnReminderDue`, chacun avec sa slice d'effet générée par `--after-commit`. Elles envoient par un port `IEmailSender` dont l'adaptateur appelle l'API de Resend avec l'en-tête `Idempotency-Key`, servie par un faux gestionnaire HTTP, et notent le résultat sur un agrégat `OutgoingEmail` (`Sent` avec l'identifiant rendu, `Failed` par `OnFailedAsync`). Vérifié : rien n'est envoyé pour une commande annulée, un e-mail par commande validée, la même clé à chaque tentative, l'échec définitif en `Error` dans les journaux et en 503 sur `GET /health/outbox`, l'image construite et lancée contre PostgreSQL publie ses messages.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-145, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### PB-146 : Publier `0.3.0-preview.5`

Statut : fait le 09/12/2026. Commit de version `04ffb89`, CI et performance vertes sur lui (runs 48134772785 et 48134772738). Étiquette annotée `v0.3.0-preview.5` sur `04ffb89`, tête de `main`, après l'accord du mainteneur le 08/12/2026. Run de release 48138609194 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget`, `verify`), `scripts/verify-published.sh 0.3.0-preview.5 <dossier> --clean` vert en local depuis NuGet.org (les trois paquets servis par NuGet.org, les deux solutions vertes avant et après un module et une slice de commande), release GitHub en préversion avec la section du changelog, dont le seul lien relatif, vers « Upgrading a generated solution » de `docs/getting-started.md`, pointe sur le fichier à l'étiquette. Prévu, comme PB-138 : `Directory.Build.props` à `0.3.0-preview.5`, les lignes d'installation du README racine, de `docs/getting-started.md` et du README du paquet de templates, les liens des README des trois paquets à l'étiquette `v0.3.0-preview.5`, le paragraphe « Status and limitations » du README, l'exemple de version locale de `CONTRIBUTING.md`, et la section de `CHANGELOG.md` datée du 08/12/2026 avec son lien vers la release, dans un seul commit, sa CI verte. Les limites du README racine ne bougent pas : PB-144 a déjà retiré celle des effets externes. Restent à `0.3.0-preview.4`, à dessein, la version d'où part la mise à niveau vérifiée par le groupe `upgrade` (`outbox_upgrade_version` de `scripts/test-template.sh`) et la ligne de `docs/item-templates.md` qui nomme les solutions générées avant cette version. L'étiquette annotée `v0.3.0-preview.5` se pose sur ce commit, tête de `main`, une fois sa CI et sa performance vertes et après l'accord du mainteneur, puis l'approbation de l'environnement `nuget`, `scripts/verify-published.sh 0.3.0-preview.5 <dossier> --clean` depuis NuGet.org, et la release GitHub en préversion avec la section du changelog. Ottawa vs Gatineau se met ensuite à niveau sur les paquets publiés, pour l'e-mail de confirmation de sa liste d'attente, et Brenier Demo Location consomme la boîte d'envoi publiée.

**Acceptation**

```text
scripts/verify-published.sh 0.3.0-preview.5 <dossier> --clean
```

### PB-147 : Ne pas relancer la vérification de fin quand rien de ce qu'elle lit n'a changé

Statut : fait le 10/12/2026, en local seulement, sur `main` (commit de travail `f625fed`), rien n'est poussé, étiqueté ni publié. Les tests de `PassedCheckTests` (17) échouaient à 8 sur 17 sans le changement de `AgentHook` (les fins sans changement et hors du périmètre lançaient la vérification). `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1681 tests), et `scripts/test-template.sh --only sample-hooks` vert, avec sa nouvelle sonde : dans le dépôt git de la solution, une fin de Codex passe la vérification, la suivante après un changement de `docs/decisions.md` seul laisse finir sans elle, et un fichier non suivi de `src/` qui lit l'horloge la relance et bloque sur HS010. Le build de la sonde n'écrit aucun fichier que git voit dans le périmètre : l'empreinte relue après la vérification est celle d'avant, et l'enregistrement a lieu dès la première fin. CI complète de `ci/pb-147` verte sur tous ses jobs (run 48662361629 : `build`, `demo`, `generated-workflow` et les neuf groupes du template), `main` poussé le 10/12/2026 après l'accord du mainteneur.

**Résultat observable**

Dans un arbre de travail git, le hook de fin de tour (`hook claude Stop`, `hook codex Stop`, `hook copilot agentStop`) ne relance pas la vérification complète quand rien de ce qu'elle lit n'a changé depuis qu'elle est passée sur la solution : l'agent finit aussitôt, avec `HardSlice: nothing that the check reads changed since it last passed.` pour Claude Code et Codex. Dès qu'un fichier lu change, ou que la dernière vérification a échoué, elle tourne comme avant.

**Constat**

Le mainteneur, sur Brenier Demo Location, 10/12/2026 : le hook de fin lance `CheckMode.Full` (build, tests unitaires, d'architecture et d'intégration sur PostgreSQL par Testcontainers, plusieurs minutes sur Brenier) à chaque fin de tour, même quand l'agent n'a touché que le front Angular (`web/`), la documentation, ou rien du tout (une question, une réponse). L'utilisateur attend des minutes à chaque tour une vérification dont le résultat ne peut pas avoir changé. La décision de PB-045 (`docs/performance/analyzers.md`) supposait une vérification de 20 s sur la fixture : sur une application réelle, avec ses tests d'intégration, elle dépasse de loin le budget de 60 s.

**Décision**

- Une empreinte de ce que la vérification lit, calculée avant elle : la version de l'outil, les fichiers de build des dossiers au-dessus de la solution (`Directory.Build.props`, `Directory.Build.targets`, `Directory.Build.rsp`, `Directory.Packages.props`, `Directory.Solution.props`, `Directory.Solution.targets`, `global.json`, `nuget.config` dans ses trois casses), les fichiers que git voit (`git ls-files --cached --others --exclude-standard -z`), par leur chemin et leur contenu, un fichier suivi supprimé compris, à la racine de la solution, dans `.config/`, `scripts/`, `.hardslice/` et, en entier, dans chaque dossier de premier niveau qui tient un projet du `.slnx` (pour Brenier : `src/`, `tests/`, `packages/`), et les marqueurs `TODO(hardslice):` que `check` cherche dans `src/` et `tests/`, même dans un fichier que git ignore. Tout le reste est hors du périmètre (pour Brenier : `web/`, `e2e/`, `docs/`, `deploy/`, `.github/`, `.claude/`).
- Ce que `check` lit d'autre a été relu : `RestoreState` et `AnalyzerVersion` lisent les fichiers de la racine, du `.slnx` et les `obj/project.assets.json` que le build réécrit, les tests d'architecture lisent `hardslice.json` (racine) et les sources de `tests/` (entrées de HS014). Les fiches `docs/rules/` ne sont lues par aucune étape : elles restent hors du périmètre.
- Conservatrice : hors d'un arbre de travail git, quand git échoue, quand le `.slnx` n'est pas du XML valide ou nomme un projet hors de la racine, quand git liste un dossier (sous-module) ou qu'un fichier ne se lit pas, pas d'empreinte, et la vérification tourne. Un projet à la racine met toute la solution dans le périmètre.
- L'enregistrement : un fichier `passed-<16 chiffres de l'empreinte de la racine>.txt` par solution, dans le dossier d'état du hook, à côté des comptes de `StopRetries`, commun aux trois CLI. Après une vérification qui passe, l'empreinte relue après elle, pour qu'un fichier écrit par le build hors du périmètre (le document OpenAPI que le build Debug de Brenier écrit dans `web/openapi/`) ne la change pas, mais seulement quand elle est celle lue avant : un fichier du périmètre changé pendant la vérification, par l'utilisateur ou un autre agent, n'a peut-être pas été vu, et rien n'est enregistré. Une vérification qui échoue retire l'enregistrement. Les relances de `StopRetries` ne changent pas.
- Les commandes git de l'empreinte passent par un `ProcessRunner` à elles, jamais par le lanceur des étapes : les tests qui simulent les étapes lisent un vrai dépôt git, et ceux d'avant, hors de git, ne voient aucune commande de plus.
- Le texte de `AGENTS.md` et de `.claude/CLAUDE.md` générés ne change pas : la vérification complète tourne toujours avant que l'agent rende la main sur un code qu'elle n'a pas vu passer.

**Périmètre**

- `src/HardSlice.Tool/PassedCheck.cs` (empreinte et enregistrement) et `AgentHook.BeforeHandingBack`, l'aide de `hook` de `Cli.Usage`.
- `tests/HardSlice.Tool.Tests/PassedCheckTests.cs`, sur une solution temporaire dans un vrai dépôt git.
- Une sonde du groupe `sample-hooks` de `scripts/test-template.sh`, dans le dépôt git de `probe_pre_commit_and_ci`.
- `docs/agent-loop.md`, `docs/agents/support.md`, `docs/performance/analyzers.md`, le README de `HardSlice.Tool` et la section `[Unreleased]` de `CHANGELOG.md`.

**Cas vérifiés**

- Une seconde fin sans changement ne lance pas la vérification et laisse finir l'agent avec le nouveau message, pour les trois CLI (Copilot CLI sans message).
- Un fichier d'un dossier de projet modifié ou ajouté, un fichier suivi supprimé, un fichier de la racine modifié ou ajouté, un script modifié, un marqueur dans un fichier que git ignore relancent la vérification.
- Un changement dans `web/`, `docs/` ou `e2e/` seul ne la relance pas.
- Une vérification qui échoue n'est jamais retenue : la fin suivante la relance, même revenue à l'état qui passait.
- Un fichier écrit par le build hors du périmètre garde l'enregistrement, un fichier du périmètre changé pendant la vérification l'empêche.
- Hors d'un dépôt git, la vérification tourne à chaque fin, et rien n'est enregistré.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-hooks
```

### PB-148 : Publier `0.3.0-preview.6`

Statut : fait le 11/12/2026. Commit de version `e742368`, CI et performance vertes sur lui (runs 48666711415 et 48666711566). Étiquette annotée `v0.3.0-preview.6` sur `e742368` après l'accord du mainteneur. Run de release 48669845506 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget`, `verify`), release GitHub en préversion avec la section du changelog, dont le seul lien relatif, vers « Upgrading a generated solution » de `docs/getting-started.md`, pointe sur le fichier à l'étiquette. Prévu, comme PB-146 : `Directory.Build.props` à `0.3.0-preview.6`, les lignes d'installation du README racine, de `docs/getting-started.md` et du README du paquet de templates, les liens des README des trois paquets à l'étiquette `v0.3.0-preview.6`, le paragraphe « Status and limitations » du README, l'exemple de version locale de `CONTRIBUTING.md`, et la section de `CHANGELOG.md` datée du 10/12/2026 avec son lien vers la release et sa mise à niveau depuis `0.3.0-preview.5`, dans un seul commit, sa CI verte. Puis l'étiquette annotée `v0.3.0-preview.6` sur ce commit, après l'accord du mainteneur (10/12/2026), l'approbation de l'environnement `nuget` par le mainteneur, `verify` vert et la release GitHub en préversion. Le paquet de templates ne change pas depuis `0.3.0-preview.5` : la préversion livre PB-147, qui vit dans l'outil. Brenier Demo Location se met ensuite à niveau sur les paquets publiés.

**Acceptation**

```text
scripts/verify-published.sh 0.3.0-preview.6 <dossier> --clean
```

### Arbitrage validé le 11/12/2026 : les frictions de Brenier Demo Location et la vitesse de la boucle, pour `0.3.0-preview.7`

Le journal de la démo Brenier Demo Location (`brenier-demo-location/docs/hardslice-frictions.md`, 70 entrées, sur `0.3.0-preview.4` et `0.3.0-preview.5`) a été relu le 11/12/2026 contre `0.3.0-preview.6`. Deux entrées sont fermées : la 1 (boîte d'envoi, PB-142 à PB-145) et la 70 (vérification de fin relancée sans changement, PB-147). Le mainteneur, le même jour : HardSlice n'a qu'un utilisateur pour l'instant, donc une seule préversion qui prend toute la série, et la vitesse de la boucle de vérification d'abord, sans perdre la pertinence des contrôles. Il a confié le découpage et les options à l'agent de cadrage, et lui a demandé de mettre la série en file.

34. **Une préversion pour Brenier (PB-149 à PB-166).**
    1. La vitesse, mesurée le 11/12/2026 sur un clone de Brenier (`0.3.0-preview.6`, 4 cœurs partagés, ce VPS) : build incrémental de la solution 3 à 12 s après l'édition d'un fichier `.cs`, dont environ 5 s pour le document OpenAPI que le build Debug de Brenier écrit en démarrant l'application, tests unitaires 6 s, tests d'architecture 9 s, tests d'intégration 240 s. La vérification complète d'une fin de tour qui a changé du C# dure donc plus de 4 min, aux neuf dixièmes dans les tests d'intégration. Ceux-ci démarrent environ 590 hôtes (`new AppFactory(...)` dans chaque test), et 379 tests ouvrent une session, chacune avec un hachage de mot de passe d'Identity.
       - Option A : garder la vérification complète à chaque fin de tour, et la rendre plus rapide (hôtes, conteneur, parallélisme).
       - Option B : A, plus une vérification de fin ciblée sur les modules que le tour a changés, la vérification complète restant la barrière du commit (hook pre-commit) et de la CI, et `dotnet hardslice check` restant complète.
       - Option C : ne lancer les tests d'intégration qu'au commit et en CI.
       - C retire à l'agent le verdict des tests d'intégration avant de rendre la main, ce que Brenier a montré utile à chaque lot. B garde ce verdict pour tout ce que le tour a pu toucher, et la vérification complète avant que le travail quitte la machine. Décision : B, en trois tickets, dans l'ordre : les tests d'intégration plus rapides (PB-149), la vérification de fin ciblée (PB-150), le build après édition plus court (PB-151). Un ticket ultérieur de la série ne rallonge jamais la vérification d'une solution générée sans le dire dans son statut, chiffres à l'appui.
    2. Les conventions de la solution. Cinq frictions viennent de ce que les templates d'élément supposent ce que la solution a changé : la route d'un module hors de `/api` (17 et 61, reproduite dans dix modules), les chemins de santé (5 et 22), la supervision sans dossier de `Shared` (15). Option A : des réglages dans `hardslice.json`, lus par les templates et les tests du template. Option B : des options de chaque template, à repasser à chaque appel. Décision : A pour le préfixe des routes et les dossiers de `Shared`, `hardslice.json` restant protégé et son format changé délibérément, avec son test. Les chemins de santé restent des constantes de `Shared/Http`, que les tests du template lisent au lieu d'un texte (PB-152).
    3. Les templates de slice. Les frictions qui reviennent le plus après la route : les tests d'une politique sans session (12 et 39, onze fois), les paramètres de route autres qu'un `{id:guid}` final (28, 29, 37, 45, 49 et 57, dix fois), les paramètres facultatifs (32, 40 et 67). Puis les formes de réponse qui manquent (25, 27, 31, 36, 38, 56), les fichiers (34, 35, 47, 64) et la lecture de ce que la session peut écrire (51, trois fois). Décision : chacune par une option des templates existants, sans nouveau template, PB-153 à PB-157.
    4. Les petites corrections de templates et de tests (3, 8, 16, 33, 52, 53, 63 et 69) vont dans PB-158. Le socle de l'API générée et de sa CI (2, 4, 6, 13, 19, 20) dans PB-159. La mise à niveau qui laisse le snapshot d'EF Core à fusionner (21) dans PB-160.
    5. Les commandes récurrentes. Trois éléments de la section 9 ou de Brenier y ont désormais un second cas réel : la trace durable de chaque cycle (Ghostline, puis Brenier 14 et 42), le cycle au démarrage seul (44) et l'ordre des cycles au démarrage (68). Décision : PB-161, dans `Shared/Messaging`, sans dépendance de runtime à HardSlice.
    6. Les points d'extension d'un module (23, 26, 46, 55, 59, 60) vont dans PB-162. Les consignes des skills et des fiches (7, 9, 10, 30, 41, 43, 44, 48, 50, 54, 58, 62, 65, 18) dans PB-163, dont la règle des tests d'un module générique qui ne vérifient que ce qu'ils déclarent eux-mêmes.
    7. Écarté : la 66 (une part de la démo qui relit ce qu'une autre vient d'écrire), propre au module de démonstration de Brenier, que PB-163 documente seulement comme suite de la 62. Le webhook signé (41) et le module Identity (7) restent des recettes de skill, sur un seul cas chacun, sans template.
    8. PB-164 revalide les paquets sur un clone de Brenier mis à niveau hors de son dépôt, mesure de nouveau la boucle, lit la CI de chaque `ci/<ticket>`, corrige le premier rouge, attend la sienne et pousse `main`. PB-165 prépare la version `0.3.0-preview.7` et s'arrête avant l'étiquette, qui attend l'accord du mainteneur. PB-166 est réservé à la mise à niveau de Brenier par son propre agent, hors de cette file.

### Critères communs à PB-149 à PB-165

- Ceux de l'incrément 4 : tout ticket qui modifie le template étend `scripts/test-template.sh` dans les deux variantes, le code généré compile sans diagnostic HS, seuls les tests `TODO(hardslice):` d'une slice générée échouent avant sa complétion, le contenu livré est en anglais sans tiret cadratin, et le `AGENTS.md` généré reste sous 150 lignes avec et sans l'exemple.
- La solution générée ne prend aucune dépendance de runtime à HardSlice.
- Ce que les paquets ont publié ne change que délibérément, avec un test : le format de `hardslice.json`, la liste des fichiers protégés, les options des templates, les textes des diagnostics et des fiches. Une option existante garde son sens. Ce qu'une solution existante doit changer passe par `dotnet hardslice upgrade` et est dit dans `CHANGELOG.md`.
- La vitesse : un ticket qui ajoute des tests générés ou des tests du template les garde courts, sans attente réelle (`FakeTimeProvider`), et un ticket qui allonge la vérification d'une solution générée le dit dans son statut avec la mesure.
- Une friction fermée a un test qui échouait avant la correction. Le statut du ticket nomme les entrées de `brenier-demo-location/docs/hardslice-frictions.md` qu'il ferme et le contournement que Brenier peut retirer.
- Série en file : chaque ticket lit d'abord la CI du `ci/<ticket>` précédent et la corrige si elle est rouge, dans un commit qui finit par ce ticket-là. Il vérifie en local `dotnet build --no-restore` et `dotnet test --no-build` des projets de tests qu'il touche, jamais les groupes de `scripts/test-template.sh` sauf pour reproduire un groupe que la CI a montré rouge, mesure une fois avant et une fois après quand il mesure, commite sur `main` en local avec son statut, messages en Conventional Commits qui finissent par le ticket, et pousse ses commits sur `ci/<ticket>` sans attendre sa CI. PB-164 lit la CI de chaque `ci/<ticket>` dans l'ordre, corrige le premier rouge, attend la sienne, qui tient toute la série, et pousse `main`. Règle changée le 11/12/2026 à partir de PB-154, à la demande du mainteneur : les groupes locaux prenaient environ une heure par ticket sur le VPS, contre vingt minutes pour les neuf en parallèle sur `ci/`, et le groupe `upgrade`, rouge sur `ci/pb-150` et `ci/pb-151`, n'a été vu qu'à PB-152. PB-164 l'écrit dans `AGENTS.md` et `CONTRIBUTING.md`.
- Aucun ticket ne modifie le dépôt de Brenier Demo Location, ni ceux de Ghostline et d'Ottawa vs Gatineau. Les mesures et les rejeux se font sur un clone hors de son dossier, une session pouvant y travailler en même temps.

### PB-149 : Raccourcir les tests d'intégration d'une solution générée

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-149` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 1. Premier de la série, à la demande du mainteneur. La vérification d'une solution générée raccourcit : sur la solution de mesure (25 modules de 10 slices, 615 cas), ses tests d'intégration prennent 32,7 s de CPU au lieu de 306,7 s et 40,0 s au lieu de 442,6 s de durée murale, 77 hôtes démarrés au lieu de 599. Sur le clone de Brenier mis à niveau par `dotnet hardslice upgrade` vers les paquets locaux (722 cas), 302,2 s de CPU au lieu de 610,5 s et 219,1 s au lieu de 474,8 s, 293 hôtes au lieu de 692, et 225,9 s de CPU avec la consigne du hachage (une itération de `PasswordHasherOptions` dans `AppFactory`). Médianes de mesures en alternance sur une machine chargée, détail dans `docs/performance/integration-tests.md`, que `scripts/measure-integration-tests.sh` refait. `new AppFactory(database)` sans rien changer emprunte un hôte que `PostgresDatabase` prête à une seule fabrique à la fois (`AppFactoryHosts`) : une fabrique qui change l'hôte, une base isolée et une instance dérivée gardent le leur. `HoldBeforeCommit` et `PublishOutboxAsync` lisent l'instance servie, qu'une requête prend de l'en-tête de son client : `AppFactoryTests` le prouve avec 16 fabriques sur 4 fils, une requête attardée et une retenue inutilisée à chaque libération. `AppFactory` coupe le rechargement des fichiers de configuration, dont l'observateur gardait une instance inotify par hôte vivant : le premier passage des groupes sur cette machine a échoué sur la limite de 128, et `Watches_no_configuration_file_of_its_hosts` échouait avant le correctif. La table des sondes de l'outbox, que `AppFactoryTests` crée désormais en même temps que `OutboxPublisherTests` sur la base partagée, se crée une fois à la fois (`OutboxProbeTable`) : deux `CREATE TABLE IF NOT EXISTS` simultanés se heurtaient dans le catalogue de PostgreSQL (`blank-items` l'a montré), et `Creates_the_table_of_the_probes_from_tests_that_create_it_at_once` échouait 5 fois sur 5 sans le verrou. Mesurés et non retenus : `ValidateOnBuild` (308,2 s contre 310,7 s de CPU sans lui, sous le bruit), le conteneur réutilisé (2,3 à 2,8 s à gagner), le parallélisme (le défaut, un fil par cœur, est le plus rapide), la migration du modèle (déjà une fois par passage). Consigne du hachage dans `AppFactory` et `add-module`, ligne de `AGENTS.md` sur l'hôte prêté sans ligne de plus. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1687 tests), `scripts/test-template.sh --only sample,blank,sample-items,blank-items` vert (`blank-items` relancé seul après le correctif de la table des sondes), avec la sonde de `probe_integration_isolation` qui vérifie le prêt de l'hôte d'une fabrique libérée à la suivante dans les deux variantes. Brenier : `dotnet hardslice upgrade` laisse un conflit dans `AppFactory.cs`, son dossier de fichiers par instance, à supprimer seulement par une instance qui avait son propre hôte (CHANGELOG, PB-166). Ses 127 bases isolées et 78 instances dérivées gardent leur hôte et sont le gisement suivant.

**Résultat observable**

Les tests d'intégration d'une solution générée, ceux du template comme ceux que les templates d'élément ajoutent, tournent nettement plus vite à nombre de tests égal, sans qu'un test perde ce qu'il vérifie. Sur la solution de mesure de ce ticket, leur durée baisse d'au moins moitié, chiffres avant et après dans `docs/performance/`.

**Constat**

- Mesure du 11/12/2026 sur un clone de Brenier : 240 s de tests d'intégration sur 4 min de vérification complète. Environ 590 `new AppFactory(...)` par passage (464 sur la base partagée, 120 sur une base isolée) : chaque test construit et démarre un hôte ASP.NET Core complet (conteneur validé à la construction, `ValidateOnBuild`, services hébergés retirés un à un, journal de chacun), puis le jette.
- Le rapport xUnit du même clone : 722 cas, dont plus de la moitié entre 3 et 5 s chacun sous le parallélisme des 4 cœurs, même pour un seul appel HTTP, ce qui désigne le démarrage de l'hôte plutôt que le travail du test.
- 379 tests ouvrent une session (`SignInMemberAsync` de Brenier), chacune avec un hachage PBKDF2 d'Identity au coût de production. Ce coût est propre à Brenier, mais rien ne dit à une solution générée de baisser dans `AppFactory` ce qui est volontairement lent en production.
- Un conteneur PostgreSQL par passage (`PostgresDatabase`), démarré puis migré à chaque vérification.

**Périmètre**

- Mesurer d'abord, sur une solution générée grossie à la taille de Brenier (modules, slices et tests générés par les templates d'élément, par un script de `scripts/`), et sur le clone de Brenier mis à niveau vers les paquets locaux, hors de son dossier : durée de chaque étape, durée de chaque test, part du démarrage de l'hôte.
- Puis réduire, dans l'ordre de ce que la mesure montre. Pistes à chiffrer : un hôte partagé par configuration pour les tests qui n'en changent rien (`AppFactory` réutilisée par une fixture, `PublishOutboxAsync` et `HoldBeforeCommit` restant limités à ce que le test a écrit ou demandé), le coût de construction de l'hôte (`ValidateOnBuild` une fois par passage plutôt qu'à chaque instance, si la mesure le justifie), un conteneur réutilisé d'une vérification à l'autre en local (`WithReuse` de Testcontainers, jamais en CI), la migration du modèle faite une fois, le parallélisme de xUnit réglé sur les cœurs. Les tests générés par les templates d'élément suivent la forme retenue.
- La consigne d'`AppFactory` et de `add-module` : ce qu'une solution rend lent en production pour sa sécurité (hachage de mot de passe, dérivation de clé) se règle plus bas dans l'environnement `IntegrationTests`, jamais dans le code de production.
- `docs/performance/` : le rapport de la mesure, avant et après, et le script qui la refait.

**Cas vérifiés**

- Les tests du template, avec et sans l'exemple, passent avec la forme retenue, et un test qui change l'hôte (`WithWebHostBuilder`, `KeepHostedService`, `KeepRateLimits`) garde son hôte à lui.
- `PublishOutboxAsync` ne publie jamais le message d'un autre test, `HoldBeforeCommit` ne retient jamais la commande d'un autre test, même avec un hôte partagé : un test le prouve en parallèle.
- Un conteneur réutilisé en local repart d'une base propre à chaque vérification. La CI n'en réutilise aucun.
- La durée des tests d'intégration de la solution de mesure, avant et après, est dans le rapport.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-items,blank-items
le rapport de docs/performance/ et son script
```

### PB-150 : Ne lancer en fin de tour que les tests que le tour a pu toucher, la vérification complète restant au commit et en CI

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-150` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 1, option B. La vérification d'une solution générée ne s'allonge pas : la fin de tour qui n'a changé que des dossiers de module lance moins de tests d'intégration, et le reste ne change pas. L'enregistrement de PB-147 (`PassedCheck`, version 2) garde, après l'empreinte de la dernière vérification complète passée, chacune de ses lignes, qui disent les fichiers changés depuis. Quand chacun est dans un dossier de module (`src/<App>/Features/<Module>/`, `src/<App>.Domain/<Module>/`, `tests/<App>.Tests/Features/<Module>/`, `tests/<App>.Tests/Domain/<Module>/`, `tests/<App>.IntegrationTests/Features/<Module>/`), `AgentHook` lance `CheckMode.Targeted` : build, tests unitaires et d'architecture en entier, puis les tests d'intégration des modules changés, de leurs lecteurs directs et hors de `Features`, par `--filter-query` de xUnit v3 (`/*/(<App>.IntegrationTests.Features.X)|(<App>.IntegrationTests.Features.X.*)|(!<App>.IntegrationTests.Features.*)/*/*`, essayé sur la solution générée) et `--ignore-exit-code 8` pour un module sans test d'intégration, et dit `HardSlice: targeted check passed for module X. The full check runs before the commit.` Un lecteur est un module dont un fichier C# nomme l'espace de noms du contrat ou du domaine (`Features.X`, `Domain.X`, ou `X.Type` depuis un espace voisin), ou tous les modules quand un `global using` le nomme (`ModuleScope`). Les lecteurs des lecteurs ne sont pas pris : mesurée sur Brenier, la fermeture transitive prenait les 17 modules depuis 14 d'entre eux, `DemoData` lisant tous les autres, alors que les lecteurs directs en prennent de 1 à 8, sauf `Team`, que les 17 lisent. Tout autre fichier, ou aucune vérification complète passée, lance la vérification complète. Une vérification ciblée qui passe n'est jamais enregistrée (la fin suivante sans changement la relance, et ne saute que sur l'empreinte d'une vérification complète passée), et une qui échoue garde l'enregistrement de la vérification complète. `check`, les scripts, le hook pre-commit et la CI restent complets. Mesure sur un clone de Brenier (`0.3.0-preview.6`, 732 cas, CPU utilisateur et système de `dotnet test` des tests d'intégration seuls, une fois chacun, machine chargée) : la suite complète 655,1 s, la portée d'un changement de `Rentals` (avec `Dashboard` et `Reminders`, 204 cas) 144,5 s, celle de `Customers` (7 modules, 346 cas) 281,4 s, soit 22 % et 43 % de la suite. `TargetedCheckTests` (23 cas) couvre les cas vérifiés du ticket, dont la vérification restée complète hors de git par `PassedCheckTests`. `AGENTS.md`, `.claude/CLAUDE.md` et `.github/copilot-instructions.md` générés disent la différence sans ligne de plus, l'aide de `hook`, le README de l'outil, `docs/agent-loop.md`, `docs/agents/support.md` et `CHANGELOG.md` aussi. Les fichiers protégés ne changent pas de liste. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1710 tests), `scripts/test-template.sh --only sample-hooks` vert, avec la sonde de `probe_pre_commit_and_ci` : un test qui échoue dans l'espace de noms d'un autre module, écrit dans le dossier de test de `Bookings`, ne tourne pas en fin de tour, le hook pre-commit refuse le commit sur la vérification complète, et le même test hors de `Features` fait échouer la vérification ciblée. Restent ouverts : la vérification complète lancée par `dotnet hardslice check` ou le hook pre-commit n'est pas enregistrée, donc la portée grossit jusqu'à la prochaine vérification complète d'une fin de tour, et la fin sans changement après une vérification ciblée la relance, comme le ticket le demande. Aucune entrée de `hardslice-frictions.md` n'est citée par le ticket.

**Résultat observable**

Quand un tour n'a changé que les fichiers d'un ou de quelques modules (`src/<App>/Features/<Module>/`, `src/<App>.Domain/<Module>/`, leurs dossiers de tests), le hook de fin de tour construit la solution, lance les tests unitaires et d'architecture en entier, et les tests d'intégration de ces modules, de ceux qui lisent leur contrat, et ceux qui ne sont rangés sous aucun module. Il le dit à l'agent (« HardSlice: targeted check passed for modules X, Y. The full check runs before the commit. »). Tout autre changement (`Shared/`, `Program.cs`, migrations, fichiers de build, `hardslice.json`, tests hors d'un dossier de module) lance la vérification complète, comme aujourd'hui. Le hook pre-commit, la CI et `dotnet hardslice check` restent complets.

**Constat**

Arbitrage 34, point 1. PB-147 évite la vérification quand rien de ce qu'elle lit n'a changé. Dès qu'un fichier C# d'un module change, elle relance les 240 s de tests d'intégration de tous les modules.

**Périmètre**

- `AgentHook` et `CheckCommand` : un mode ciblé, réservé au hook de fin de tour, à partir de l'empreinte de PB-147 (les fichiers changés depuis la dernière vérification complète passée) et de la carte des modules (`SliceMap`, ou les dossiers `Features/<Module>`). Les modules qui lisent le contrat d'un module changé sont trouvés par leurs `using` du contrat, ou par la référence de type si la mesure le permet en peu de temps.
- Le filtre des tests d'intégration par espace de noms (`Features.<Module>`), et les tests hors de `Features` toujours lancés.
- Le hook pre-commit et la CI générée restent complets. `AGENTS.md` et `.claude/CLAUDE.md` générés disent la différence en une ligne. Les fichiers protégés ne changent pas de liste.
- `docs/agent-loop.md`, `docs/agents/support.md` et la section `[Unreleased]` de `CHANGELOG.md`.

**Cas vérifiés**

- Un changement dans un module lance ses tests d'intégration et ceux des modules qui lisent son contrat, pas les autres.
- Un changement dans `Shared/`, `Program.cs`, une migration, un fichier de build, `hardslice.json` ou un test hors d'un dossier de module lance la vérification complète.
- Une vérification ciblée qui passe n'est jamais retenue comme vérification complète passée : le commit relance la vérification complète, et la fin de tour suivante sans changement ne la saute que si une vérification complète est passée sur la même empreinte.
- Hors d'un dépôt git, la vérification reste complète.
- Le hook pre-commit refuse un commit dont la vérification complète échoue, même après une vérification ciblée verte.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-hooks
```

### PB-151 : Raccourcir le build qui suit chaque édition

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-151` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 1. La vérification d'une solution générée ne s'allonge pas : le build après édition raccourcit quand la solution écrit un document au build, et ne change pas sinon. `check --build` passe `-p:HardSliceCheck=build` (`CheckCommand.BuildModeProperty`), sous laquelle le `Directory.Build.targets` du template coupe `OpenApiGenerateDocumentsOnBuild`, et qu'une cible de l'application lit de même (`Condition="'$(HardSliceCheck)' != 'build'"`), ce que disent `docs/getting-started.md`, le README de l'outil et `docs/deploying.md` généré. La vérification complète, la CI et l'image construisent tout et écrivent le document. Mesure du 11/12/2026, médianes de cinq builds en alternance après l'édition d'une slice, avec la commande de `check --build` : 3,05 s au lieu de 4,39 s sur la solution de mesure de PB-149 qui écrit son document au build, 4,58 s au lieu de 7,08 s sur un clone de Brenier au commit `5f356e5` (17 modules), hors de son dossier. Construire seulement les projets touchés et leurs dépendants est mesuré et non retenu : après l'édition d'une slice, ils sont toute la solution moins le Domain qu'ils référencent, et après celle d'un test d'intégration, son seul projet prend 3,44 s au lieu de 3,48 s, la compilation du projet édité faisant la quasi-totalité du build (`docs/performance/analyzers.md`, section « Build après édition », renvoyée par le rapport de PB-149). L'environnement `ApiDocument` (`Shared/Http/ApiDocumentEnvironment.cs`) : `Program.cs` crée son builder avec `ApiDocumentEnvironment.Options(args)`, qui le donne quand le processus est `GetDocument.Insider`, comme ASP.NET Core le documente, et appelle `builder.LeaveOutWhatTheApiDocumentDoesNotNeed()`, qui construit alors le conteneur sans `IStartupValidator`, sans service hébergé autre que `GenericWebHostService`, qui mappe les points de terminaison, et sans les filtres de `AddSingletonBuiltAtStart`, quel que soit l'ordre des lignes de `Program.cs`. `ApiDocumentEnvironmentTests` (2 cas, sans base) : une option validée au démarrage sans valeur, un service hébergé et un singleton bâti au démarrage qui lisent la base, l'application décrit tous ses points de terminaison sans avertissement ni erreur, et échouait sans le correctif. Le même montage dans un autre environnement échoue au démarrage. `CheckCommandTests` vérifie la propriété en `--build` et son absence en vérification complète. La sonde `probe_api_document_at_build` du groupe `sample-hooks` ajoute `Microsoft.Extensions.ApiDescription.Server` à Demo comme `docs/deploying.md` le dit, avec l'option et le service hébergé de Brenier : `check.sh --build` après une édition n'écrit aucun document, le build de la vérification complète l'écrit sans erreur. Rejoué à la main sur la solution de mesure : sans `LeaveOutWhatTheApiDocumentDoesNotNeed`, le build échoue sur `OptionsValidationException`. Les erreurs d'une édition et les marqueurs `TODO(hardslice):` arrivent comme avant (`probe_check_modes`, inchangée). `AGENTS.md` généré nomme l'environnement et la propriété sans ligne de plus. `CHANGELOG.md` dit la mise à niveau : `Directory.Build.targets` réécrit, `Program.cs`, `BuiltAtStartServiceCollectionExtensions.cs` et `docs/deploying.md` fusionnés en trois voies, les quatre exécutions enregistrées de la démo add-feature fusionnant `Program.cs` sans conflit. Ferme les entrées 11 et 24 de `hardslice-frictions.md` : Brenier peut retirer la valeur par défaut de `Email:Mode` dans `appsettings.json` qui ne servait qu'au build (24), et l'erreur de Data Protection au build disparaît sans rien changer (11), une fois mis à niveau (PB-166). `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1713 tests), `scripts/test-template.sh --only sample-hooks,sample,blank` vert, la sonde comprise.

**Résultat observable**

Le hook qui suit l'édition d'un fichier `.cs` (`check --build`) rend son verdict plus vite, et une solution qui génère un document au build (OpenAPI, client) ne démarre plus son application à chaque édition. L'application reconnaît qu'elle est démarrée pour écrire un document, et ne valide alors ni sa configuration ni sa base.

**Constat**

- Mesure du 11/12/2026 sur un clone de Brenier : 5 à 12 s de build après une édition, dont environ 5 s pour `Microsoft.Extensions.ApiDescription.Server`, qui démarre l'application pour écrire `web/openapi/brenier.json`.
- Brenier 11 : la génération du document au build démarre l'application sans base, et Data Protection écrit une erreur. Brenier 24 : une section validée au démarrage sans valeur par défaut fait échouer le build.

**Périmètre**

- `check --build` passe une propriété MSBuild documentée (`HardSliceCheck=build`) que le template et une solution peuvent lire, et le template de l'API saute avec elle les cibles qui n'apportent rien au verdict d'une édition, dont la génération d'un document au build. La vérification complète et la CI construisent tout.
- Un environnement dédié, reconnu par l'application générée, pour l'écriture d'un document au build (`Shared/Http`), où elle saute la validation au démarrage et les services d'infrastructure. Le template de l'API ne génère pas de document au build par défaut : `docs/deploying.md` ou la skill qui en parle montre comment l'ajouter avec ces deux protections.
- Mesurer le reste du build après édition sur la solution de mesure de PB-149 : construire seulement les projets touchés et ceux qui en dépendent, si la mesure le justifie et que le verdict des analyseurs reste celui de la solution entière.
- `docs/performance/analyzers.md` et le rapport de PB-149 suivent.

**Cas vérifiés**

- Après l'édition d'un fichier `.cs`, une solution qui génère un document au build ne démarre pas l'application. La vérification complète l'écrit toujours.
- L'application démarrée pour écrire son document, sans base ni secret, n'échoue pas et n'écrit aucune erreur.
- Les erreurs d'une édition et les marqueurs `TODO(hardslice):` restants arrivent à l'agent comme avant.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-hooks,sample,blank
```

### PB-152 : Lire le préfixe des routes et les dossiers de `Shared` dans `hardslice.json`

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-152` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 2. `hardslice.json` accepte `"routes": { "prefix": "/api" }`, facultatif : le format garde sa version 1, comme pour `systemCommand`, `afterCommitHandler` et `externalEffect` avant lui, un fichier sans la clé gardant son sens (HS900 muet, `Accepts_hardslice_json_with_or_without_the_prefix_of_the_routes`). Les analyseurs acceptent la clé (HS900 la signalait comme inconnue avant), les tests d'architecture refusent un préfixe qui n'est ni vide ni fait de mots en minuscules précédés d'une barre (`/api`, `/api/v1`), et le template écrit `"prefix": ""` et `Monitoring` dans les dossiers autorisés de `Shared`, décrit dans `HS017.md` et dans la ligne de `Shared/Http` d'`AGENTS.md`, sans ligne de plus (le dossier reste vide, et le contrôle des chemins cités par `AGENTS.md` refuserait une ligne de carte vers lui). `Directory.Build.targets`, protégé, lit le préfixe dans `hardslice.json` à l'évaluation (`HardSliceRoutePrefix`, une lecture du fichier et une expression régulière), que `hardslice-module` lie comme `RootNamespace` et met devant la route du module, avec ou sans `--route`. Il avertit quand `--route` répète le préfixe, en donnant la route qui le suit, refuse un préfixe invalide, et sans préfixe sa sortie est celle d'avant. `dotnet hardslice upgrade` ne réécrit plus `hardslice.json` : il ajoute les clés du template qui lui manquent, à leur place, garde chaque valeur de la solution, sauf `version`, et liste celles qui diffèrent du template (`SettingsMerge`, `UpgradeCommandTests`, dont un test qui échouait avant, la réécriture effaçant les valeurs de la solution). La liste des dossiers de `Shared` garde chacun de ceux de la solution et reçoit, après eux, ceux du template qui lui manquent : gardée telle quelle, celle d'une solution d'un template plus ancien refusait par HS017 les fichiers de `Shared/Http` que la mise à niveau ajoute, ce que le groupe `upgrade` a montré sur `Legacy`. Un fichier illisible est réécrit comme avant. Les tests du template lisaient déjà les chemins de santé dans `ApiHealthCheckServiceCollectionExtensions` depuis PB-142 : rien à corriger, la sonde le garde. `blank-items` tourne désormais entier avec `routes.prefix` à `/api` et les chemins de santé sous `/api/health`, comme Brenier : le module `Rooms` répond sous `/api/rooms`, et tous les tests que génèrent `hardslice-command`, `hardslice-query`, `hardslice-event` et les autres, comme ceux du template, passent dessus. `probe_route_prefix` y vérifie l'avertissement et le refus. `sample-items` reste sans préfixe, sa sortie inchangée. `upgrade` compare `hardslice.json` mis à niveau à celui du template, les dossiers de `Shared` de la solution en tête, et `probe_outbox_upgrade` l'attend fusionné. La vérification d'une solution générée ne s'allonge pas : la propriété s'évalue une fois par projet, et 200 évaluations dans un même projet ne se distinguent pas d'aucune (médianes de six mesures alternées, 640 ms contre 571 ms pour tout `dotnet msbuild`, sous le bruit de la machine chargée), soit moins d'une demi-milliseconde par projet. Aucun test généré de plus. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1729 tests), `scripts/test-template.sh --only sample-items,blank-items,upgrade` vert, `upgrade` relancé seul deux fois : après le correctif de la liste des dossiers de `Shared`, puis après celui de `probe_outbox_upgrade`, qui attendait le snapshot seul à résoudre alors que la mise à niveau depuis `0.3.0-preview.4` liste aussi, avec son diff, `.github/copilot-instructions.md` que PB-150 a changé (rouge depuis PB-150, que le groupe `upgrade` de PB-150 n'a pas fait tourner, corrigé ici dans la sonde). Brenier : ferme les entrées 15, 17 et 61, et le chemin de santé des 5 et 22. Contournements à retirer : `--route api/<route>`, un mainteneur posant `"routes": { "prefix": "/api" }` (les modules existants gardent leur `Route`), et `Shared/Http/Monitoring.cs`, à déplacer dans `Shared/Monitoring/`, que la mise à niveau ajoute aux dossiers autorisés. Reste propre à Brenier dans la 22 : son `/api/health` lit la base, alors que le test du template attend 200 sans base, le contrat du template, donc son test réécrit reste.

**Résultat observable**

`hardslice.json` accepte un préfixe des routes (`"routes": { "prefix": "/api" }`), que `hardslice-module` met devant la route qu'il écrit, et un dossier `Monitoring` parmi les dossiers autorisés de `Shared` par défaut. Un module généré dans Brenier écrit `Route = "/api/fleet"` sans option. Sans préfixe, rien ne change. Les tests du template et ceux que `dotnet hardslice upgrade` ajoute lisent les chemins de santé dans les constantes de `Shared/Http`, jamais dans un texte : une solution qui les déplace ne change qu'une constante.

**Constat**

Brenier 17 et 61, reproduites dans dix modules : `Route = "/fleet"` écrit alors que l'application sert tout sous `/api`, un module régénéré avec `--route api/demo`. Brenier 22 : `OutboxHealthCheckTests`, ajouté par la mise à niveau, attend `GET /health` sans base, alors que Brenier sert `/api/health` qui lit la base. Brenier 15 : la supervision rangée dans `Shared/Http` faute de dossier.

**Périmètre**

- Le format de `hardslice.json` (version, schéma, `HardSliceConfiguration` de l'outil et des tests d'architecture) : `routes.prefix`, et `Monitoring` dans les dossiers autorisés par défaut. Changement délibéré, avec son test.
- `hardslice-module` lit le préfixe dans `hardslice.json` de la solution (comme les templates lisent déjà le nom de l'application), et avertit quand `--route` le répète. `--route` garde son sens.
- Les tests du template qui appellent un chemin de santé passent par `ApiHealthCheckServiceCollectionExtensions.HealthPath` et `OutboxHealthPath`.
- `dotnet hardslice upgrade` apporte la nouvelle clé sans changer une valeur que la solution a posée.

**Cas vérifiés**

- Avec le préfixe, `hardslice-module` écrit la route préfixée, et les tests générés par `hardslice-command` et `hardslice-query` sous ce module passent. Sans le préfixe, la sortie est celle d'aujourd'hui.
- Un `hardslice.json` sans la nouvelle clé reste valide (HS900 muet).
- Une solution qui change `HealthPath` garde ses tests verts.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items,upgrade
```

### PB-153 : Tester une politique avec une session, et poser la politique sur le groupe d'un module

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-153` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 3. `AppFactory.AuthorizedClients` devient `Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>>` : l'entrée reçoit l'instance, une `AppFactory` ou une instance dérivée par `WithWebHostBuilder` (d'où `WebApplicationFactory<Program>` plutôt que `AppFactory`, comme le proposait Brenier), et crée un client qui peut ouvrir une session. `AuthorizedBy(client => ...)` garde la forme d'une entrée qui ne fait que régler le client, une clé en en-tête, et `await app.CreateAuthorizedClientAsync(policy)` remplace `app.CreateAuthorizedClient(policy)`, avec le même message quand l'entrée manque. La déclaration du dictionnaire passe sur trois lignes : une solution qui l'avait rempli reçoit un conflit à la mise à niveau, sa propre entrée gardée entre les marqueurs, et `Upgrade_signals_the_synchronous_entries_of_AuthorizedClients_by_a_conflict` le prouve par `git merge-file`, une `AppFactory` vide prenant la nouvelle déclaration sans conflit. `hardslice-module --require <politique>` chaîne `.RequireAuthorization(Policy)` sur le groupe et écrit `<Module>Module.Policy.cs`, qui tient la constante `Policy` de la même classe, devenue `partial`. La marque est ce fichier, que `hardslice-command` et `hardslice-query` trouvent par son nom dans `HardSliceSliceFiles`, déjà évalué pour `hardslice-condition` : `dotnet new` ne lit que des propriétés MSBuild, qui ne peuvent pas lire le contenu de chaque contrat sans boucle, d'où le nom plutôt qu'une ligne du contrat, et aucun fichier protégé ne change. Une slice générée dans ce module sans `--require` n'écrit aucune politique, et ses tests envoient le client `await app.CreateAuthorizedClientAsync(<Module>Module.Policy)`, avec le test du 401, la sortie disant d'où vient la politique. Avec `--require` en plus, le client de la slice l'emporte, et la sortie dit qu'il doit satisfaire les deux. `--require` des trois templates lit comme une constante des noms PascalCase joints par des points (`Policies.Admin`, ou le nom complet), écrite telle quelle avec le `using` de `Shared/Http`, et comme un texte tout le reste. Un texte de cette forme, tel `Admin.Read`, change donc de sens, ce que dit `CHANGELOG.md`. Après chaque test du 401, un marqueur `TODO(hardslice):` demande le test du 403 quand la politique refuse certains clients qu'elle authentifie, un membre par son rôle, et sinon d'être retiré : le template ne peut pas savoir si la politique a plusieurs rôles. Sans `--require`, le contrat du module et les slices d'un module sans ce fichier sont ceux d'avant. `add-slice`, `add-module`, `AGENTS.md` (sans ligne de plus), `docs/item-templates.md` et `CHANGELOG.md` le disent. La vérification d'une solution générée ne s'allonge que d'un cas par slice d'un module protégé, le test du 401 que Brenier écrivait à la main : une requête refusée par le middleware sur l'hôte prêté. Sur la solution d'essai, les quatre cas du 401 seuls prennent 4,8 à 8,5 s de CPU par passage, autant que deux cas du 400 (5,0 à 10,4 s), le démarrage du passage dominant, donc sous le bruit de la machine chargée. Tests : `TemplatePackageTests` (la politique du module, la constante dans les trois templates, le contrat et son fichier, le conflit de la mise à niveau), dont `Item_templates_write_a_policy_given_by_its_constant_as_is` et `Slice_item_templates_send_the_client_of_the_policy_of_the_group_of_their_module`, qui échouaient avant. `scripts/test-template.sh` : `probe_protected_endpoints` génère sa requête avec la constante `ProbeKeyAuthentication.Policy` et son entrée par `AuthorizedBy`, et la nouvelle `probe_module_policy`, dans `sample-items` et `blank-items`, génère un module avec `--require ProbeSessions.Admin`, une politique qui demande un rôle d'une session à cookie écrite dans `Shared/Http`, puis une commande, une commande sans paramètres et une requête calculée sans `--require`. Leurs tests du 401 passent, ceux qui envoient le client échouent sur le message d'`AppFactory`, puis, avec une entrée asynchrone qui ouvre la session, sur leurs seuls tests `TODO(hardslice):` sans être réécrits, et la complétion de référence passe, avec le test du 403 d'une session d'un autre rôle à la place du marqueur. `remove_policy_marker`, dans `scripts/item-completion.sh`, retire le marqueur dans les complétions de référence. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (939 tests) et sur les classes de `HardSlice.Tool.Tests` qui lisent les scripts, `probe_module_policy` passée seule sur une solution générée dans les deux variantes. Les groupes `sample-items` et `blank-items` sont vérifiés par la CI de `ci/pb-153`, à la demande du mainteneur du 11/12/2026 (plus aucun groupe en local dans la série), la CI de `ci/pb-152` lue verte avant de pousser. Ferme les entrées 12 et 39 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : `MemberSessions.SignInMemberAsync` devient l'entrée asynchrone de `AuthorizedClients` pour `Policies.Admin` et ses autres politiques, ses modules `Team`, `Emails` et `Scheduling` reçoivent `<Module>Module.Policy.cs` et un contrat `partial` pour que leurs slices suivantes écrivent leurs tests avec la session, et `--require Policies.Admin` remplace la constante posée à la main. Les tests du 403 par rôle restent à la solution, comme le ticket le prévoit.

**Résultat observable**

`AppFactory.AuthorizedClients` prend une fabrique asynchrone (`Func<AppFactory, Task<HttpClient>>`), qui peut créer un membre, ouvrir une session à cookie et lire le jeton antiforgery, en plus d'un en-tête. `hardslice-module --require <Politique>` pose la politique sur le groupe du module, et les slices générées sous ce module écrivent leurs tests avec le client de cette politique, plus un test du 401 sans client. `--require` accepte une constante (`Policies.Admin`) autant qu'un texte.

**Constat**

Brenier 12 et 39 : les tests générés appellent `app.CreateClient()` sans session, ou `CreateAuthorizedClient("Admin")`, fondé sur un `Action<HttpClient>` synchrone qui convient à une clé d'API, pas à une session à cookie. Onze modules ont vu leurs tests réécrits avec `SignInMemberAsync`. L'endpoint écrit la politique en texte.

**Périmètre**

- `AppFactory` : le dictionnaire asynchrone, son commentaire d'en-tête, la conversion de l'entrée synchrone existante (une solution qui en a gardera la sienne, par `dotnet hardslice upgrade` qui la signale).
- `hardslice-module --require`, la politique sur le groupe, et une marque dans le contrat du module que les templates de slice lisent pour leurs tests.
- `hardslice-command` et `hardslice-query` : `--require` qui accepte une constante, le client de la politique du groupe, le test du 401. Un test du 403 reste à écrire par la solution, signalé par un `TODO(hardslice):` quand la politique a plusieurs rôles.
- `add-slice`, `add-module` et `docs/item-templates.md`.

**Cas vérifiés**

- Une entrée asynchrone qui ouvre une session à cookie fait passer les tests générés d'une slice d'un module protégé, sans les réécrire.
- Une politique donnée par sa constante compile et passe HS015.
- Sans `--require`, la sortie est celle d'aujourd'hui.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-154 : Lire depuis la route chaque paramètre que la route nomme, pour toute méthode et tout type

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-154` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 3. Dans `hardslice-command`, chaque paramètre que `--route` nomme entre accolades est un champ de la commande lu depuis la route, quelle que soit la méthode : un champ de `--parameters` du même nom, la casse ignorée, ou sinon un champ typé par sa contrainte (`Guid` pour `guid`, `int`, `long`, `bool`, `decimal` ou `double` pour les leurs, `string` sinon), placé avant les autres. Avec un champ de corps, l'endpoint lit la route et la commande, envoie `command with { Id = id }`, et le champ de route porte `[property: JsonIgnore]` : une valeur du corps est ignorée et le schéma OpenAPI du corps ne le montre plus (vérifié sur `/openapi/v1.json` d'une solution générée : `ChangeRoleCommand` n'a que `role`). Sans champ de corps, l'endpoint construit la commande depuis la route et ne lit aucun corps, et la commande n'a pas de test du 400, ses règles restant testées par le validateur. Les tests d'intégration mettent la valeur de chaque champ dans la route par `RouteOf(command)`, échappée, au format invariant (`yyyy-MM-dd` pour un `DateOnly`, `HH:mm:ss` pour un `TimeOnly`, `O` pour un `DateTimeOffset`), et le test du 400 envoie des valeurs valides dans la route et ne nomme que les clés du corps. Un `string` de route reçoit un commentaire : sa liaison prend tout texte, donc le validateur tient les règles de son format. `DELETE` accepte une liste dont chaque champ est nommé par sa route, et le refus d'une liste en `DELETE` devient celui d'un champ que la route ne nomme pas, avec un nouveau message, code 105. Le refus d'une route qui nomme `{id}` en `DELETE` disparaît : la route donne ses champs à la commande. `--parameters id` sans paramètre de route, `none` et les routes sans paramètre gardent leur code généré, que les tests existants de `TemplatePackageTests` vérifient inchangés. Dans `hardslice-query`, `--parameters` avec le résultat par défaut lit un DTO par les clés que la route nomme : `QueryName(string? Code) : IQuery<Dto?>`, l'endpoint de la forme d'un résumé (`[AsParameters]`, `Results<Ok<Dto>, NotFound>`), un handler qui projette avec un marqueur `TODO(hardslice):` à la place du `Where` des clés et de leur index unique, les clés traitées comme les filtres de route de PB-104 (validateur, tests unitaires, test d'une valeur refusée, marqué tant que le format d'un `string` n'a pas de règle), et un test du 404 sur une base à part. Une clé que la route ne nomme pas est refusée (code 105), et le message du refus de `--parameters` avec `--result many` le dit. `add-slice`, `docs/item-templates.md` et `CHANGELOG.md`, avec le `git grep` des endpoints écrits à la main, le disent. La vérification d'une solution générée ne s'allonge pas : une commande dont tous les champs viennent de la route perd son test du 400, et seul le test du 404 d'une requête par clé crée une base à part, comme celui d'une commande `--not-found`. Tests : `TemplatePackageTests`, dont `Command_item_template_reads_from_its_route_each_field_that_its_route_names` (sept cas : les trois du ticket, `--parameters id` avec `{id:guid}/invitation/resend`, des champs nommés par la route dans une autre casse et avec une contrainte, des paramètres de route hors de la liste typés par leur contrainte, `int`, `bool` et `string`, et une liste sans paramètre de route, la forme d'aujourd'hui), `Command_item_template_puts_each_field_of_its_route_in_the_route_of_its_tests` et `Query_item_template_reads_a_dto_by_the_keys_that_its_route_names`, qui échouaient tous avant (9 cas sur 9). `scripts/test-template.sh` : `probe_slice_routes`, dans `sample-items` et `blank-items`, génère les trois commandes du ticket et une requête par `codes/{code}`, vérifie leurs lignes, attend l'échec de leurs seuls tests `TODO(hardslice):`, puis les complète (`complete_route_command`, dont le handler rend ce que la route lui a donné, et `complete_key_query`, qui lit l'agrégat par son identifiant écrit en texte et refuse `not-a-guid`) et leurs tests passent. Les deux refus y remplacent celui d'une route qui nommait `{id}` en `DELETE`, et `probe_command_fields` et `probe_query_template` lisent les nouveaux messages. Le sondage ajoute quatre générations d'environ 2 s de CPU chacune par variante au cycle de vérification qu'il avait déjà, sans nouveau cycle. Rejoué hors du script sur une solution générée, avec aussi une route de `DateOnly`, `TimeOnly` et `string`, une réponse `none` et un `PATCH` avec `--not-found` : les trois commandes et la requête du sondage se génèrent, compilent sans avertissement, échouent sur leurs seuls cinq tests `TODO(hardslice):`, puis passent après la complétion (16 tests), et les refus sortent en 105 avec le message attendu. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (948 tests) et sur les classes de `HardSlice.Tool.Tests` qui lisent les scripts (205 tests). Les groupes `sample-items` et `blank-items` sont vérifiés par la CI de `ci/pb-154`, à la demande du mainteneur du 11/12/2026, la CI de `ci/pb-153` lue verte avant de pousser. Ferme les entrées 28, 29, 37, 45, 49 et 57 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : les endpoints réécrits à la main avec `JsonIgnore` et `with`, les commandes construites depuis la route dans un `DELETE`, le `--result summary` détourné pour lire un agrégat par une clé texte, et les tests du 400 envoyés par `IMediator` faute de route liée. Les slices déjà générées gardent leur code : la mise à niveau ne touche pas les slices.

**Résultat observable**

Dans `hardslice-command` et `hardslice-query`, un paramètre de `--parameters` que `--route` nomme entre accolades (`{id:guid}`, `{key}`, `{code}`, plusieurs) est lu depuis la route, ignoré du JSON (`[property: JsonIgnore]` et `command with { ... }` dans l'endpoint) et absent du document OpenAPI du corps, pour `POST`, `PUT`, `PATCH` et `DELETE`. Une commande dont tous les champs viennent de la route ne lit aucun corps, et son test du 400 ne porte que sur le corps (aucun quand il n'y en a pas, ses règles testées par le validateur). `hardslice-query --route "{code}" --parameters Code:string` lit un DTO par une clé texte et répond 404.

**Constat**

Brenier 28, 29, 37, 45, 49 et 57, reproduites dans quatre modules : `/{id:guid}` ajouté après la route même quand elle le nomme, la commande liée au corps, `DELETE` refusé avec un paramètre de route (code 105), aucune requête par une clé texte sauf en détournant `--result summary`. Les requêtes filtrées savent déjà lire un filtre de la route (PB-104).

**Périmètre**

- Les deux templates, leurs refus (le refus de `DELETE` avec une liste devient celui d'un champ de corps en `DELETE`), leurs tests générés, la ligne de route des tests d'intégration.
- `add-slice` et `docs/item-templates.md`.

**Cas vérifiés**

- `PUT {id:guid}/role` avec `Role:string` : `Id` de la route, `Role` du corps, le test du 400 nomme `role`.
- `DELETE {id:guid}/contacts/{contactId:guid}` : généré sans corps et ses tests passent.
- `PUT templates/{key}` avec `Key:string,Subject:string,Body:string` : `Key` de la route, règle de format au validateur.
- `GET {code}` d'une requête : 200, 404 et le 400 d'un code mal formé.
- Les formes d'aujourd'hui (`--parameters id` avec `DELETE`, route sans paramètre) ne changent pas.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-155 : Générer un paramètre facultatif et une liste paginée

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-155` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 3. Dans `--parameters` de `hardslice-command` et de `hardslice-query`, un type suivi de `?` rend facultatif son champ ou son filtre de query string, tel que `--parameters Name:string,Address:string?,ContactId:Guid?` : nullable comme les autres, sans règle de présence, hors des champs manquants du test unitaire et du test du 400, avec un test unitaire de la requête sans lui. Un `Guid` facultatif refuse `Guid.Empty` quand il est donné, `NotEqual(Guid.Empty).When(command => command.ContactId is not null, ApplyConditionTo.CurrentValidator)`, avec son test unitaire, et un commentaire du validateur place sous le même `When` les autres règles d'un champ facultatif. Le marqueur du handler d'une requête filtrée n'applique un filtre facultatif que s'il est donné. Une commande ou une requête sans champ requis dans son corps ou sa query string n'a plus de test du 400, ni une commande système son test d'une commande invalide, et un validateur dont aucun champ n'a de règle n'est pas écrit. Un champ que la route nomme n'est jamais absent : son `?` est ignoré. Un type suivi de `??` reste refusé (code 105). `hardslice-query --result page` lit une page des agrégats que ses filtres sélectionnent, avec leur total : `<Nom>Page(Items, Total, Page, PageSize)`, `Page` un `int` facultatif de la query string ajouté après les filtres, la première page par défaut, `PageSize` une constante du handler (20), un `CountAsync` puis un ordre qui finit par l'identifier, `Skip` et `Take`, et un validateur qui refuse une page sous 1 ou au-delà de `int.MaxValue / PageSize`. `--parameters` y est facultatif, ses filtres lus, liés et testés comme ceux de `--result filtered`, et `--aggregate` requis. Un filtre nommé `Page` est refusé avec `--result page` (code 105, nouveau message). Ses tests d'intégration stockent une page plus un agrégat sur une base à part, lisent la première page, la suivante et une page après la fin, vide, avec le total, puis la première page d'une requête sans `page`. Le choix `page` s'ajoute à `--result`, et les slices générées sans `?` ni `page` gardent leur code, que les tests existants de `TemplatePackageTests` vérifient inchangés. `add-slice`, l'`AGENTS.md` généré (même nombre de lignes), `docs/item-templates.md` et `CHANGELOG.md` le disent. Vitesse : une slice paginée ajoute deux tests d'intégration, dont un sur une base à part qui stocke 21 agrégats (de 0,07 à 0,6 s mesurés sur une solution générée), et un champ facultatif deux tests unitaires du validateur, de l'ordre de la milliseconde. Un champ facultatif enlève sinon des tests du 400. Tests : `TemplatePackageTests`, dont `Command_item_template_writes_an_optional_field_without_rule_of_presence`, `Query_item_template_writes_an_optional_filter_without_rule_of_presence` et `Query_item_template_reads_a_page_of_the_selected_aggregates_with_their_total`, qui échouaient tous avant. `scripts/test-template.sh` : `probe_slice_routes`, dans `sample-items` et `blank-items`, appelle `generate_optional_parameters`, qui vérifie les refus de `string??`, d'un filtre `Page` et d'une page sans agrégat, puis génère une commande à champs facultatifs, une requête filtrée avec un filtre facultatif et une requête paginée, vérifie leurs lignes et l'absence de règle de présence, attend l'échec de leurs seuls tests `TODO(hardslice):`, puis `complete_optional_parameters` les complète et leurs tests passent. Le sondage ajoute trois générations et trois refus d'environ 2 s de CPU chacun par variante au cycle de vérification qu'il avait déjà, sans nouveau cycle. Rejoué hors du script sur une solution générée, avec aussi une commande dont tous les champs sont facultatifs, une commande système et une page dont un filtre vient de la route : tout compile sans avertissement, seuls les tests `TODO(hardslice):` échouent, et après complétion `check.sh` passe. Les fonctions du sondage, rejouées seules sur une solution générée, passent en 1 min 53 s, dont deux checks complets. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (951 tests) et sur les classes de `HardSlice.Tool.Tests` qui lisent les scripts (96 tests). La CI de `ci/pb-154` était rouge sur `sample-items` et `blank-items` : `generate_query` n'attendait pas les tests unitaires du validateur d'une requête lue par une clé de route, corrigé par un commit à part (PB-154), et repassé par la CI de `ci/pb-155`, qui vérifie ces groupes, à la demande du mainteneur du 11/12/2026. Ferme les entrées 32, 40 et 67 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : les validateurs et les tests réécrits à la main pour un champ ou un filtre facultatif (règle `NotEmpty` retirée, clé du 400 enlevée, `When` ajouté), et les listes paginées réécrites depuis `--result filtered`. Les slices déjà générées gardent leur code : la mise à niveau ne touche pas les slices.

**Résultat observable**

`--parameters Address:string?` génère un champ facultatif : pas de `NotEmpty()`, ses autres règles seulement quand il est présent (`When(..., ApplyConditionTo.CurrentValidator)`), absent de la liste des champs manquants du test du 400, et un test qui l'omet. Pour un filtre de requête, il n'est lu que s'il est donné. `hardslice-query --result page` rend un DTO de page (`Items`, `Total`, `Page`, `PageSize`), la taille de page en constante du gestionnaire, `Page` facultatif, l'ordre stable, et ses tests (première page, page suivante, total, filtre facultatif absent).

**Constat**

Brenier 32, 40 et 67 : chaque champ et chaque filtre obligatoire, validateurs et tests réécrits à la main dans cinq slices, une liste paginée réécrite depuis `--result filtered` deux fois.

**Périmètre**

- La grammaire de `--parameters` (le suffixe `?` sur chaque type admis), les deux templates, leurs validateurs et leurs tests.
- `--result page` de `hardslice-query`, refusé sans agrégat.
- `add-slice` et `docs/item-templates.md`.

**Cas vérifiés**

- Une commande à champs facultatifs : le test du 400 ne nomme que les obligatoires, la commande sans les facultatifs passe.
- Un `Guid?` facultatif absent passe, un `Guid.Empty` donné est refusé.
- Une liste paginée : total juste, deuxième page, page au-delà de la fin vide, filtre absent.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-156 : Donner à une commande les réponses qui manquent, et un agrégat à une seule ligne

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-156` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 3. `hardslice-command --response accepted` répond 202 quoi que rende la commande : la commande rend un `bool` que seuls ses tests lisent, l'endpoint `Task<Accepted>` renvoie `TypedResults.Accepted((string?)null)`, sans corps, et un second test d'intégration, `Answers_202_when_its_handler_returns_false`, envoie sous un marqueur `TODO(hardslice):` une commande que le handler rend `false`. Refusée sans endpoint (`--endpoint none`, `--every`, `--daily-at`, code 105, nouveau message). `--response <Type>` accepte un type du contrat du module, reconnu à son fichier `Features/<Module>/<Type>.cs` : la slice ne le redéclare pas, et un `TODO(hardslice):` au-dessus de l'endpoint demande d'en faire l'effet HTTP après le commit, tel qu'un cookie de session par `TypedResults.SignIn`, chaque résultat déclaré dans la signature (HS015). En attendant, l'endpoint répond 200 avec le type en JSON, ce qu'attend son test. HS005 lisait déjà un tel type comme un DTO de la slice : `Reads_a_type_of_the_contract_of_the_module_like_a_DTO_of_the_slice` le fixe, valeurs admises et entité signalée, sans changement de l'analyseur. Le message du refus d'un `--response` invalide cite `accepted` et les types du contrat. `hardslice-aggregate --singleton` donne à l'agrégat un identifiant constant, `<Agrégat>.SingletonId`, tiré par le générateur `guid` de `dotnet new` dans `<Agrégat>.Singleton.cs`, une factory `Create()` qui le donne, un identifiant sans `New()`, un test unitaire de la constante et, dans `<Agrégat>ConfigurationTests`, `Stores_one_<Agrégat>_when_two_first_saves_meet` : deux contextes enregistrent chacun une première ligne en même temps sur une base à part, la clé primaire refuse exactement l'un des deux (23505, répondu 409 par `TransactionBehavior`), et la table garde une ligne. `hardslice-query` et `hardslice-command` reconnaissent le singleton à ce fichier, par `HardSliceDomainFiles` comme le marqueur de politique de PB-153. `hardslice-query --aggregate <Singleton>` lit sans identifiant dans la route, rend `<Dto>(bool Saved)` et les valeurs par défaut d'un `Default` statique tant que la ligne manque, jamais 404, et son test d'intégration, sur une base à part, lit les valeurs par défaut, stocke la ligne puis la relit. Une liste, une page, un résumé ou des clés du singleton sont refusés (code 105). `hardslice-command` prend une nouvelle option `--aggregate <Singleton>` : `--parameters none` par défaut ou une liste de champs, `--response none` répondu 204 quoi que rende le handler (`Task<NoContent>`), un marqueur de handler qui charge la ligne par `SingletonId` ou la crée par `Create()`, et des tests d'intégration sur une base à part. `--aggregate` d'un agrégat qui n'est pas un singleton et `--parameters id` sur un singleton sont refusés (code 105). Les commandes générées sans ces options gardent leur code, que les tests existants de `TemplatePackageTests` vérifient, et les décomptes qu'ils figent ont été relevés délibérément pour les nouvelles branches. `add-slice`, `add-aggregate`, `docs/item-templates.md` et `CHANGELOG.md` le disent, l'`AGENTS.md` généré est inchangé. Tests : `TemplatePackageTests`, dont `Command_item_template_answers_202_whatever_its_handler_returns_with_response_accepted`, `Command_item_template_returns_a_type_of_the_contract_of_the_module_and_leaves_its_endpoint_to_write` et `Aggregate_item_template_makes_a_singleton_that_queries_and_commands_read_and_change_without_identifier`, qui échouaient avant. `scripts/test-template.sh` : `probe_command_responses`, appelée par `sample-items` et `blank-items`, génère un module `Settings`, son singleton `CompanySettings` et sa migration, vérifie cinq refus (code 105), génère la requête du singleton, une commande sans paramètre et une à champ sur lui, une commande `--response accepted` et une `--response SettingsSession`, vérifie leurs lignes, attend l'échec de leurs seuls tests `TODO(hardslice):`, le test des deux premiers enregistrements et celui des valeurs par défaut passant déjà, puis les complète (le handler `accepted` rend `false` à une autre adresse, toujours 202) et `check.sh` passe. Rejoué hors du script sur une solution générée sans exemple, avec aussi `--response accepted` lisant sa route, `--parameters none --response accepted` et deux commandes système, l'une sur le singleton, l'autre `--response NewSession` : tout compile sans diagnostic HardSlice hors HS004 attendu des commandes système que rien n'envoie, seuls les tests `TODO(hardslice):` échouent. Les fonctions du sondage, rejouées seules sur cette solution, passent en 2 min 26 s, dont deux checks complets. Vitesse : le sondage ajoute un cycle de vérification par variante (une génération d'agrégat, cinq de slices, cinq refus et deux checks), environ 2 min 30 par variante sur le VPS chargé, moins sur un runner. Dans une solution générée, un singleton ajoute deux tests d'intégration et un test unitaire, et chaque slice sur lui ou `accepted` un ou deux tests d'intégration, ceux du singleton sur une base à part : le module du sondage fait passer les tests d'intégration de 71 en 11,2 s à 82 en 18,0 s, mesurés sur la machine chargée. Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (955 tests) et sur `PublishPackagesTests` et `ProtectedCommandTests` de `HardSlice.Tool.Tests` (35 tests). Les groupes `sample-items` et `blank-items` n'ont pas été lancés en local, selon la règle de la série du 11/12/2026 (aucun `test-template.sh` local hors reproduction d'un groupe rouge) qui prime sur la description de la tâche : la CI de `ci/pb-156` les passe. La CI de `ci/pb-155` était verte. Ferme les entrées 25, 27, 31 et 36 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : l'endpoint de `ForgotPassword` réécrit en `Task<Accepted>` (25), le type de réponse et l'enregistrement de `ChangePassword` réécrits pour `NewSession` (27, l'endpoint qui écrit le cookie reste à la main, au marqueur près), la requête des réglages générée en `--result computed` puis réécrite, l'identifiant `CompanySettings.TheCompany` qui devient `SingletonId` dans `CompanySettings.Singleton.cs`, et les endpoints `Task<NoContent>` réécrits des commandes des réglages, dont `RemoveCompanyLogo` sans paramètre (31, 36).

**Résultat observable**

- `hardslice-command --response accepted` : l'endpoint répond toujours 202, le gestionnaire rend `bool` pour ses tests, et le test généré vérifie le 202 dans les deux cas.
- `hardslice-command --response <Type>` accepte un type du contrat du module autre qu'un DTO de la slice, et laisse l'endpoint à écrire derrière un `TODO(hardslice):` qui dit de transformer la réponse en effet HTTP après la validation (la consigne de PB-163 sur le cookie de session).
- `hardslice-aggregate --singleton` : un identifiant constant, une fabrique sans `New()`, la clé primaire qui refuse une deuxième ligne, le test des deux premiers enregistrements simultanés. `hardslice-query --aggregate <Singleton>` lit sans identifiant de route et rend la valeur par défaut quand la ligne manque. `hardslice-command` sur un singleton accepte `--parameters none` et répond 204.

**Constat**

Brenier 25 (mot de passe oublié, toujours 202), 27 (trois commandes qui ouvrent une session), 31 et 36 (réglages de l'entreprise, une ligne pour toute l'application) : endpoints, gestionnaires et tests réécrits à la main.

**Périmètre**

- Les trois templates, leurs refus, leurs tests générés. HS005 admet la réponse d'un type du contrat, comme aujourd'hui un DTO.
- `add-slice`, `add-aggregate` et `docs/item-templates.md`.

**Cas vérifiés**

- `--response accepted` : 202 que le gestionnaire rende vrai ou faux.
- `--response NewSession` : la slice compile et seul son `TODO(hardslice):` reste.
- Un singleton : lecture sans ligne (valeurs par défaut), premier enregistrement, deux premiers enregistrements simultanés (un 409 au plus, jamais deux lignes), une commande sans paramètre en 204.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items
```

### PB-157 : Donner à une requête les formes qui manquent, fichiers compris

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-157` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 3. `hardslice-query --result file` sert un fichier par l'identifiant de son agrégat : `<Query>(Guid Id)` rend `<Dto>(string Tag, string ContentType, Stream Content)?`, l'endpoint `Results<FileStreamHttpResult, NotFound>` écrit `TypedResults.Stream` avec l'étiquette en `ETag` et `Cache-Control: no-cache`, répond 304 à un `If-None-Match` qui la porte, et `.Produces(200, typeof(Stream), "application/octet-stream")` donne le type de contenu au document OpenAPI (sans `typeof(Stream)`, le document n'écrivait aucun contenu pour la 200, ce que le test généré a montré). Le handler projette l'étiquette, le type et les octets sous un marqueur `TODO(hardslice):`. `--result stream` rend `FileStreamDto(FileName, ContentType, WriteAsync)`, nouveau type de `Shared/Messaging` du template, que l'endpoint exécute après le pipeline par `TypedResults.Stream` : les lignes se lisent `AsNoTracking()` une à une par `AsAsyncEnumerable()`, dans la portée de la requête, `--parameters` facultatif (filtres de la route ou de la chaîne de requête, validateur), `--dto` refusé. HS006 examinait déjà la fonction comme le reste du handler, sans changement de l'analyseur : `Examines_the_function_that_writes_a_streamed_file` le fixe (lecture suivie signalée, `AsNoTracking()` admis), et la fiche d'HS006 gagne la section « A file written as it is read ». `--result computed --not-found` rend `<Dto>?`, répondu 404, avec ou sans filtres, et `--method POST` lie la requête de `--result computed` au corps JSON, avec son validateur, sans transaction, `--parameters` requis et sans paramètre de route. `--can <politique>` (nom ou constante, comme `--require`) ajoute `bool Can<Politique>` au DTO ou à la page, laissé à `false` par le handler et rempli par l'endpoint avec `IAuthorizationService` lié par `[FromServices]` : sans lui, une application qui n'enregistre pas l'autorisation faisait inférer un corps au service et échouer tous les endpoints au démarrage, ce que le premier essai a montré. Une liste, un fichier ou un flux le refusent. `--aggregate <Module>.<Agrégat>` lit l'agrégat d'un autre module (`using <App>.Domain.<Module>`, nouveau jeton `OwnerOfAggregate`). `hardslice-command` accepte le type `file` dans `--parameters`, seul champ de la commande (`Logo:file`, ou `Logo:file?`) : `byte[]?` dans la commande, `IFormFile?` dans l'endpoint, lu jusqu'à un octet au-delà de `MaxFileBytes` (1 Mio) du validateur, qui refuse au-delà, `.DisableAntiforgery()`, tests en `MultipartFormDataContent` (200, 400 au-delà de la limite, 400 sans fichier, un formulaire d'au moins une partie, ASP.NET Core refusant un `multipart/form-data` vide) et test unitaire de la limite. Un fichier à côté d'un autre champ ou d'un paramètre de route, ou sans endpoint, est refusé (code 105). Les slices générées sans ces options gardent leur code, et les décomptes que figent les tests existants de `TemplatePackageTests` ont été relevés délibérément pour les nouvelles branches. `add-slice`, `docs/item-templates.md`, `CHANGELOG.md` (dont la mise à niveau : `dotnet hardslice upgrade` ajoute `FileStreamDto.cs`) et l'`AGENTS.md` généré le disent, sans ligne de plus. Tests : `TemplatePackageTests`, dont `Query_item_template_serves_a_file_under_its_tag_and_streams_a_file_written_after_its_pipeline`, `Query_item_template_computes_a_dto_by_POST_or_404_tells_what_the_client_may_do_and_reads_the_aggregate_of_another_module` et `Command_item_template_receives_a_file_in_multipart_form_data_up_to_the_limit_of_its_validator`, qui échouaient avant (symboles absents). `scripts/test-template.sh` : `probe_query_shapes`, appelée par `sample-items` et `blank-items`, génère les modules `Gallery`, son agrégat `Photo` et sa migration, et `Desk`, vérifie dix refus (code 105), génère un fichier, deux flux (l'un filtré par la route et la chaîne de requête), un calcul en `POST --not-found`, une lecture et une page `--can ProbeSessions.Admin` (politique de `write_probe_session_scheme` et son client dans `AppFactory`), une commande `Content:file` et `Desk/GetDeskPhoto` de `Gallery.Photo`, attend l'échec de leurs seuls tests `TODO(hardslice):` (le 304 restant à compléter, le 404, le type de contenu d'OpenAPI et les 400 du fichier passant déjà), puis les complète et `check.sh` passe. Rejouée seule sur une solution générée sans exemple : verte en 2 min 26 s, dont deux checks complets. Hors du script, `--result computed --not-found` sans filtres, `--can` d'un nom sur un calcul, `--require` sur un fichier, un flux, un `POST` avec `--can` et une commande `Logo:file?`, et un résumé `--can` compilent sans avertissement ni diagnostic HardSlice. Vitesse : le sondage ajoute un cycle de vérification par variante (sept générations de requêtes, une de commande, dix refus, deux checks), environ 2 min 30 par variante sur le VPS chargé. Dans une solution générée, un fichier ajoute quatre tests d'intégration, un flux deux et ceux de ses filtres, `--can` un, et la commande d'un fichier un de plus qu'une autre commande : les huit slices du sondage font passer les tests d'intégration de 71 en 13,9 s à 95 en 18,9 s, mesurés sur la machine chargée. Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (959 tests) et sur `RuleSheetsTests`, `PublishPackagesTests` et `ReadmeTests` de `HardSlice.Tool.Tests` (9 tests). Les groupes `sample-items` et `blank-items` n'ont pas été lancés en local, selon la règle de la série du 11/12/2026 qui prime sur la description de la tâche, seule la sonde l'a été : la CI de `ci/pb-157` les passe. La CI de `ci/pb-156` était verte. Ferme les entrées 8, 34, 35, 38, 47, 51, 56 et 64 de `hardslice-frictions.md`, pour ce que le ticket en demande. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : les `using` corrigés à la main des tranches de `Auth` (8), l'endpoint de `ChangeCompanyLogo` réécrit pour `IFormFile` (34), `GetCompanyLogo` et les fichiers servis réécrits en `Results<FileStreamHttpResult, ...>` (35, 47), `PreviewEmailTemplate` écrite en commande (38), `CanWrite` et `CanOperate` remplis à la main (51), la requête calculée rendue nullable à la main (56) et le DTO à fonction d'écriture de l'export (64). Restent ouverts : le 403 d'une politique choisie à l'exécution (47), le 304 décidé sans lire le contenu, que Brenier obtient en passant l'étiquette connue à la requête (35, 47), la requête calculée qui rend un fichier plutôt qu'un DTO (`--file` de la 56), et les filtres libres d'un export lus comme un dictionnaire (64).

**Résultat observable**

- `hardslice-query --result computed` accepte `--not-found` (réponse nullable, 404) et `--method POST` (requête liée au corps, sans transaction, avec son validateur).
- `hardslice-query --result file` : un DTO `(Tag, ContentType, Content)` en flux, l'endpoint avec `ETag`, `If-None-Match`, 304, `Cache-Control`, la ligne `.Produces` du type de contenu, et ses tests. `--result stream` : un DTO `FileStreamDto(FileName, ContentType, WriteAsync)` de `Shared/Messaging`, écrit par l'endpoint en `PushStreamHttpResult` après le pipeline, que HS006 admet, et un test qui lit les octets et les en-têtes.
- Un type `file` dans `--parameters` de `hardslice-command` (`File:file`) : `byte[]?` dans la commande, `IFormFile?` lu jusqu'à une limite dans l'endpoint, `multipart/form-data`, la règle de taille au validateur, des tests en `MultipartFormDataContent`.
- `hardslice-query --can <Politique>` : un booléen `Can<Politique>` dans le DTO, rempli par l'endpoint avec `IAuthorizationService`, et son test (vrai pour un client de la politique, faux pour un autre).
- `hardslice-query --aggregate <Module>.<Agrégat>` lit l'agrégat d'un autre module.

**Constat**

Brenier 34, 35, 47, 56 et 64 (logo envoyé et servi, photos, PDF, export CSV en flux), 38 (aperçu d'un modèle d'e-mail en `POST`), 51 (« ce que la session peut écrire », trois modules), 8 (`using` faux pour l'agrégat d'un autre module).

**Périmètre**

- Les deux templates, leurs refus et leurs tests générés, `Shared/Messaging` pour `FileStreamDto`, HS006 et sa fiche.
- `add-slice` et `docs/item-templates.md`.

**Cas vérifiés**

- Un fichier servi : 200 avec `ETag`, 304 sur `If-None-Match`, 404, et le document OpenAPI qui donne le type de contenu.
- Un export en flux : en-têtes, octets, et aucune ligne lue avant que l'endpoint écrive.
- Un fichier reçu : 200, 400 au-delà de la limite, 400 sans fichier.
- `--can` : vrai et faux selon le client.
- `--aggregate Team.TeamMember` depuis le module `Auth` compile.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items,sample-rules,blank-rules
```

### PB-158 : Corriger les templates et les tests qui ont dû être réécrits

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-158` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 4. Jeton de concurrence : l'option retenue est le renommage en `RowVersion`, propriété d'ombre sur `xmin`, dans `hardslice-aggregate`, l'exemple `Booking`, `HoldBeforeCommitTests`, `OutboxProbes`, `add-aggregate`, `add-slice` et l'`AGENTS.md` généré. Renommer une propriété d'ombre sur la même colonne ne demande aucune migration : `dotnet ef migrations has-pending-model-changes` n'en voit aucune sur l'exemple, dont les migrations gardent `Version` dans leur instantané. Une solution existante garde `Version`, qui marche toujours, et peut renommer ses deux lignes sans migration, ce que `CHANGELOG.md` dit avec son `git grep`. Le test du jeton dit, quand l'agrégat déclare lui-même `RowVersion`, de le renommer d'après son sens métier, comme `Revision`. Le test de mapping d'un agrégat, généré et celui de `Booking`, vérifie aussi que le modèle mappe chaque propriété publique de l'agrégat (propriétés, propriétés complexes, navigations), hors de sa liste `NotStored`, qui tient déjà `DomainEvents`, avec un message qui dit de nommer la propriété ou de la lister. `hardslice-value-object --stored` génère un constructeur privé pour EF Core, une fabrique `Of(...)` qui rogne chaque `string`, lit un `string?` blanc comme absent et vérifie les règles, et un test de plus du rognage quand un champ est un `string` : les tests construisent par `Of`. Les prédicats publics de format restent à écrire selon le domaine : `add-aggregate` et `docs/item-templates.md` disent de les déclarer et de les appeler depuis `Of`. Les tests unitaires d'un validateur de `hardslice-command` et `hardslice-query` passent par `TestValidateAsync` (méthode `ValidateAsync` du fichier), et un commentaire dit où va le faux d'un service reçu par le constructeur. `hardslice-condition` ne nomme plus `Guid` par défaut : ses tests construisent les cycles par `RecurringCommandCycles.Of(app, (<Commande>Command command) => command)`, nouvelle méthode de `RecurringCommandCycles.cs` dont le compilateur infère la réponse depuis la déclaration de la commande, un gabarit ne pouvant lire le contenu d'un fichier. `--response` garde sa forme explicite, et `--never-holds-back` génère une condition qui rend toujours `null` et des tests sans celui du cycle retenu. Les tests d'architecture ignorent les types générés par le compilateur et les paramètres génériques, comme type de l'application et comme type utilisé : `ApplicationTests` reproduit le cas du `string.Join` à dix arguments, qui échouait par `NullReferenceException` avant le correctif. Tests qui échouaient avant : `Aggregates_get_a_test_that_every_public_property_is_mapped_and_a_token_named_RowVersion`, `Value_object_item_template_generates_a_private_constructor_and_a_factory_method_Of_with_stored`, `Condition_item_template_reads_the_response_of_the_command_and_leaves_out_the_held_cycle_of_a_condition_that_never_holds_back` et les assertions de `TestValidateAsync` de `TemplatePackageTests`, `ApplicationTests` et `RecurringCommandCyclesTests` du template. `scripts/test-template.sh` : la sonde du jeton ajoute à l'agrégat une propriété sans setter et attend l'échec du seul test des propriétés mappées, la sonde des objets valeur génère `--stored` et compile ses tests, la sonde des conditions génère l'une avec `--response id`, l'autre sur une commande à DTO sans `--response`, et une troisième `--never-holds-back`, sans check de plus. Vitesse : aucun check de plus dans le script. Dans une solution générée, un test d'intégration de plus par agrégat, qui lit le modèle sans écrire en base, et un test d'architecture : avec l'exemple, `MyApp.ArchitectureTests` passe 103 tests en 4,1 s et `MyApp.IntegrationTests` 121 en 15,1 s sur le VPS chargé, et les tests de validateur, devenus asynchrones, gardent leur nombre. Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert sur `HardSlice.Analyzers.Tests` (962 tests), `HardSlice.Tool.Tests` (470) et les projets de tests du template (113, 103 et 121). Groupes vérifiés par la CI de `ci/pb-158`, non lancés en local. La CI de `ci/pb-157` était verte. Ferme les entrées 3, 16, 33, 52, 53, 63 et 69 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : le tableau à la place du `string.Join` de `SecurityHeaders.Directives` (3), son test maison des propriétés mappées de `TaskRun`, remplacé par celui du gabarit (16), la réécriture à la main de `CompanyDetails`, que `--stored` génère (33), `TestValidateAsync` écrit à la main (52), le type de réponse corrigé à la main dans les tests de ses conditions (63, 69). `Revision` peut rester le nom métier de Brenier : son jeton passe en `RowVersion` sans migration (53). Reste ouvert : les prédicats de format, propres au domaine, que le gabarit ne peut pas écrire (33).

**Résultat observable**

- `hardslice-condition` lit le type de réponse de la commande dans son fichier (`ISystemCommand<T>`), `--response` restant pour le forcer, et ne génère le test « retient un cycle » que pour une condition qui retient.
- Le test de configuration généré d'un agrégat vérifie que chaque propriété publique est mappée, et `add-aggregate` le dit.
- Le jeton de concurrence prend un nom qu'un domaine n'emploie pas (`RowVersion` ou un nom d'ombre réservé), avec la mise à niveau des solutions existantes sans migration de données, ou un diagnostic clair quand l'agrégat déclare déjà une propriété de ce nom. L'option retenue est dite dans le statut.
- `hardslice-value-object --stored` : constructeur privé pour EF Core, fabrique `Of(...)` qui nettoie et vérifie, prédicats publics des règles de format, tests sur la fabrique.
- Un validateur qui reçoit un service : le test généré passe par `TestValidateAsync` avec un faux du service à compléter.
- Les tests d'architecture ignorent les types générés par le compilateur partout où ils lisent une référence (`InlineArray` de `params ReadOnlySpan`), cas reproduit.

**Constat**

Brenier 63 et 69 (deux conditions qui ne compilaient pas), 16 (migration sans trois colonnes, sans test rouge), 53 (`Version` métier en conflit avec la propriété fantôme), 33 (objet valeur rangé dans sa ligne), 52 (`AsyncValidatorInvokedSynchronouslyException` sur chaque cas), 3 (`NullReferenceException` d'un test d'architecture sur un `string.Join` à dix arguments).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-items,blank-items,sample,blank
```

### PB-159 : Compléter le socle de l'API générée et de sa CI

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-159` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 4. `dotnet hardslice check` lance, après les tests d'architecture et avant les tests d'intégration, tout autre projet du `.slnx` dont le nom finit par `Tests`, dans l'ordre du `.slnx`, la vérification ciblée de fin de tour comprise : un projet d'aide aux tests qui ne finit pas ainsi n'est pas lancé (`CheckCommandTests`, deux cas qui échouaient avant). Forme retenue pour les chemins ignorés par la CI : une clé optionnelle `"ci": { "pathsIgnore": ["docs/**"] }` de `hardslice.json`, au format gardé en version 1, que les analyseurs acceptent et que les tests d'architecture valident (chemins relatifs, ni absolus, ni au-dessus de la racine, ni magie de git). Pas de `paths-ignore` sous `on`, que GitHub ne peut lire que dans le fichier protégé et qui laisserait une pull request attendre un contrôle requis jamais lancé : le job `check` tourne toujours, lit les fichiers changés (`git diff` du commit de fusion contre son premier parent pour une pull request, de `github.event.before` pour un push, avec `fetch-depth: 0` sur un push), et saute `setup-dotnet` et le check quand chacun correspond à un motif, en le disant (`::notice::`). Sans commit précédent lisible (premier push d'une branche, push forcé), sans `ci.pathsIgnore` ou avec un `hardslice.json` illisible, le check tourne. `dotnet hardslice upgrade` ajoute la clé et garde désormais la liste de la solution pour toute liste autre que les dossiers de `Shared` : un chemin retiré par un mainteneur ne revient pas. `scripts/generated-workflow.sh run` lit `id`, `if` de la forme `steps.<id>.outputs.<nom> ==` ou `!=` une valeur, et `GITHUB_OUTPUT`. `.github/dependabot.yml` généré, fichier de l'application fusionné à la mise à niveau : NuGet et actions une fois par semaine, groupés, sans version majeure, ni `HardSlice*`, `hardslice.tool`, `dotnet-ef`, `Microsoft.CodeAnalysis*`, ni les fichiers protégés `.config/dotnet-tools.json`, `Directory.HardSlice.props` et `.github/workflows/hardslice.yml` (`exclude-paths`), chaque raison en commentaire. `TypeDatesAsStrings`, quatrième transformateur de schéma, type `string` (et `null` pour un `DateTimeOffset?`) une date que `ExplicitOffsetJsonConverter` laissait sans type, testé en unitaire et sur le document de l'application sonde, qui enregistre désormais le convertisseur comme `Program.cs`. Le `Dockerfile` construit `/app/migrate`, le bundle de migrations d'EF Core, avec le `dotnet-ef` du manifeste (`.dockerignore` laisse passer `.config/`), et démarre l'API par un `CMD` sans `ENTRYPOINT`. Essayé sur une solution générée des paquets locaux : l'image n'a pas d'`ENTRYPOINT`, `/app/migrate` seul lit `ConnectionStrings__Database` et applique les migrations, un second passage dit `No migrations were applied`, une base injoignable sort en code 1, puis l'API répond `Healthy` et 201 à la réservation. `docs/deploying.md` et `docs/getting-started.md` donnent la commande de pré-déploiement de Railway et le `docker run` sans elle. Sondes de `scripts/test-template.sh` : `probe_ci_paths_ignore` (groupe `sample-hooks`) fait tourner le job `check` sur un dépôt git de la solution, un `scripts/check.sh` qui dit qu'il a tourné : il ne tourne pas pour un push ou une pull request qui ne change que `docs/`, et tourne sur un autre changement, sur deux commits dont le premier hors de `docs/`, sur le premier push d'une branche et sans `ci.pathsIgnore` (lancée seule en local, verte). `probe_container_image` migre par `/app/migrate` de l'image au lieu de `dotnet ef database update`, et refuse un `ENTRYPOINT`. `probe_upgrade` attend `ci.pathsIgnore` après la mise à niveau. Vitesse : la vérification d'une solution générée ne s'allonge pas de façon mesurable, un test unitaire, douze cas d'architecture qui lisent un fichier temporaire et un test d'intégration sur l'hôte sonde sans base de plus. Sur la solution générée avec l'exemple, le check complet passe 114 tests unitaires en 4,9 s, 115 d'architecture en 8,2 s et 122 d'intégration en 39,9 s sur le VPS chargé. La CI d'une solution gagne le check entier sur un changement de `docs/`, au prix d'un historique complet récupéré sur un push. L'image se construit plus longuement, du bundle, hors de la boucle. Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1789 tests), check complet vert sur la solution générée, `scripts/generated-workflow.sh lint` vert. Groupes `sample`, `blank` et `sample-hooks` vérifiés par la CI de `ci/pb-159`, non lancés en local. La CI de `ci/pb-158` avait 11 jobs verts sur 13 au moment du commit, `sample-items` et `blank-items` en cours. Ferme les entrées 2, 4, 6, 13, 19 et 20 de `hardslice-frictions.md`. Contournements que Brenier peut retirer, une fois mis à niveau (PB-166) : `TypeDatesAsStrings` et son test maison (13), le `CMD` et le bundle écrits à la main, `deploy/migrate.sh` remplacé par `/app/migrate` dans la commande de pré-déploiement de Railway (6), son `dependabot.yml`, à fusionner avec celui du gabarit en gardant ses écosystèmes npm et PDFsharp (19), le garde-fou de Chassis rangé dans `tests/Brenier.Tests/Packages/`, qui peut revenir dans `packages/Chassis.Tests` (4). Le coût de CI des commits de documentation (2, 20) disparaît avec `ci.pathsIgnore`.

**Résultat observable**

- `dotnet hardslice check` lance tous les projets de tests de la solution, pas seulement les trois suffixes du template.
- Le workflow généré ne tourne pas pour un push qui ne change que la documentation (`paths-ignore` réglé par une option du template ou par `hardslice.json`), sans laisser une pull request attendre un contrôle requis qui ne vient jamais. La forme retenue est dite dans le statut.
- Un `.github/dependabot.yml` généré écarte les paquets de HardSlice et l'outil (`dotnet hardslice upgrade` seulement), les fichiers protégés, `dotnet-ef`, les paquets qu'EF Core Design épingle, et les versions majeures, et le dit en commentaire.
- Le transformateur de schéma qui type les dates en chaînes (`date-time`, `null` des facultatives) à côté de `TypeNumbersAsNumbers`, pour que `ng-openapi-gen` ou un autre générateur ne les type pas en `any`.
- Les migrations en pré-déploiement : un bundle EF Core dans l'image (`/app/migrate`), un `CMD` sans `ENTRYPOINT`, et `docs/deploying.md` qui montre la commande de pré-déploiement d'un hébergeur.

**Constat**

Brenier 4 (`Chassis.Tests` compilé, jamais lancé), 2 et 20 (deux minutes de CI pour chaque commit de documentation), 19 (quatre pull requests de Dependabot, trois rouges), 13 (dates en `any` dans le client Angular), 6 (`ENTRYPOINT` remplacé par Railway, migration à la main).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-hooks
scripts/generated-workflow.sh lint
```

### PB-160 : Insérer dans le snapshot d'EF Core de la solution ce que la mise à niveau ajoute

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-160` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 4. `dotnet hardslice upgrade` fusionne le snapshot du modèle d'EF Core (`<Contexte>ModelSnapshot.cs`, fichier de l'application) entité par entité, jamais ligne à ligne (`ModelSnapshotMerge`) : chaque bloc `modelBuilder.Entity("<type>", b => ...)` est identifié par son type et sa nature (définition, relations, navigations), le snapshot garde les entités de l'application, reçoit celles que le template ajoute à la place où `dotnet ef` les écrirait, prend les changements du template à une entité que l'application n'a pas changée et retire celle que le template retire et que l'application a gardée telle quelle. Les lignes autour des entités se fusionnent d'un bloc, sans que la version d'EF Core qui les a écrites (`ProductVersion`) compte, et les `using` du template rejoignent ceux de la solution. La base est le snapshot de `.hardslice/generation/`, ou, quand la génération n'en tient pas (sans l'exemple avant `0.3.0-preview.5`, le cas de Brenier) ou qu'aucune génération n'est enregistrée, le modèle cible de la dernière migration du template que la solution tient, lu dans son `.Designer.cs`, vide quand elle n'en tient aucune. `ModelSnapshotMergeTests` vérifie que le snapshot du template tient les blocs de sa dernière migration, avec et sans l'exemple. Le snapshot fusionné est listé avec ce que le template y change et la commande qui le vérifie, `dotnet tool restore` puis `dotnet ef migrations has-pending-model-changes --project src/<App>`. Un snapshot qui ne se fusionne pas (une entité changée des deux côtés, les lignes autour changées des deux côtés, un fichier hors de la disposition de `dotnet ef`, comme des marqueurs de conflit) reste tel quel, compté parmi les fichiers laissés (code 3), avec la raison, les entités à apporter depuis sa copie de `.hardslice/generation/` et la même commande, au lieu d'un diff qui retire toutes les tables de l'application ou de marqueurs de conflit. Tests : `ModelSnapshotMergeTests` (nouveau, 19 cas) et quatre cas de `UpgradeCommandTests`, dont `The_snapshot_of_EF_Core_gains_the_entities_of_the_migration_that_the_template_adds_without_a_recorded_snapshot` (le snapshot était listé avec son diff, code 3) et `The_snapshot_of_EF_Core_merges_entity_by_entity_from_the_recorded_snapshot` (il était écrit en conflit), qui échouaient avant. `scripts/test-template.sh` : `probe_outbox_upgrade`, depuis les paquets `0.3.0-preview.4` de NuGet.org avec un agrégat et sa migration, attend le snapshot fusionné sans conflit dans les deux variantes, `OutboxMessage` et `Vehicle` une fois chacun, `Booking` gardé avec l'exemple, la ligne de la commande, puis lance cette commande, le check et les tests de l'outbox, et ne lance plus le check qui échouait sur le snapshot laissé tel quel ni sa résolution à la main. `probe_upgrade` attend le snapshot de `LegacySample`, sans génération enregistrée, fusionné depuis le modèle d'`AddBookingConcurrencyToken` et égal à celui du template. `docs/getting-started.md`, le README de `HardSlice.Tool` et la section `[Unreleased]` de `CHANGELOG.md` le disent, avec l'étape du snapshot de la mise à niveau depuis `0.3.0-preview.4` devenue inutile. Vitesse : rien ne change dans la vérification d'une solution générée, le changement vit dans l'outil. Le groupe `upgrade` perd un check complet par variante, celui qui échouait sur le snapshot, sans mesure locale. Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1812 tests). Le groupe `upgrade` n'est pas lancé en local, selon la règle de la série du 11/12/2026 qui prime sur la description de la tâche (lancé par erreur, arrêté au démarrage) : la CI de `ci/pb-160` le passe. La CI de `ci/pb-159` avait 11 jobs verts sur 13 au moment du commit, `upgrade` compris, `sample-items` et `blank-items` en cours. Ferme l'entrée 21 de `hardslice-frictions.md`. Contournement de Brenier : le bloc d'`OutboxMessage` recopié à la main dans son snapshot est celui que la fusion aurait écrit et reste, rien n'est à retirer. Sa seconde proposition, générer la migration sur le modèle de l'application, n'est pas retenue : la migration du template reste la même pour toutes les solutions, et son `.Designer.cs` décrit toujours le seul modèle du template, que la fusion ne touche pas.

**Résultat observable**

Quand `dotnet hardslice upgrade` apporte une migration du template (telle `AddOutbox`), le snapshot du modèle de la solution reçoit les entités qu'elle ajoute, et `dotnet ef migrations has-pending-model-changes` ne voit rien à faire. Quand l'outil ne peut pas fusionner le snapshot, il le dit et donne la commande qui le vérifie, au lieu d'un diff qui retire toutes les tables de l'application.

**Constat**

Brenier 21 : la mise à niveau vers `0.3.0-preview.5` a laissé `AppDbContextModelSnapshot.cs` « tel quel » avec un diff qui retirait toutes les tables, le bloc d'`OutboxMessage` recopié à la main.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only upgrade
```

### PB-161 : Tracer chaque cycle d'une commande récurrente, lancer un cycle au démarrage seul, et ordonner les cycles du démarrage

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-161` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 5. Ferme les entrées 14, 42, 44 et 68 de Brenier et la ligne de la section 9 sur la trace durable des cycles. Dans `Shared/Messaging/RecurringCommand.cs`, sans dépendance de runtime à HardSlice :
- le journal des cycles, `IRecurringCycleJournal.RecordAsync(RecurringCycleEnd, CancellationToken)`, de la même forme que le contournement de Brenier (`RecurringCycleEnd(Command, Cycle, StartedAt, EndedAt, HeldBecause, Failure)`, plus `Outcome` et `Duration`). Le service résout chaque journal, scopé ou singleton, dans une portée à lui, après la validation ou l'annulation de la transaction de la commande, avant le log d'un échec et avant les moniteurs des tests. Un cycle retenu par sa condition, une condition qui lève, une commande qui échoue et chaque essai y passent. L'exception d'un journal est journalisée et ne change rien au calendrier. `OutboxPublisherTests` le prouve sur PostgreSQL : le journal lit la sonde absente après le cycle annulé, présente après l'essai validé.
- `AddRecurringCommand(..., label)` et `IRecurringTaskStatus.Tasks` : pour chaque commande, `RecurringTask(Command, Label, Schedule, Next, Running)`, le calendrier tel que la configuration le fixe et le cycle que le service attend ou exécute (instant, essai, au démarrage ou non), `null` sous `AppFactory` ou après un cycle au démarrage seul.
- `RecurringSchedule.AtStart()` : un seul cycle au démarrage, avec ses essais, ses conditions et son journal, puis aucun jusqu'au démarrage suivant. La configuration l'accepte avec la clé `AtStart` sans `Interval` ni `DailyAt`. La propriété booléenne de `RecurringSchedule` qui portait ce nom devient `SendsAtStart` (`CHANGELOG.md`, mise à niveau).
- l'ordre des cycles au démarrage : l'option retenue est `RecurringSchedule.After<TCommand>()`, et non une condition « réessayer dans ». Le cycle au démarrage part une fois celui de l'autre commande terminé, ses essais compris, quelle que soit son issue, après le démarrage de tous les services de l'hôte. L'application refuse de démarrer quand l'autre commande n'est pas enregistrée, n'a pas de cycle au démarrage, ou quand deux commandes s'attendent. Un service de l'autre commande qui ne tourne pas, comme sous `RecurringCommandCycles`, n'est pas attendu, et le log le dit. La condition « réessayer dans » aurait demandé une issue de plus aux conditions et aux journaux, et une attente par sondage, celle que Brenier a écrite (68).

`hardslice-command --at-start` sans `--every` ni `--daily-at`, refusé jusqu'ici, génère une commande système envoyée au démarrage seul (`RecurringSchedule.AtStart()`, `--retry` accepté), refusée avec `--parameters id`, une liste ou `--endpoint http`, et son test `Creates_at_start_what_is_missing_then_never_writes_it_again` : le cycle au démarrage, aucun cycle ensuite, puis un second démarrage sur la même base, dont l'assertion « rien de réécrit » reste au `TODO(hardslice):`. Avec `--every` ou `--daily-at`, `--at-start` garde son sens. `RecurringCommandCycles.NextDueAsync` lève une `InvalidOperationException` quand un calendrier au démarrage seul n'a plus de cycle. `add-slice`, `add-module` (les données de référence créées au démarrage, jamais par `AddSingletonBuiltAtStart`), le `AGENTS.md` généré sans ligne de plus, `docs/item-templates.md` et `CHANGELOG.md` le disent. `dotnet hardslice upgrade` apporte `RecurringCommand.cs`, fichier de l'application, par sa fusion à trois voies.

Tests : `RecurringCommandTests` du template passe de 32 à 44 cas (journal retenu, en échec et réussi avec sa durée et ses portées, journal qui lève, statut avec libellé et essai, calendrier au démarrage seul avec ses essais et après son dernier essai, configuration refusée, cycle au démarrage après un autre, autre service absent, trois refus de démarrage, descriptions), `OutboxPublisherTests` gagne le journal hors transaction, et `TemplatePackageTests` vérifie les symboles, le refus, les quatre enregistrements et les types. Ces tests échouaient avant (types et option absents). `scripts/test-template.sh` : `probe_condition_template` vérifie les deux refus de `--at-start` seul, génère `DeclareBookingCodes` et `DeclareRoomCodes` avec `--at-start --retry 00:05:00x2`, leur enregistrement, le test des deux démarrages qui seul échoue sur son marqueur, puis passe après la complétion de référence, dans les check que la sonde lançait déjà.

Vitesse : la vérification d'une solution générée ne s'allonge pas de façon mesurable. Aucun test d'intégration ni hôte de plus : le journal s'ajoute à un test existant de l'outbox. Les tests unitaires de `RecurringCommand` passent de 2,91 s à 3,04 s de CPU (médiane de 5 passages de `dotnet test --filter-class`, démarrage du processus compris), tout sur `FakeTimeProvider`. Les groupes de la sonde gagnent deux générations et quelques tests dans des check existants, sans check de plus.

Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1825 tests), les nouveaux tests du template passés 8 fois de suite sur une solution générée, la génération de `--at-start` seul, ses refus et la complétion de référence de la sonde essayés sur cette solution. Les groupes de `scripts/test-template.sh` ne sont pas lancés en local, selon la règle de la série du 11/12/2026, qui prime sur la description de la tâche : la CI de `ci/pb-161` passe `sample`, `blank`, `sample-items`, `blank-items` et `upgrade`. La CI de `ci/pb-160` avait 12 jobs verts sur 13 au moment du commit, `sample-items` en cours.

Brenier peut retirer : son `IRecurringCycleJournal`, `RecurringCycleEnd` et `RecurringTask` ajoutés à `RecurringCommand.cs` (14), en gardant `TaskRunJournal` sur le journal du template, `AddTaskLabel` et la prochaine échéance recalculée depuis `SchedulerStart` au profit du libellé et d'`IRecurringTaskStatus` (42), le calendrier de nuit de `DeclareValueLists` au profit de `RecurringSchedule.AtStart().WithRetries(...)` (44), et l'attente par sondage de `RemindOverdueRentalsCondition` au profit de `.After<ResetDemoDataCommand>()` (68). Ses `GetTasks` et `GetTaskRuns` restent écrits à la main : HardSlice ne livre pas la lecture « tâches et dernières exécutions » toute faite.

**Résultat observable**

- Un journal des cycles dans `Shared/Messaging` : chaque fin de cycle, retenu par sa condition compris, est remise à un `IRecurringCycleJournal` que la solution implémente, après la validation ou l'annulation de la transaction, avec la commande, l'échéance, l'essai, l'issue et la durée.
- `AddRecurringCommand(..., label: ...)` et un service `IRecurringTaskStatus` qui donne, pour chaque tâche, son libellé, son calendrier et le prochain cycle que le service attend (instant, essai, au démarrage ou non).
- `RecurringSchedule.AtStart()` : un seul cycle au démarrage, avec ses essais et son journal, pour les données de référence qu'un module crée si elles manquent.
- `AlsoAtStart().After<TCommand>()`, ou une condition qui rend « réessayer dans », pour qu'un cycle au démarrage parte après celui d'une autre commande. L'option retenue est dite dans le statut.

**Constat**

Brenier 14 (journal ajouté à la main dans un fichier généré, à réconcilier à chaque mise à niveau), 42 (prochaine échéance recalculée à côté du service), 44 (données de référence sur un cycle de nuit qui ne fait rien), 68 (la relance partait avant la remise à zéro de la démo).

**Périmètre**

- `RecurringCommand.cs` et ses tests du template, `RecurringCommandCycles` pour les tests d'une solution, `hardslice-command --at-start` qui génère le test « créé puis jamais réécrit ».
- `add-slice`, `add-module` et `docs/item-templates.md`. `dotnet hardslice upgrade` apporte le changement d'un fichier généré.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-items,blank-items,upgrade
```

### PB-162 : Ouvrir les points d'extension qu'un module a dû écrire lui-même

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-162` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 6. Ferme les entrées 23, 26, 46, 55, 59 et 60 de Brenier, sans dépendance de runtime à HardSlice :
- `services.AddPipelineBehavior(typeof(...), PipelineStage)` dans `Shared/Behaviors`, aux étages `BeforeValidation`, `BeforeTransaction` et `InTransaction`. `AddPipelineBehaviors` y place les journaux, la validation et la transaction, et le médiateur ordonne les comportements par leur étage (`PipelineBehaviorPositions`), quel que soit l'ordre des lignes de `Program.cs`. Un comportement enregistré par `AddScoped(typeof(IPipelineBehavior<,>), ...)` garde la place de son enregistrement, comme avant, ce que `RecurringCommandCycles` et les tests du médiateur demandent. Un même type enregistré deux fois, ou un type qui n'est pas un comportement, est refusé. `AppFactory` place `HoldBeforeCommitBehavior` avec `InTransaction`.
- `AddCommandMetadata<TCommand, TMetadata>(metadata)` dans `Shared/Messaging`, lu par `ICommandMetadata<TMetadata>` (`All`, `TryGet`), refuse une commande qui n'en est pas une et deux déclarations du même type pour une commande. La règle qui signalerait une commande sans déclaration, proposée par Brenier, n'est pas livrée : le module transverse la vérifie dans son test, en comparant `All` aux commandes enregistrées.
- `FieldException(field, message)` dans le domaine, une `DomainException` que `ValidationExceptionHandler` répond comme un échec du validateur, le champ nommé comme le client l'écrit, et que `DomainExceptionHandler` lui laisse.
- `hardslice-event --after-commit --port none` : le gestionnaire reçoit le service de l'effet tel quel, sans port du module ni clé d'idempotence, et son test passe par l'effet réel et la boîte d'envoi (rien avant la publication, l'effet après, rien de plus au second passage), l'aide `HasTheEffectHappenedAsync` restant au `TODO(hardslice):`. Seule la valeur `none` est acceptée : `--port <Type>` n'est pas livré, le gestionnaire injecte le type qu'il veut. `--port` autre que `none`, ou sans `--after-commit`, est refusé.
- `"externalEffects": [...]` dans `hardslice.json`, vide dans le gabarit et ajouté par `dotnet hardslice upgrade` : HS020 traite chaque type déclaré, et ce qui l'implémente ou le contient, comme le port d'un effet externe. HS900 signale une entrée mal formée, d'un assembly que le projet ne référence pas, ou qui ne nomme aucun type de son assembly, et les tests d'architecture valident la liste. C'est un changement du format de `hardslice.json`, compatible : la clé est facultative.
- `hardslice-module --environment <nom>` : `<Module>Module.Environment.cs` porte le nom dans la constante `Environment`, et `Map<Module>Module` ne mappe le groupe que dans cet environnement, hors du document OpenAPI. `hardslice-command` et `hardslice-query` trouvent ce fichier, et leurs tests d'intégration démarrent `new AppFactory(database).InEnvironment(<App>.Features.<Module>.<Module>Module.Environment)`.
- `AppFactory.InEnvironment(environment)` démarre un hôte à lui dans cet environnement, sans les secrets utilisateur du développeur. Le constat de Brenier 55 se corrige : une sonde montre que les réglages d'`AppFactory`, passés par `UseSetting` comme une source de ligne de commande, passent déjà devant `appsettings.Development.json`. Ce qui fuyait est `secrets.json`, que `UseEnvironment("Development")` charge, et qu'`InEnvironment` retire.

`add-module` gagne la section « A pipeline behavior or metadata of a module » et l'option `--environment`, `add-slice` cite `FieldException`, `add-domain-event` dit `--port none` et `externalEffects` (que seul un mainteneur écrit), les fiches HS020 et HS900, le `AGENTS.md` généré (sans ligne de plus, sous 150 lignes avec et sans l'exemple), `docs/item-templates.md` et `CHANGELOG.md` le disent.

Tests : `BehaviorsServiceCollectionExtensionsTests` (étage quel que soit l'ordre, commande seule pour `InTransaction`, comportement sans étage à sa place, deux refus), `CommandMetadataTests` (4), `ExceptionHandlersTests` (le champ de `FieldException`), `AppFactoryTests` (l'environnement, sans secret), `HardSliceConfigurationTests` des tests d'architecture (liste facultative, quatre formes refusées), `ExternalEffectAnalyzerTests` (un type d'un paquet déclaré, ce qui l'implémente ou le contient, et rien sans la clé), `ClassificationAnalyzerTests` (HS900 sur chaque entrée qu'il ne résout pas), et `TemplatePackageTests` (les symboles, les refus et les variantes de `--environment` et `--port none`, les remplacements d'`AppFactory` des gabarits de slice). Ils échouaient avant (types, clé et options absents). `scripts/test-template.sh` : `probe_module_environment` (le refus, la génération, une commande et une requête dans le module de `Development`, un test du 404 hors de cet environnement, les `TODO(hardslice):` puis la complétion de référence) dans `sample-items` et `blank-items`, l'effet `ForgetInvitation` de `--port none` et les deux refus de `--port` dans `probe_effect_template`, HS020 sur `HttpClient` déclaré dans `externalEffects` et HS900 sur une entrée qui ne nomme aucun type dans `probe_external_effect` (`sample-rules`, `blank-rules`).

CI de `ci/pb-161`, lue d'abord : rouge sur `demo`, `upgrade`, `sample-items` et `blank-items`, corrigée dans un commit de PB-161. Un service récurrent arrêté avant que .NET 10 lance `ExecuteAsync` sur le pool ne passait pas par son `finally`, et `IRecurringTaskStatus` gardait son prochain cycle (`demo`) : `StopAsync` l'efface aussi, avec un test qui échouait avant. Le test du cycle au démarrage après un autre avançait l'horloge avant que le service de `Tock` arme le minuteur de son essai (`upgrade`) : il l'attend par un moniteur. `generate_command` de la sonde attendait des tests de validateur de `--at-start` seul (`sample-items`, `blank-items`).

Vitesse : la vérification d'une solution générée gagne un hôte de test, celui du test d'`InEnvironment` en `Development`, environ 0,4 s de CPU : le test seul prend 5,40 s de CPU, contre 5,01 s pour un test d'`AppFactory` qui emprunte l'hôte prêté (médianes de 3 passages de `dotnet test --filter-method`, démarrage du processus et du conteneur compris). Les autres tests ajoutés sont unitaires, sans hôte, de l'ordre de la milliseconde chacun. Le médiateur ordonne les comportements de chaque requête par un tri stable de quatre éléments, sans mesure visible. Une solution qui n'utilise pas `--environment` ne démarre aucun hôte de plus. Dans la sonde, `probe_module_environment` ajoute deux check à `sample-items` et `blank-items` (le module, une commande et une requête), l'effet de `--port none` aucun (il rejoint le check existant des `TODO(hardslice):`), et HS020 sur `externalEffects` deux builds en échec à `sample-rules` et `blank-rules`.

Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` à 1851 tests verts sur 1852. Le seul rouge, `AnalyzerPackageTests.Package_is_analyzer_only_and_enforces_HS016_and_its_contracts_for_a_consumer`, lit un `/hardslice.json` vide qu'une commande de cette session a créé par erreur à la racine du disque (la vérification de sécurité a refusé de le supprimer, le mainteneur le supprime) : il passait avant ce fichier, et la CI ne l'a pas. Les groupes de `scripts/test-template.sh` ne sont pas lancés en entier, selon la règle de la série du 11/12/2026 : `probe_module_environment`, `probe_effect_template` et `probe_external_effect` ont été extraits et lancés seuls sur une solution générée avec l'exemple, verts, après la correction de deux messages attendus par la sonde. La CI de `ci/pb-162` passe tous les groupes.

Brenier peut retirer : le commentaire sur l'ordre des lignes et l'enregistrement par `AddScoped` d'`ActivityLogBehavior<,>`, au profit de `AddPipelineBehavior(typeof(ActivityLogBehavior<,>), PipelineStage.InTransaction)` (59), `CommandActivity`, `AddCommandActivity` et `AddCommandOutOfActivityLog` de `Shared/Messaging` et le rassemblement au démarrage du module `ActivityLog`, au profit de `AddCommandMetadata<TCommand, CommandActivity>` et `ICommandMetadata<CommandActivity>` (60), la `ValidationException` de FluentValidation levée par le gestionnaire de `ChangePassword`, au profit de `FieldException` (26), le test réécrit de `DeleteStoredObjects`, régénérable avec `--port none` (46), le port `IEmailSender : IExternalEffect` du module `Emails` qui enveloppe `IEmailTransport`, au profit de `"Chassis.Email.IEmailTransport, Chassis.Email"` dans `externalEffects`, ajouté par un mainteneur (23), et le `ConfigureAppConfiguration` qui repasse les réglages des tests de l'aperçu, au profit de `InEnvironment("Development")`, la condition du groupe de `MapDocumentsModule` pouvant devenir celle de `--environment` (55).

**Résultat observable**

- `services.AddPipelineBehavior(typeof(...), PipelineStage.InTransaction)` dans `Shared/Behaviors` : un comportement apporté par un module se place à son étage quel que soit l'ordre des enregistrements.
- Un registre de métadonnées de commande dans `Shared/Messaging` (`AddCommandMetadata<TCommand, TMetadata>`), lu par un module transverse sans que le socle dépende de lui.
- Une exception du domaine qui nomme un champ (`DomainException(field, message)` ou `FieldException`), répondue par le même problème de validation que le validateur.
- `hardslice-event --after-commit --port none` (ou `--port <Type>`) pour un effet idempotent par nature, dont le test passe par l'effet réel et la boîte d'envoi.
- Des types externes traités comme des effets par HS020, déclarés dans `hardslice.json` (`externalEffects`), pour le port d'un paquet qui ne connaît pas `IExternalEffect`.
- `hardslice-module --environment Development` et `app.InEnvironment("Development")` dans `AppFactory`, qui garde ses réglages de test devant ceux de l'environnement.

**Constat**

Brenier 59 et 60 (journal d'activité), 26 (mot de passe actuel faux nommé par le gestionnaire), 46 (suppression des objets d'un fichier purgé), 23 (`Chassis.Email`), 55 (aperçu des documents en développement).

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank,sample-items,blank-items,sample-rules,blank-rules
```

### PB-163 : Écrire dans les skills et les fiches ce que Brenier a dû trouver seul

Statut : fait le 11/12/2026, commité en local et poussé sur `ci/pb-163` sans attendre sa CI, `main` non poussé, rien n'est étiqueté ni publié. Arbitrage 34, point 6. Ferme pour leur part de consigne les entrées 7, 9, 10, 18, 30, 41, 43, 44, 48, 50, 54, 58, 62 et 65 de Brenier, et documente la 66 comme suite de la 62 :
- `add-module` gagne « A service of the contract that writes in the transaction of the caller » (58), avec le test d'intégration qui joue l'appelant (transaction, appel, enregistrement, commit, puis relecture), « A task that each module joins with its own part » (43, 48, et 66 pour une part qui lit la précédente : un ordre des parts et un enregistrement après chacune, jamais `Local`), « Tests of a module that others extend » (44, 48, 50, 65 : un test ne vérifie que ce qu'il déclare, jamais `ShouldBe([...])` sur tout ce qu'une requête rend, ses données sous le préfixe réservé `test-`, une base isolée pour lire toute une table) et « Identity in a module » (7 : l'utilisateur dans le dossier du module, son mapping, `UserOnlyStore` avec `AutoSaveChanges = false`).
- `add-aggregate` gagne « An invariant over several aggregates » (30 : le nombre passé à la méthode, le verrou consultatif sur une constante ou par groupe, le test qui tient la première commande et attend le verrou de la seconde), « An index on the columns of a value object » (54 : l'index par `migrationBuilder.Sql`, nommé dans le mapping, et son test qui le lit dans `pg_indexes`) et « Saving before the commit » (62).
- `WaitUntilAdvisoryLockAwaitedAsync(key)` et `WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass)` dans `AppFactory.cs`, à côté de `HoldBeforeCommit` : elles lisent `pg_locks` jusqu'à ce qu'une connexion de la base de l'instance attende ce verrou, 30 s au plus. « A creation whose duplicate answers like a creation » d'`add-slice` s'en sert au lieu de sa requête.
- La 62 est corrigée dans le code, la correction étant simple. Elle vit dans `DomainEventPublisher`, que `TransactionBehavior` appelle : sur l'événement `SavingChanges` d'`AppDbContext`, il relève les événements des agrégats que l'enregistrement supprime, avant qu'EF Core cesse de les suivre, et les publie avec les autres avant le commit, dans l'ordre des agrégats. `Discard` les oublie avec le reste d'une commande en échec.
- `add-slice` gagne « An HTTP effect of a command » (9 : la session rendue par la commande, `TypedResults.SignIn` dans l'endpoint après `IMediator`) et « A webhook signed by its provider » (41, recette sans gabarit selon le point 7 de l'arbitrage : corps brut, signature comparée en temps constant, 401 puis 200 quoi que réponde le gestionnaire, `AllowAnonymous`, `ExcludeFromDescription`, la table des livraisons reçues sous index unique, les tests qui signent).
- La fiche HS015 dit qu'une `FallbackPolicy` s'applique aussi à une requête sans endpoint, donne la politique qui la laisse passer et `AllowAnonymous()` sur un `MapFallback`, et nomme le test de `ProgramTests` qui en est l'assertion, le 404 d'un chemin inconnu sans identifiants, que son commentaire rappelle (10).
- `docs/deploying.md` du gabarit gagne « The gate of a deployment » : un environnement et une branche à eux, une pull request brouillon pour que la CI tourne, un commit qui échoue puis son retour, écrits par un humain, jamais un commit rouge sur `main` ni un agent (18).
- Les tests du gabarit qui énumèrent la base, relus : tous lisent leurs propres lignes ou prennent une base isolée (boîte d'envoi, santé de la boîte d'envoi, purge, singleton, migrations). Seul le test que génère `hardslice-command --at-start` demandait « ce que le premier démarrage a créé » : son commentaire et son marqueur disent de l'affirmer par les clés que la commande déclare, jamais la table entière.
`CHANGELOG.md` le dit, avec la mise à niveau. Le `AGENTS.md` généré ne change pas.
Tests : `ShippedGuidanceTests` (16 cas : chaque consigne sous son titre, dans le fichier que le gabarit livre), `DomainEventPublisherTests.Publishes_the_events_of_an_aggregate_that_the_handler_deleted_and_saved_early` (une sonde supprimée puis enregistrée tôt, une autre suivie après, les deux événements publiés dans la transaction et dans l'ordre), et deux tests de `HoldBeforeCommitTests`, une clé et une classe, qui vérifient aussi que l'attente n'aboutit pas tant qu'aucune connexion n'attend ce verrou précis. Ils échouaient avant (titres, types et méthodes absents), et le test de la suppression a été vu rouge sur une solution générée en y remettant l'ancien `DomainEventPublisher`. `TemplatePackageTests` attend la nouvelle attente du doublon, et les descriptions d'`add-aggregate` et d'`add-slice` restent sous 1024 caractères. Pas de sonde de plus dans `scripts/test-template.sh` : les tests ajoutés au gabarit tournent dans le check des groupes `sample` et `blank`, avec et sans l'exemple, et la présence des consignes se vérifie par `ShippedGuidanceTests`, en une seconde.
Vitesse : la vérification d'une solution générée gagne trois tests d'intégration sur l'hôte prêté. Lancés seuls, ils prennent 8,0 et 10,4 s contre 6,9 s pour un seul test qui démarre aussi le processus et le conteneur, soit 1 à 3 s de durée murale, dont deux attentes réelles de 200 ms (la preuve qu'une attente n'aboutit pas sans connexion qui attend). Le check complet de la solution générée avec l'exemple passe en 30 s, ses 126 tests d'intégration en 12,2 s. Le relevé de `DomainEventPublisher` parcourt les entrées suivies à chaque enregistrement, comme `SaveChanges` le fait déjà, sans mesure visible.
CI de `ci/pb-162` (run 48856246005), lue d'abord : rouge sur `upgrade` seul, les autres groupes verts. La sonde de PB-096 attendait que `DomainExceptionHandler.cs` ne diffère de son ancien chemin de `Shared/Behaviors` que par son espace de noms, ce que `FieldException` de PB-162 a changé. Elle lit désormais `BadRequestExceptionHandler.cs`, inchangé depuis son déplacement, dans un commit de PB-162. Le groupe `upgrade` relancé seul en local avec ce correctif passe, ses deux variantes, en 5 min 32 s.
Vérification : `dotnet build --no-restore` sans avertissement, `dotnet test` de `HardSlice.Analyzers.Tests` à 991 tests verts sur 992 et `RuleSheetsTests` de l'outil vert. Le seul rouge, `AnalyzerPackageTests.Package_is_analyzer_only_and_enforces_HS016_and_its_contracts_for_a_consumer`, lit le `/hardslice.json` vide resté à la racine du disque depuis PB-162, que le mainteneur supprime : la CI ne l'a pas. Le check complet d'une solution générée avec l'exemple passe, les tests nouveaux compris. Les groupes `sample` et `blank` ne sont pas lancés en local, selon la règle de la série du 11/12/2026 : la CI de `ci/pb-163` les passe.
Brenier peut retirer : la requête de `pg_locks` de ses tests du dernier gérant, au profit de `WaitUntilAdvisoryLockAwaitedAsync` (30), et, pour la remise à zéro de la démo, l'interdiction d'enregistrer entre deux parts : une part peut enregistrer pour que la suivante lise ce qu'elle a écrit, les `StoredFilePurged` des fichiers supprimés partant toujours (62), ce qui permet de retirer la recherche des clients et des machines dans `Local` et la liste tenue en double entre les parts `fleet` et `rentals` (66). Les autres contournements sont la forme que les skills décrivent désormais, et restent.

**Résultat observable**

- Gabarits de tests et `add-module` : un test d'un module générique ne vérifie que ce qu'il déclare lui-même, jamais une liste exacte de la base partagée, et les données de référence des tests portent un préfixe réservé (`test-`). Les tests du template qui énumèrent la base suivent cette règle.
- `add-module` : un service du contrat qui écrit dans la transaction de l'appelant, avec un exemple de test d'intégration, et un point d'extension par module (rétention, données de démonstration) dont la tâche commune ne liste pas les parts dans son test.
- `add-aggregate` : un invariant sur plusieurs agrégats (le nombre passé à la méthode, le verrou consultatif sur une constante, le test qui attend le verrou, et une aide `WaitUntilAdvisoryLockAwaitedAsync` à côté de `HoldBeforeCommit`), un index sur les colonnes d'un objet valeur rangé dans la ligne, l'enregistrement anticipé qui perd les événements des entités supprimées (ou sa correction dans `TransactionBehavior` si elle est simple, dite dans le statut).
- `add-slice` : la réponse d'une commande transformée en effet HTTP par l'endpoint après la validation (cookie de session), un webhook signé (corps brut, signature, 200, table des messages déjà reçus).
- La fiche HS015 : la `FallbackPolicy` et les requêtes sans endpoint.
- Une recette « Identity dans un module », et comment vérifier la barrière de déploiement sans commit rouge sur `main`.

**Constat**

Les entrées nommées ci-dessus. Le contournement de chacune est dans le journal de Brenier.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample,blank
```

### PB-164 : Revalider les paquets après PB-149 à PB-163, sur un clone de Brenier

Statut : fait le 11/12/2026, rien n'est étiqueté ni publié. Arbitrage 34, point 8. La CI de chaque `ci/<ticket>` lue dans l'ordre : `ci/pb-149` verte, `ci/pb-150` et `ci/pb-151` rouges sur `upgrade`, corrigées par PB-152, `ci/pb-152` et `ci/pb-153` vertes, `ci/pb-154` rouge, corrigée par PB-155, `ci/pb-155` à `ci/pb-160` vertes, `ci/pb-161` rouge sur `demo`, `upgrade`, `sample-items` et `blank-items`, corrigée par PB-162 (`2d8be88`), `ci/pb-162` rouge sur `upgrade`, corrigée par PB-163 (`7d7ee13`), et `ci/pb-163` verte sur chaque groupe (run 48860526197) : aucun rouge n'était laissé à corriger. Paquets reconstruits par `scripts/pack-local.sh`, `scripts/verify-published.sh` vert sur eux, en dernier sur `0.3.0-preview.6.dev.1797023713`, qui porte les correctifs de ce ticket. Un clone de Brenier au commit `e6980d9`, hors de son dossier, mis à niveau vers ces paquets par `dotnet hardslice upgrade` : 23 fichiers protégés réécrits, 10 ajoutés, 17 mis à jour, `hardslice.json` fusionné, 10 conflits et 2 fichiers à fusionner sans génération enregistrée, résolus pour la mesure comme `docs/performance/check-loop.md` le décrit, dont `RecurringCommand.cs` pris au template et le module `Scheduling` passé à `IRecurringTaskStatus`. Sa vérification complète a d'abord échoué sur `ApiDocumentEnvironmentTests`, ajouté par PB-151 : le test demandait le document OpenAPI par une requête anonyme, refusée avec 401 par la `FallbackPolicy` que `HS015.md` propose, puis comptait 74 routes pour 67 chemins, les pages et replis de Brenier disant `ExcludeFromDescription()`. Corrigé dans le template (`c5a0a75`, `14db1d5`) : le test lit le document dans les services, par `IOpenApiDocumentProvider`, comme le build, et compte les routes qui ne disent pas `ExcludeFromDescription()`. Un cas sous une `FallbackPolicy` qui refuse tout appel échouait avant le correctif, et le clone échouait avant chacun des deux. Reste à Brenier : sa copie du test écarte l'avertissement de `StaticFileMiddleware` quand `wwwroot`, que construit `web/`, manque. Sa vérification complète est ensuite verte (1 175 tests unitaires, 120 d'architecture, 747 d'intégration). La boucle mesurée de nouveau comme le 11/12/2026, avant et après en alternance, en temps CPU sur la machine chargée : build après édition 9,66 s puis 7,75 s, fin d'un tour qui a changé `Rentals` 518,8 s (vérification complète) puis 150,2 s (ciblée sur `Rentals`, `Dashboard` et `Reminders`), vérification complète 659,0 s puis 376,6 s, chiffres dans `docs/performance/check-loop.md`. La série ne rallonge aucune étape. Entrées de `hardslice-frictions.md` fermées par la série : 2 à 65, 67, 68 et 69, les 5 et 22 pour leur chemin de santé (PB-152), celles de PB-163 pour leur part de consigne, la 66 écartée et documentée par PB-163, en plus de la 1 et de la 70, fermées avant. Les contournements que Brenier peut retirer (PB-166) sont dans le statut de chaque ticket : PB-151 (24), PB-152 (`--route api/<route>`, `routes.prefix`, `Monitoring.cs` dans `Shared/Monitoring/`), PB-153 (`SignInMemberAsync` comme entrée de `AuthorizedClients`, `--require Policies.Admin`), PB-154 à PB-159 (endpoints, validateurs, tests et réponses réécrits à la main), PB-161 (son journal des cycles, `AddTaskLabel`, le calendrier de nuit de `DeclareValueLists`, le sondage de `RemindOverdueRentalsCondition`), PB-162 (`ActivityLogBehavior` par `AddPipelineBehavior`, `CommandActivity` par `AddCommandMetadata`, `FieldException`), PB-163 (la requête de `pg_locks`, l'interdiction d'enregistrer entre deux parts de la démo). PB-160 ne laisse rien à retirer. Ouvert : l'entrée 71 (le limiteur global par adresse compte les fichiers et les pages, avant l'authentification), écrite après l'arbitrage 34, est à arbitrer. La règle des séries en file changée le 11/12/2026 (lire la CI précédente d'abord, pas de groupes locaux) est écrite dans `AGENTS.md`, `CONTRIBUTING.md` et les critères communs. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` vert (1 872 tests) sauf `AnalyzerPackageTests`, que fait échouer en local un `/hardslice.json` vide laissé à la racine du disque par une session de PB-162, hors du dépôt. CI de `ci/pb-164` verte sur chaque groupe (run 48878466754), qui tient toute la série, puis `main` poussé en avance rapide.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-164, chaque groupe vert
scripts/verify-published.sh <version du pack> <dossier> --source artifacts/packages
```

### PB-165 : Préparer `0.3.0-preview.7`

Statut : fait le 12/12/2026, `0.3.0-preview.7` publiée. Étiquette annotée `v0.3.0-preview.7` sur `0e4600c`, le commit qui suit PB-167, à la demande du mainteneur, CI et performance vertes sur lui (runs 48894347594 et 48894347461). Run de release 48894364601 vert (`build`, `template`, `pack`, `publish` après l'approbation de l'environnement `nuget` par le mainteneur le 12/12/2026, `verify`), release GitHub en préversion avec la section du changelog, ses liens relatifs pointant sur les fichiers à l'étiquette. Avant l'étiquette, le 11/12/2026 : commit de version `fa9217b`, poussé sur `main`, CI et performance vertes sur lui (run 48883742664 : `build`, `demo`, `generated-workflow` et les neuf groupes du template, run 48883742704). Le commit de version : `Directory.Build.props` à `0.3.0-preview.7`, les lignes d'installation du README racine, de `docs/getting-started.md` et du README du paquet de templates, les liens des README des trois paquets à l'étiquette `v0.3.0-preview.7`, le paragraphe « Status and limitations » du README, dont aucune limite n'est levée par la série, l'exemple de version locale de `CONTRIBUTING.md`, et la section de `CHANGELOG.md` datée du 11/12/2026, avec sa phrase de tête, son lien vers la release et la commande de sa mise à niveau depuis `0.3.0-preview.6`. Le même commit déplace HS020 de `AnalyzerReleases.Unshipped.md` sous `## Release 0.3.0` de `AnalyzerReleases.Shipped.md` : publiée par `0.3.0-preview.5`, la règle y était restée dans les commits de version de PB-146 et PB-148, contre l'étape de `docs/releasing.md`. `Analyzer_releases_hold_no_unshipped_rule_once_the_changelog_dates_the_version` de `ReadmeTests` échouait avant le déplacement : tant que `CHANGELOG.md` n'a pas de section `[Unreleased]`, aucune règle n'attend dans `Unshipped.md`. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` de `HardSlice.Analyzers.Tests` et `HardSlice.Tool.Tests` vert, sauf `AnalyzerPackageTests`, rouge en local seulement à cause d'un `/hardslice.json` vide à la racine du disque, laissé par une session de PB-162. Prévu, comme PB-148 : `Directory.Build.props` à `0.3.0-preview.7`, les lignes d'installation des README, les liens des README à l'étiquette `v0.3.0-preview.7`, le paragraphe « Status and limitations » du README, l'exemple de version locale de `CONTRIBUTING.md` et la section datée de `CHANGELOG.md` dans un seul commit, sa CI verte. L'étiquette annotée, l'approbation de l'environnement `nuget`, `verify` et la release GitHub n'ont lieu qu'après l'accord du mainteneur : la tâche s'arrête avant l'étiquette et le dit.

**Acceptation**

```text
CI verte sur le commit de version
```

### PB-166 : Mettre Brenier Demo Location à niveau vers `0.3.0-preview.7`

Statut : fait le 12/12/2026 par l'agent de Brenier dans son dépôt (`/root/Github/brenier-demo-location`), hors de la file de HardSlice, fusionné sur son `main` (`ff0f625`, puis `4e235aa`). Son journal tient les frictions fermées et deux nouvelles, la 72 et la 73, reprises par PB-168.

1. Depuis un arbre git sans changement : `dotnet tool update hardslice.tool --version 0.3.0-preview.7`, `dotnet hardslice upgrade`, puis le `dotnet new install` de sa dernière ligne. `CHANGELOG.md` de HardSlice, « Upgrading from 0.3.0-preview.6 », dit chaque fichier fusionné et les `git grep` des lignes à revoir.
2. Résoudre les conflits. PB-164 en a compté 10, et 2 fichiers sans génération enregistrée, sur un clone au commit `e6980d9`, avant PB-167 qui change aussi le limiteur. À prévoir :
    - `AppFactory.cs` : le dossier de fichiers par instance se crée et se supprime par hôte (PB-149), les entrées d'`AuthorizedClients` deviennent asynchrones (PB-153).
    - `RecurringCommand.cs` : prendre les types du template, et lire `IRecurringTaskStatus` dans le module `Scheduling` (PB-161).
    - `ApiDocumentEnvironmentTests` : écarter dans la copie de Brenier l'avertissement de `StaticFileMiddleware` quand `wwwroot` manque (PB-164).
    - `RateLimitingServiceCollectionExtensions.cs` : garder la partition du compte de démonstration, poser `RateLimiting:PathPrefix` à `/api`, et `UserPermitLimit` à la place du `PermitLimit` de Brenier, `PermitLimit` à la place de son `AnonymousPermitLimit` (PB-167).
3. Un mainteneur pose dans `hardslice.json`, fichier protégé, `"routes": { "prefix": "/api" }` (PB-152) et, pour retirer `IEmailSender`, l'entrée d'`externalEffects` que nomme PB-162.
4. Retirer les contournements que nomme le statut de chaque ticket, de PB-151 à PB-163 et PB-167, un commit par sujet. Les slices déjà générées peuvent garder leur code.
5. Noter dans `docs/hardslice-frictions.md` les entrées fermées, et toute friction nouvelle de la mise à niveau.

**Acceptation**

```text
scripts/check.sh vert sur Brenier en 0.3.0-preview.7, et sa CI verte
```

### Arbitrage validé le 11/12/2026 : la limite de requêtes de l'API, avant l'étiquette de `0.3.0-preview.7`

35. **Brenier 71, dans `0.3.0-preview.7` (PB-167).** L'entrée 71 de `brenier-demo-location/docs/hardslice-frictions.md`, écrite après l'arbitrage 34 : le limiteur global de `hardslice-api` compte chaque requête dans une fenêtre par adresse, les fichiers et les pages compris. En production, un rechargement du back office de Brenier en coûtait 31, et les six personnes d'une agence derrière la même box partageaient une fenêtre de 100 requêtes par minute. `UseRateLimiter` passait aussi avant l'authentification, et le limiteur ne pouvait pas lire la session.
    - Option A : la proposition de Brenier, un préfixe des requêtes limitées, une fenêtre par utilisateur connecté à côté de celle d'une adresse, l'authentification avant le limiteur et le nom de la méthode qui le dit.
    - Option B : A sans le préfixe, les fichiers servis avant le limiteur par `UseStaticFiles`. Une page servie par `MapFallbackToFile` et les fichiers de `MapStaticAssets` sont des endpoints, et resteraient comptés.
    - Le mainteneur, le 11/12/2026 au soir : intégrer avant la préversion ce que l'agent recommandait, dont la 71. Décision : A. Le préfixe est un réglage de l'application, `RateLimiting:PathPrefix`, vide par défaut comme `routes.prefix`, que l'application ne lit pas à l'exécution. `PermitLimit` garde son sens, la limite d'une adresse, pour une solution sans authentification. Le compte de démonstration que Brenier partage par membre et par adresse reste propre à Brenier. L'étiquette `v0.3.0-preview.7` se pose sur le commit qui suit PB-167, et non plus sur `fa9217b`.

### PB-167 : Limiter les requêtes de l'API, par utilisateur connecté ou par adresse

Statut : fait le 11/12/2026, arbitrage 35, livré par `0.3.0-preview.7`, la CI de `ci/pb-167` verte sur chaque groupe (run 48890696136). `RateLimitingServiceCollectionExtensions.cs` de `hardslice-api` : `AddRateLimitingOfTheApi` remplace `AddRateLimitingPerAddress`, ne compte que les requêtes sous `RateLimiting:PathPrefix` (toutes tant qu'il est vide, `StartsWithSegments`, `/apiary` hors de `/api`), dans une fenêtre par utilisateur connecté (`UserPermitLimit`, 300, la claim `NameIdentifier` ou le nom de l'identité) ou par adresse sans session (`PermitLimit`, 100, inchangé). Un préfixe qui ne commence pas par une barre ou qui finit par une barre, et une limite d'utilisateur non positive, arrêtent le démarrage. `Program.cs` marque la place de `app.UseAuthentication()` avant `app.UseRateLimiter()`, `appsettings.json` écrit les deux nouveaux réglages, `AppFactory` lève les deux limites. `RateLimitingTests` prouve le préfixe et la fenêtre d'un utilisateur, par un schéma du test qui lit l'utilisateur dans un en-tête, et les refus du démarrage : 11 cas verts sur Docker, dont 7 nouveaux, qui échouaient avant le changement (le préfixe et la limite d'utilisateur n'existaient pas). `HS015.md`, `add-slice`, `AGENTS.md`, `docs/deploying.md`, `docs/getting-started.md` et `CHANGELOG.md` le disent, et `TemplatePackageTests` vérifie leurs phrases. Ne rallonge pas la vérification d'une solution générée : deux tests d'intégration de plus, sur l'hôte de leur instance dérivée comme les autres tests du limiteur. Brenier : ferme l'entrée 71. Contournement à retirer à la mise à niveau (PB-166) : son partitionneur réécrit, gardé pour son compte de démonstration, et `UseSessions()` qui n'appelle plus l'authentification, `RateLimiting:PathPrefix` posé à `/api`. `dotnet build --no-restore` sans avertissement, `dotnet test --no-build` de `HardSlice.Analyzers.Tests` vert.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-167, chaque groupe vert
```

### PB-168 : Dire l'ordre des cycles entre deux modules, et attendre plusieurs connexions sur un verrou

Statut : fait le 12/12/2026, à la demande du mainteneur, sur deux frictions de la mise à niveau de Brenier vers `0.3.0-preview.7`. La CI de `ci/pb-168` (run 48982626938) verte sur chaque groupe, puis `main` poussé. Livré par la prochaine préversion, sans étiquette ni changement de version ici :
- `add-slice` gagne la section « The order of the cycles at start of two modules », avec l'extension `AfterTheDemoDataReset()` du contrat de `DemoData` et son appel par `Reminders`, à laquelle l'étape des commandes récurrentes renvoie. Le commentaire d'`After<TCommand>()` et `docs/item-templates.md` le disent en une phrase. HS012 et la signature d'`After` sont inchangées.
- `WaitUntilAdvisoryLockAwaitedAsync` et `WaitUntilAdvisoryLockOfClassAwaitedAsync` prennent `waiting`, 1 par défaut, après le jeton d'annulation pour que les appels existants compilent. `HoldBeforeCommitTests` le prouve pour les deux aides avec deux connexions en attente, rouge quand l'aide rend la main à la première, et vérifie le refus de 0 et de -1.
- Le message du délai dépassé dit le nombre attendu, le dernier vu et le plus grand vu. Ce dernier s'ajoute au ticket : une connexion qui attend aussi longtemps que l'aide atteint le délai de sa propre commande, 30 secondes aussi, et le dernier compte, lu à la main sur une attente de deux, disait 0 alors qu'une connexion avait attendu.

Ce que Brenier peut retirer : `waiting: 2` dans `CreateRentalTests` ferme la 73. Son `DemoDataSchedule.cs` reste, puisqu'il est la forme que la skill décrit, ce qui ferme la 72.

Hors de ce ticket, repris par PB-169 : la CI de `main` sur le commit précédent, `9934221`, qui ne change que ce fichier, est rouge (run 48976043344, groupe `blank-items`) sur `OutboxPublisherTests.Publishes_each_message_once_when_two_instances_publish_at_the_same_time`, 15 messages publiés sur 24 sans qu'aucun soit repris. Ce n'est pas la cause corrigée par PB-145, qui en laissait un à reprendre. Cause inconnue : ni 25 exécutions du test seul, ni 14 de toute la suite d'intégration du template ne l'ont reproduit en local.

**Contenu**

1. Brenier 72, une consigne. `RecurringSchedule.After<TCommand>()` nomme le type d'une commande, que HS012 refuse quand elle est la slice d'un autre module, alors que l'ordre des cycles au démarrage sert surtout entre deux modules.
    - `add-slice`, à côté d'`After` : entre deux modules, le module qui part en premier expose dans son contrat une extension de `RecurringSchedule`, que l'autre appelle. La forme de Brenier sert d'exemple (`src/Brenier/Features/DemoData/DemoDataSchedule.cs`, `AfterTheDemoDataReset()`), avec les noms du template. Le commentaire d'`After<TCommand>()` dans `RecurringCommand.cs` et `docs/item-templates.md` le disent en une phrase.
    - HS012 et la signature d'`After` ne changent pas : la règle est la bonne, seule la consigne manquait.
2. Brenier 73, un paramètre. `WaitUntilAdvisoryLockAwaitedAsync` de `AppFactory.cs` rend la main dès qu'une connexion attend le verrou, et un test qui lance deux commandes derrière la première ne prouve plus que les trois se sont croisées.
    - Un paramètre facultatif, `waiting`, 1 par défaut : l'aide attend qu'au moins ce nombre de connexions attendent le verrou. De même pour `WaitUntilAdvisoryLockOfClassAwaitedAsync`. Un nombre non positif est refusé.
    - Les appels existants compilent sans changement, ceux qui passent le jeton d'annulation par position compris.
    - Le message du délai dépassé dit le nombre attendu et le dernier nombre vu.
    - `HoldBeforeCommitTests` le prouve avec deux connexions en attente : l'aide ne rend pas la main à la première. `add-aggregate` nomme le paramètre.
3. `CHANGELOG.md`, section `[Unreleased]`, avec la mise à niveau : `AppFactory.cs` et `RecurringCommand.cs` sont des fichiers de l'application, fusionnés en trois voies.

Les critères communs à PB-149 à PB-165 valent ici, sauf la série en file : le ticket pousse sur `ci/pb-168`, attend sa CI, puis pousse `main`. Son statut dit ce que Brenier peut retirer : `waiting: 2` dans `CreateRentalTests` ferme la 73, et son `DemoDataSchedule.cs` reste, puisqu'il est la forme que la skill décrit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-168, chaque groupe vert
```

### PB-169 : Trouver pourquoi deux instances laissent parfois des messages de la boîte d'envoi

Statut : fait le 12/12/2026, demandé par le mainteneur après PB-168. La CI de `ci/pb-169` (run 48994734270) verte sur chaque groupe, puis `main` poussé. Livré par la prochaine préversion, sans étiquette ni changement de version ici :

- **La cause est dans les tests, pas dans la publication.** `AppFactoryTests.Starts_a_host_of_its_own_for_a_factory_that_changes_it_and_for_each_instance_derived_from_a_factory` démarre le vrai `OutboxPublisher` sur la base partagée (`KeepHostedService<OutboxPublisher>()`), puis l'arrête aussitôt. Sans effet après commit dans l'application, ce service ne lit rien. Le groupe `blank-items` en génère (`Members/SendInvitation`) : le service réserve alors jusqu'à dix messages dus de toute la base, dont ceux du test des deux instances, et s'arrête avant de les publier. Ils restent réservés jusqu'à la fin de leur bail, 5 minutes, et les deux instances s'arrêtent sur une réservation vide.
- **Les preuves.** Le journal du run 48976043344 montre, juste après la 24e commande du test, un hôte démarré sans la ligne `AppFactory removed the hosted service OutboxPublisher`, donc avec le service, et arrêté aussitôt. Rejoué en local, 11 tours sur 15 laissent 14 messages publiés sur 24, aucun repris ni échoué, 10 réservés par un autre bail, et 0 sur 15 sans effet dans l'application. Les 15 de la CI supposent que le dixième message du lot venait d'un autre test. Les essais locaux précédents portaient sur le template sans effet, où le défaut ne peut pas se produire. La course n'a pas été revue dans la suite d'origine entière, 12 exécutions avec un effet : la fenêtre y est étroite.
- **Les deux pistes** ne sont pas la cause : ni l'horloge ni la réservation concurrente n'expliquent cet échec. Elles n'ont pas été étudiées plus loin, `EXPLAIN` compris.
- **Correction.** `AppFactory` refuse au démarrage `OutboxPublisher` sur la base partagée dès que l'application a un effet après commit, avec un message qui nomme la base isolée et `PublishOutboxAsync`. `AppFactoryTests` retire les effets de l'application pour ce test. `Refuses_to_keep_the_publisher_of_the_outbox_on_the_shared_database_once_an_after_commit_handler_is_registered` était rouge avant la correction. Sans la correction d'`AppFactoryTests`, le refus rend le défaut certain au lieu d'occasionnel.
- **Le sort de chaque message** accompagne chaque assertion du test des deux instances, prouvé par `Says_what_became_of_each_message_that_the_instances_of_a_test_did_not_publish`. Aucune assertion affaiblie, aucune reprise.
- Aucune application n'a perdu de message : `OutboxProcessor` et `OutboxClaims` ne changent pas. Un test d'application qui garde `OutboxPublisher` sur la base partagée doit prendre une base isolée, ce que dit la mise à niveau de `CHANGELOG.md`.

**Constat**

`OutboxPublisherTests.Publishes_each_message_once_when_two_instances_publish_at_the_same_time` a échoué une fois sur la CI de `main` (run 48976043344, groupe `blank-items`, commit `9934221`, qui ne change que ce fichier) : `published.Count` vaut 15 au lieu de 24. Le contrôle précédent, aucun message repris (`Retried`), est passé. Les 9 autres ont donc fini en échec, repris par l'autre instance, ou n'ont jamais été réservés : le test ne dit pas lequel. La suite est verte sur la CI de `ci/pb-168` (run 48982626938), et ni 25 exécutions du test seul ni 14 de toute la suite d'intégration du template ne l'ont reproduit en local. Ce n'est pas la cause corrigée par PB-145 (deux messages par sonde, un repris).

Le test part dans chaque solution générée et porte sur la garantie de la boîte d'envoi : l'enjeu est de savoir si le défaut est dans le test ou dans `OutboxProcessor.PublishDueAsync` et `OutboxClaims.ClaimAsync`.

**Contenu**

1. Trouver la cause avant de corriger. Deux pistes, aucune vérifiée :
    - L'horloge. `ClaimAsync` ne réserve que `next_attempt_at <= now`, lu sur l'horloge du système. Une horloge qui recule entre l'écriture et la publication, comme une machine de CI qui se resynchronise, laisse les derniers messages écrits hors de toute réservation. À provoquer avec un `FakeTimeProvider` reculé.
    - La réservation concurrente. Une instance s'arrête à la première réservation vide, et `FOR UPDATE SKIP LOCKED` saute les lignes que l'autre verrouille. Chercher un cas où les deux s'arrêtent alors qu'il reste des messages dus, dont celui d'un `LIMIT` dans une sous-requête que PostgreSQL évalue plusieurs fois (lire le plan avec `EXPLAIN`). À provoquer par une boucle sous charge.
2. Corriger là où est la cause, avec un test rouge avant la correction. Si elle est dans la publication, dire dans `CHANGELOG.md` ce qu'une application risquait : un message laissé de côté, que la passe suivante d'`OutboxPublisher` reprend, ou un message perdu.
3. Dans tous les cas, le test dit le sort de chaque message quand il échoue : publiés, repris, échoués, pris par l'autre instance, et jamais réservés avec leur `next_attempt_at`.
4. Si la cause reste introuvable, le dire dans le statut avec ce qui a été essayé, et livrer le point 3 seul. Ni reprise automatique du test, ni assertion affaiblie.
5. `CHANGELOG.md`, section `[Unreleased]`, avec la mise à niveau des fichiers changés.

Les critères communs à PB-149 à PB-165 valent ici, sauf la série en file : le ticket pousse sur `ci/pb-169`, attend sa CI, puis pousse `main`.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-169, chaque groupe vert
```

### PB-170 : Mesurer ce que changent les consignes et les contrôles pour un agent, première version réduite (v0.4)

Statut : fait le 16/12/2026, sur `main` depuis le 17/12/2026, donc public avant l'article. Les 45 runs ont réussi sans régression ni relance, pour 35,99 $ au prix catalogue. Violations de conception après la cinquième tâche : A 12, 9 et 10, B et C 0. Aucun écart net entre B et C, ni entre les trois sur le coût et la durée. Résultats, cas défavorables et limites dans `bench/results/2026-12-16-sonnet-5-5/`. Demandé par le mainteneur le 16/12/2026 pour un article prévu vers le 5 janvier 2027. Le protocole, les cinq tâches, le lanceur et l'outil de mesure sont dans `bench/`. Après un pilote sans aucune violation, le mainteneur a demandé d'enchaîner les tâches, puis donné son accord pour les 45 runs. Rien n'est poussé avant son accord.

Seconde série, demandée par le mainteneur le 17/12/2026 et faite le 18/12/2026 : les mêmes 45 runs avec Claude Haiku 5.5, pour 13,14 $, sur `main` avec son accord. Violations de conception après la cinquième tâche : A 12, 6 et 15, B et C 0. Les consignes suffisent donc pour ce modèle aussi, et rien n'y justifie un niveau de fin de tour plus strict pour un modèle moins cher. Elles doublent à peu près le coût d'une séquence. Trois runs, un de B et deux de C, échouent au même test caché, un instant dont le décalage n'est pas UTC, que ni les consignes ni les contrôles ne couvrent. Le protocole est dans `bench/series/haiku-5-5.md`, les résultats, cas défavorables et limites dans `bench/results/2026-12-17-haiku-5-5/`.

**Constat**

HardSlice n'a aucun chiffre sur son effet : les démonstrations prouvent qu'un agent sait suivre le parcours, pas qu'il ferait moins bien sans. La v0.4 du plan prévoit un protocole A/B/C sur Bookings.

**Contenu**

1. Claude Code seul, `claude-sonnet-5-5`, paquets publiés `0.3.0-preview.7`. Une séquence est l'enchaînement de cinq tâches, chacune sur le code laissé par la précédente. Trois configurations et trois séquences font 45 runs.
2. A, le code généré par HardSlice, sans consignes ni contrôles. B, les consignes sans les contrôles. C, les consignes et les contrôles, tel que généré. `bench/configs/` documente chaque retrait et prouve que le code C# reste le même.
3. Des tests cachés, par l'API HTTP, rouges sur l'application de départ et verts sur une référence cumulée. Après chaque tâche, ceux de toutes les tâches livrées : l'échec de la tâche et la régression d'une tâche passée sont comptés à part.
4. Le critère principal est le total de violations de conception après la cinquième tâche, compté avec le même outil dans les trois configurations. Les règles de forme, les réussites, les régressions, le coût, la durée et la duplication entre slices, exploratoire, sont donnés à côté.
5. Chaque run dans un conteneur neuf, sans lien avec la machine ni avec ce dépôt. Une panne d'infrastructure est la seule raison de relancer un run.
6. Résultats par séquence, cas défavorables et limites compris. Aucune règle, aucun gabarit ni paquet ne change pour améliorer le résultat : une friction trouvée devient un ticket.

**Acceptation**

```text
python3 bench/run.py witness <dossier>    l'agent ne voit que son application
python3 bench/run.py reference <dossier>  la référence cumulée passe les tests cachés et le contrôle de C à chaque étape
python3 bench/run.py run <dossier>        45 runs terminés et notés
python3 bench/analyze.py <dossier>/runs   les tableaux de résultats
```

### PB-171 : Les hooks d'édition ne voient plus les modifications de Claude Code

Statut : sans objet depuis le 18/12/2026, les hooks étant retirés (PB-178). Trouvé le 16/12/2026 par l'essai pilote de PB-170. Le point 1 est mesuré sur les 45 runs : 125 modifications sur 127 sont passées par le shell, dont les 34 de la configuration C, où les hooks d'édition n'ont jamais tourné. Le hook de fin a contrôlé 15 fins de tâche et n'en a refusé aucune.

**Constat**

Claude Code `2.1.348` avec `claude-sonnet-5-5` écrit ses modifications par un script Python lancé dans Bash. Sur les trois runs du pilote, cinq modifications sont passées par le shell et une seule par `Write`, dans la configuration B. Dans la configuration C, les hooks `PreToolUse` et `PostToolUse` sur `Edit|Write` n'ont donc jamais tourné. Seul le hook de fin a contrôlé le travail, en 36 secondes. La limite est documentée dans `docs/agent-loop.md`, mais comme une exception.

**Contenu**

1. Mesurer sur les 45 runs la part des modifications qui passent par le shell, et le nombre de fins de tâche refusées.
2. Étudier un contrôle après chaque commande Bash qui a changé un fichier suivi, avec son coût en durée, et la protection des fichiers protégés par le même chemin. Ce contrôle attend PB-172 à PB-175 et ne doit pas alourdir la boucle qu'ils raccourcissent (arbitrage 36).
3. Corriger `docs/agent-loop.md` selon ce qui est mesuré.

### Arbitrage du 16/12/2026 : le poids des contrôles en fin de tour

Le mainteneur, le 16/12/2026, pendant les runs de PB-170 : les tests lancés à chaque fois prennent trop de temps, et sans un bon compromis HardSlice devient un poids au lieu d'un avantage. Il a demandé les tickets qui traitent ce point.

36. **Des contrôles qui ne refont rien et qui tiennent leur budget (PB-172 à PB-175).**
    1. Mesuré le 16/12/2026 dans les transcripts de Claude Code de Brenier Demo Location, d'Ottawa vs Gatineau et de Ghostline, toutes versions confondues, sur ce VPS partagé : 609 fins de tour, 15,3 h passées dans le hook de fin, dont 478 fins de plus de 30 s. 20 ont refusé la fin, soit 3 %. Le budget écrit dans `docs/agent-loop.md` est de 60 s.
    2. Ce que les 20 refus ont attrapé : 10 par une étape rapide (4 marqueurs `TODO(hardslice):`, 3 erreurs de compilation, 3 tests unitaires), 8 par un test d'intégration, 1 par la limite inotify de la machine, 1 sans cause lisible dans le message tronqué. Plusieurs sont des relances du même échec.
    3. Le travail refait : dans les 15 runs de la configuration C de PB-170, l'agent a lancé lui-même `scripts/check.sh`, puis n'a plus rien changé dans l'application. Le hook de fin a tout relancé, 22 à 44 s par run. Seul le hook enregistre une vérification passée, ce que PB-150 laissait ouvert.
    4. Depuis la mise à niveau de Brenier vers `0.3.0-preview.7`, sur 28 fins de tour, la médiane est de 0,9 s, grâce au saut de PB-147. Les 7 fins qui ont lancé une vérification ont chacune dépassé 120 s.
    5. Les options.
       - Option A : garder la boucle de `0.3.0-preview.7`.
       - Option B : ne plus lancer de test d'intégration en fin de tour. C'est l'option C de l'arbitrage 34, écartée le 11/12/2026. Elle est la plus rapide, mais 8 des 20 refus seraient passés.
       - Option C : ne jamais refaire ce qui vient de passer, donner à l'agent la même vérification ciblée que le hook, et tenir un plafond de durée. Au-delà, les tests d'intégration sont reportés à la CI, et le hook le dit.
    6. Orientation : C. Les règles, le build, les tests unitaires et les tests d'architecture restent à chaque fin de tour. Les tests d'intégration y restent tant qu'ils tiennent dans le plafond. Ce que C perd : une régression d'intégration au-delà du plafond n'est vue que par la CI. Le mainteneur peut encore changer le plafond et le réglage par défaut avant PB-174.
    7. Rien de cette série ne commence avant la fin des 45 runs de PB-170, pour ne pas charger la machine qui les mesure. Elle passe avant une éventuelle série du benchmark sur un autre modèle.
    8. Le 17/12/2026, le mainteneur choisit trois niveaux de contrôle en fin de tour, pour adapter HardSlice au modèle et au projet : `light`, `standard` par défaut et `strict`. Il proposait d'abord de pouvoir couper les règles au build. Écarté avec son accord : elles ajoutent environ 0,2 s à un build incrémental, alors que les tests d'intégration de Brenier prennent près de deux minutes. PB-174 n'a livré que le plafond, parce que la file avait donné à son agent le texte d'avant ce choix : PB-176 livre les niveaux.
    9. Le même jour, après les mesures de PB-175, le mainteneur retient la première suite proposée : en `standard`, reporter d'abord à la CI les tests hors de tout module, garder ceux des modules changés et de leurs lecteurs, et sortir de l'état à froid (PB-176). PB-177 mesure le résultat.

### PB-172 : Ne pas relancer en fin de tour la vérification que l'agent vient de passer

Statut : fait le 17/12/2026, la CI de la série verte sur `main` le 17/12/2026 (run 50080100276), poussée par le mainteneur. Arbitrage 36, point 3, option C validée par le mainteneur le 17/12/2026. Premier de la série, sans perte de contrôle. Livré par la prochaine préversion, sans étiquette ni changement de version ici :
- `dotnet hardslice check` enregistre la vérification complète qui passe, ou l'oublie quand elle échoue, qui que soit celui qui la lance. Sur un clone de Brenier amené à la version de ce commit, `scripts/check.sh` a pris 229 s, puis la fin de tour 0,6 s, trois fois de suite, sans build ni test, et le commit 0,9 s.
- Une vérification ciblée passée a son propre enregistrement, avec l'empreinte de la vérification complète qu'elle complète. Une vérification complète qui échoue ensuite sur les mêmes fichiers l'oublie : un test d'intégration que la ciblée laisse de côté ne peut pas échouer à la main puis passer en fin de tour. En contrepartie, la fin de tour qui suit un `check` en échec est complète, sauf si l'agent a relancé `check` avec succès.
- Le hook pre-commit lance `scripts/check.sh --commit`, nouveau mode des deux scripts et de `check`, puisque `check` sans argument relance toujours tout. Passer par le script restaure l'outil : sans lui, `dotnet hardslice` sort avec `0` et le commit passerait sans vérification.
- Ajouté au ticket : un fichier suivi supprimé n'a plus de ligne dans l'empreinte, et le hook pre-commit retire les variables que git donne à ses hooks. Sans cela, `git add` d'une suppression, ou `git commit -a`, changeait l'empreinte et relançait la vérification au commit.
- Limite : un agent dont le bac à sable n'écrit que dans la solution, comme Codex par défaut, ne peut pas enregistrer sa vérification, et le hook de fin la relance (`docs/agent-loop.md`).

**Résultat observable**

Quand l'agent a passé `scripts/check.sh` et que rien de ce qu'elle lit n'a changé depuis, la fin de tour répond en quelques secondes, sans build ni test.

**Périmètre**

- `dotnet hardslice check`, lancé par l'agent, un humain ou le hook pre-commit, enregistre la vérification complète passée dans `PassedCheck`, avec l'empreinte lue avant et après elle. Un fichier changé pendant la vérification empêche l'enregistrement, comme pour le hook.
- Une vérification ciblée qui passe est retenue à part, pour sa seule empreinte : la fin suivante sans changement ne la relance pas. Elle ne compte jamais comme une vérification complète.
- Le hook pre-commit saute la vérification quand une vérification complète est passée sur la même empreinte. La CI reste toujours complète.
- `check` lancé à la main relance toujours tout.

**Cas vérifiés**

- `check` passe, rien ne change : la fin de tour ne lance aucune commande `dotnet`.
- `check` passe, un fichier C# d'un module change : la fin de tour lance la vérification ciblée.
- `check` échoue : rien n'est enregistré, et la fin de tour relance la vérification.
- Une vérification ciblée passée n'évite pas la vérification complète du commit.
- Hors de git, ou sans dossier d'état accessible en écriture, `check` garde son verdict et son code de sortie.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-hooks
fin de tour après un check passé, sur un clone de Brenier : 5 s au plus
```

### PB-173 : Donner à l'agent la vérification ciblée du hook

Statut : fait le 17/12/2026, la CI de la série verte sur `main` le 17/12/2026 (run 50080100276), poussée par le mainteneur. Arbitrage 36, point 5, option C validée par le mainteneur le 17/12/2026. Livré par la prochaine préversion, sans étiquette ni changement de version ici :
- `check --changed` et le hook de fin de tour prennent la même décision par le même code (`PassedCheck.Plan`) : rien quand une vérification est déjà passée sur les mêmes fichiers, la vérification ciblée quand seuls des dossiers de module ont changé, la vérification complète sinon, donc aussi hors de git ou tant qu'aucune vérification complète n'est passée. La première ligne dit laquelle tourne.
- Les consignes générées (`AGENTS.md`, `.claude/CLAUDE.md`, `.github/copilot-instructions.md`, `GEMINI.md`, les six skills et les fiches de règles) demandent `--changed`, et disent à l'agent de ne pas lancer la vérification complète en plus. `check --build` et la vérification ciblée n'affichent plus que seule la vérification complète décide que le travail est fini : ce texte aurait renvoyé l'agent à la vérification complète.
- Le message dit « The full check runs before the commit. » seulement quand git lancerait `.githooks/pre-commit` de la solution : `core.hooksPath` désigne son dossier `.githooks`, et le fichier est là et exécutable. Sinon il dit « The full check runs in CI. ». Un autre gestionnaire de hooks qui appellerait ce fichier n'est pas reconnu, et le message parle alors de la CI.
- Ce que cela change pour l'agent : il peut rendre la main sur une vérification ciblée. Une régression d'intégration dans un module qui ne lit pas le module changé n'est vue qu'au commit, quand le hook pre-commit est actif, ou en CI.

**Constat**

Le `AGENTS.md` généré dit que le travail n'est pas fini tant que `scripts/check.sh` échoue. L'agent lance donc la vérification complète lui-même, plusieurs fois par tâche, alors que le hook sait n'en lancer qu'une partie. Le message du hook dit aussi « The full check runs before the commit », ce qui est faux quand personne n'a activé `.githooks/pre-commit`, comme dans Brenier et Ottawa vs Gatineau.

**Périmètre**

- `dotnet hardslice check --changed` et `scripts/check.sh --changed` : la portée que le hook calcule déjà (`ModuleScope`), avec le même repli sur la vérification complète. Passée, elle évite la même vérification en fin de tour (PB-172).
- `AGENTS.md`, les skills et les autres consignes générées demandent `--changed` pendant le travail, et disent où tourne la vérification complète.
- Le message du hook dit que la vérification complète tourne avant le commit seulement quand le hook pre-commit est actif, sinon qu'elle tourne en CI.

**Cas vérifiés**

- Un changement dans un module lance les mêmes tests par `--changed` et par le hook.
- Un changement dans `Shared/` ou un fichier de build lance la vérification complète par `--changed`.
- Le message diffère selon que `core.hooksPath` désigne `.githooks` ou non.
- Le `AGENTS.md` généré reste sous 150 lignes.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-173, chaque groupe vert
```

### PB-174 : Tenir un plafond de durée en fin de tour

Statut : fait le 17/12/2026, la CI de la série verte sur `main` le 17/12/2026 (run 50080100276), poussée par le mainteneur. La sonde du groupe `upgrade` vérifie maintenant que la mise à niveau apporte le réglage. Les trois niveaux choisis le même jour par le mainteneur ne sont pas dans ce ticket, voir PB-176. Arbitrage 36, points 5 et 6, option C validée par le mainteneur le 17/12/2026 avec un plafond de 60 s par défaut. Livré par la prochaine préversion, sans étiquette ni changement de version ici :
- Le réglage est `endOfTurn.maxSeconds` de `hardslice.json` : un nombre de secondes, `0` pour ne lancer aucun test d'intégration en fin de tour, `"unlimited"` pour les lancer toujours. Absent, il vaut 60. Les analyseurs acceptent la clé, les tests d'architecture refusent toute autre valeur.
- Le plafond vaut aussi pour `check --changed`, qui prend la décision du hook (PB-173) : sinon l'agent attendrait lui-même les minutes que le hook ne prend plus. `check`, `check --commit` et la CI n'ont pas de plafond.
- La durée de chaque module vient du rapport TRX de xUnit v3, demandé à chaque passage qui réussit. Un projet qui donne ses propres `TestingPlatformCommandLineArguments` à ses tests n'est pas mesuré, pour ne pas passer deux fois la même option.
- La réduction aux modules changés vaut aussi quand la vérification complète est prévue, par exemple pour une slice et sa migration. Sans vérification complète passée, git dit quels modules ont changé depuis le dernier commit : sans cela, un clone sans hook pre-commit, comme Brenier, n'aurait plus lancé aucun test d'intégration jusqu'au bout.
- Ajouté au ticket : des tests arrêtés au plafond laissent la place, la fois suivante, à ceux des seuls modules changés, qui démarrent toujours faute de mesure. Une première exécution lente ne les écarte donc pas pour de bon.
- Ajouté au ticket : une vérification réduite par le plafond n'est jamais enregistrée comme passée, mais elle est retenue à part. La fin suivante sans changement ne refait pas les mêmes étapes et redit quels tests n'ont pas tourné.
- L'arrêt tue l'arbre de processus. Le `--timeout` de la plateforme de test a été essayé et écarté : il attend un test qui ignore son annulation, 127 s pour une limite de 25 s. Ryuk retire ensuite les conteneurs, en une quinzaine de secondes. Limite : là où Ryuk est désactivé, ils restent.
- Limite : Copilot CLI n'a pas de message pour l'utilisateur. Seul `check --changed` y nomme les tests laissés de côté.

**Résultat observable**

Une fin de tour ne fait plus attendre plusieurs minutes. Le build avec les règles, les tests unitaires et les tests d'architecture tournent toujours. Les tests d'intégration tournent s'ils tiennent dans le plafond, 60 s par défaut pour toute la vérification. Sinon ils sont reportés à la CI, et le hook le dit à l'utilisateur.

**Périmètre**

- Un réglage dans `hardslice.json`, qui reste protégé : le plafond en secondes, une valeur qui ne lance aucun test d'intégration en fin de tour, et une qui les lance toujours sans plafond. Absent, il vaut 60 s.
- La durée des tests d'intégration de chaque module est retenue à chaque passage. Quand la portée prévue dépasse le plafond, le hook la réduit d'abord aux modules changés, sans leurs lecteurs, puis la reporte.
- Sans durée connue, les tests d'intégration démarrent et sont arrêtés au plafond. Cet arrêt n'est ni un échec, ni une vérification passée.
- Le message nomme les modules dont les tests d'intégration n'ont pas tourné et donne la commande qui les lance.
- Les conteneurs de test sont retirés après un arrêt au plafond.

**Cas vérifiés**

- Une erreur de règle, de compilation, de test unitaire, de test d'architecture ou un marqueur restant refuse toujours la fin, quel que soit le réglage.
- Un test d'intégration qui échoue avant le plafond refuse la fin.
- Au plafond, la fin est acceptée, le message nomme les modules, et rien n'est enregistré comme passé.
- Une solution sans le réglage reçoit le plafond par défaut après `dotnet hardslice upgrade`, et `CHANGELOG.md` le dit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
CI de ci/pb-174, chaque groupe vert
```

### PB-175 : Mesurer la nouvelle boucle sur Brenier, puis décider de la préversion

Statut : fait le 17/12/2026, la CI de la série verte sur `main` le 17/12/2026 (run 50080100276), poussée par le mainteneur. **Un critère manque, donc la préversion ne part pas en l'état**, sans étiquette ni changement de version. Les mesures sont dans [la boucle de vérification](../performance/check-loop.md), section « PB-172 à PB-174 » :
- Tenu : la fin de tour après un check passé prend 0,6 à 1,0 s, contre 62 à 149 s avant.
- Tenu après une vérification complète passée en local : 31,0 s en médiane quand `Rentals` a changé, contre 67,5 s, et 28,4 s quand `Shared/` a changé, contre 146,3 s.
- **Manqué à froid** : 61,0 et 61,2 s en médiane, au-dessus de 60 s à chacune des 11 exécutions. C'est l'état d'une solution après sa mise à niveau, et l'état ordinaire de Brenier, dont le hook pre-commit n'est pas activé.
- Tenu : 61,4 s au plus, pour une limite de 90 s dans tous les cas.
- Tenu : le marqueur, l'erreur de compilation, la violation de règle, le test unitaire et les deux erreurs de structure refusent la fin, 6 sur 6.
- Les trois erreurs de test d'intégration ne sont plus vues qu'à la vérification complète, alors que `0.3.0-preview.7` les refusait en fin de tour. Aucune des 26 fins de tour n'a mené un test d'intégration à un verdict : les tests hors de tout module accompagnent toujours la portée et ne tiennent pas dans ce qui reste du plafond. Sur Brenier, l'option C se comporte comme l'option B.
- Suite proposée, au choix du mainteneur : laisser d'abord à la CI les tests hors de tout module, garder les modules changés et leurs lecteurs, et sortir de l'état à froid (recommandée, environ 50 s d'après les mesures, à vérifier). Ou relever le plafond de Brenier à 90 s. Ou prendre l'option B de l'arbitrage 36, `endOfTurn.maxSeconds: 0`.
- Vérifié en local : `dotnet build`, `dotnet test` complet et les neuf groupes de `scripts/test-template.sh`. Le groupe `upgrade` était rouge : sa sonde attendait les seules instructions de Copilot à fusionner depuis `0.3.0-preview.4`, alors que PB-173 a aussi changé `GEMINI.md`. Sonde corrigée, groupe relancé seul.

**Contenu**

1. Sur un clone de Brenier hors de son dépôt, mesurer avant et après : la fin de tour après un check passé, celle qui a changé `Rentals`, celle qui a changé `Shared/`, en CPU et en durée murale, avec la méthode de `docs/performance/check-loop.md`.
2. Séparer le temps de chaque étape, pour savoir ce qui pèse encore.
3. Rejouer sur le clone une erreur de chaque sorte de l'arbitrage 36, point 2, et dire laquelle est vue en fin de tour et laquelle seulement en CI.
4. Écrire les résultats dans `docs/performance/check-loop.md`, même défavorables.

**Critères de décision**

- Fin de tour après un check passé : 5 s au plus.
- Fin de tour qui a changé du code : 60 s au plus en médiane, 90 s au plus dans tous les cas, sur une machine peu chargée.
- Aucune erreur de règle, de compilation, de test unitaire ou de test d'architecture n'échappe à la fin de tour.
- Si un critère manque, la préversion ne part pas : le ticket dit lequel et propose la suite, dont l'option B de l'arbitrage 36. L'étiquette attend l'accord du mainteneur.

### PB-176 : Choisir ce que l'agent attend en fin de tour, en trois niveaux

Statut : terminé le 17/12/2026, en local. **La CI reste à lancer**, à la fin de la série, après PB-177, avec l'accord du mainteneur. Arbitrage 36, points 8 et 9, validé par le mainteneur le 17/12/2026.

- Niveaux : `endOfTurn.level` de `hardslice.json`, `light`, `standard` ou `strict`, et l'option `--end-of-turn` de `dotnet new hardslice-api`. Le template n'écrit que `"level": "standard"`, sans `maxSeconds`, pour qu'une mise à niveau n'ajoute jamais un plafond à une solution `light` ou `strict`, qui le refusent.
- Réglage invalide : toute vérification sauf `--build` s'arrête avant le build, `check` sans argument compris. Comme le fichier est protégé, l'agent reçoit l'erreur une fois dans la session, puis rend la main.
- `light` laisse passer jusqu'à la CI les six règles que seuls les tests d'architecture signalent : HS001, HS012, HS013, HS014, HS017 et HS018. Leur sévérité ne change pas. `docs/agent-loop.md`, `CHANGELOG.md` et l'option du template le disent.
- Portée en `standard` : sans les tests hors de tout module, puis les seuls modules changés, puis aucun. Après un changement de `Shared/`, tous les modules tournent sans les tests hors de tout module quand chacun a été mesuré et qu'ils tiennent.
- Sortie de l'état à froid : tous les tests partent une fois, sont arrêtés, puis la fin suivante lance ceux des modules changés et de leurs lecteurs. La première fin de tour à froid reste donc sans verdict d'intégration quand tout ne tient pas. Une portée arrêtée n'est pas relancée dans un temps égal ou plus court pendant un jour. La plus petite a un second essai, et la première mesure efface les arrêts d'avant, pour l'image à télécharger.
- Temps de l'arrêt : 3 s sont gardées dans le plafond.
- Message : il dit le niveau dès que des tests n'ont pas tourné, vérification ciblée comprise. Quand tout a tourné, il reste `HardSlice: the check passed.`
- Vérifié en local : `dotnet build`, `dotnet test` complet (2 027 tests) et `scripts/test-template.sh --only sample-hooks`, qui crée aussi une solution en `light` et une en `strict` et y passe `check`. Sur l'application d'exemple, la fin de tour en `light` a pris 7 s, et un test trop long a été arrêté en 61 s pour un plafond de 64 s.
- Corrigé après relecture, puis vérifié en local par `dotnet test` et le groupe `sample-hooks` : un essai arrêté plus tôt n'efface plus le plus long, sans quoi deux temps restants qui alternent relançaient les mêmes tests sans fin. `hardslice.json` entre toujours dans l'empreinte, même ignoré par git, pour qu'un réglage invalide arrête la vérification après un succès retenu. Une vérification ciblée réduite nomme aussi les modules qu'elle n'avait pas prévus.
- Vérifié ensuite par PB-177 : les durées sur Brenier et les neuf groupes de `scripts/test-template.sh`, dont `upgrade`, où l'attente sur `endOfTurn` a changé.

**Résultat observable**

Le mainteneur choisit ce que l'agent attend avant de rendre la main, à la création de la solution ou plus tard dans `hardslice.json`. En `standard`, une fin de tour qui a changé un module voit de nouveau les erreurs d'intégration de ce module et de ses lecteurs, dans 60 s.

| Niveau | Ce qui tourne en fin de tour |
|---|---|
| `light` | le build avec les règles et la recherche des marqueurs `TODO(hardslice):`, aucun test |
| `standard`, par défaut | en plus, les tests unitaires, les tests d'architecture, les autres projets de tests, puis les tests d'intégration qui tiennent dans le plafond |
| `strict` | la vérification ciblée ou complète d'avant PB-174, sans plafond |

**Périmètre, les niveaux**

- `endOfTurn.level` de `hardslice.json`, par exemple `"endOfTurn": { "level": "standard", "maxSeconds": 60 }`. Absent, il vaut `standard`.
- `maxSeconds` devient facultatif et ne vaut que pour `standard`. `0` y garde son sens, aucun test d'intégration. `"unlimited"` disparaît au profit de `strict` : aucune version publiée ne l'a connu, donc aucune compatibilité à garder.
- `maxSeconds` avec un autre niveau que `standard`, ou un niveau inconnu, donne une erreur claire. L'outil la donne lui-même : en `light`, les tests d'architecture qui valident le fichier ne tournent pas en fin de tour.
- Une option de `dotnet new hardslice-api` choisit le niveau à la création, par exemple `--end-of-turn light`. `dotnet hardslice upgrade` garde le niveau de la solution.
- `check --changed` suit le niveau, comme le hook. `check`, `check --commit` et la CI restent complets à tous les niveaux.
- `hardslice.json` reste protégé : un humain change le niveau, jamais un agent. Aucun niveau ne change la sévérité d'une règle.
- Le message de fin dit le niveau, ce qui n'a pas tourné et la commande qui le lance.
- Les consignes générées disent en une ou deux lignes où se lit le niveau, et que l'agent lance toujours les tests qu'il a écrits ou changés.
- `docs/agent-loop.md` décrit les trois niveaux, ce que chacun laisse passer jusqu'à la CI et comment en changer. Il les présente comme un choix : rien ne prouve encore qu'un modèle moins cher a besoin de `strict`.

**Périmètre, la portée en `standard`**

- Quand la portée prévue ne tient pas dans le plafond, la réduire dans cet ordre : sans les tests hors de tout module, puis les seuls modules changés, puis aucun test d'intégration. Aujourd'hui, les tests hors de tout module accompagnent chaque portée, et sur Brenier plus aucun test d'intégration n'aboutit (PB-175).
- Sans vérification complète passée, les modules changés que donne git sont complétés de leurs lecteurs.
- Des tests arrêtés au plafond ne sont pas relancés à chaque fin de tour dans un temps égal ou plus court : c'est l'état à froid de PB-175, 61 s pour aucun verdict. Une première exécution lente, qui télécharge l'image de la base, ne doit pas pour autant les écarter pour de bon.
- Le temps de l'arrêt est compris dans le plafond.

**Cas vérifiés**

- À chaque niveau, une erreur de règle, une erreur de compilation ou un marqueur restant refuse la fin.
- En `light`, aucun `dotnet test` ne part, Docker n'est pas interrogé, et le message dit que les tests n'ont pas tourné.
- En `standard`, un test unitaire, d'architecture ou d'intégration qui échoue avant le plafond refuse la fin. Le message nomme aussi les tests hors de tout module quand ils sont laissés de côté.
- En `strict`, la fin de tour lance ce qu'elle lançait avant PB-174.
- Une vérification `light`, ou `standard` réduite, n'est jamais retenue comme une vérification complète. Passer à un niveau plus élevé relance ce qui manquait, même sans autre changement.
- `check --changed` et le hook lancent la même chose au même niveau.
- Une solution créée à chaque niveau passe `check`, et une solution existante reçoit `standard` après la mise à niveau. `CHANGELOG.md` le dit.

**Acceptation**

```text
dotnet build --no-restore && dotnet test --no-build
scripts/test-template.sh --only sample-hooks
```

La CI complète vient à la fin de la série, après PB-177, avec l'accord du mainteneur.

### PB-177 : Mesurer les trois niveaux sur Brenier, puis décider de la préversion

Statut : terminé le 17/12/2026. **Tous les critères de décision sont tenus.** La série est poussée sur `main` par le mainteneur, la CI verte le 17/12/2026 (runs 50161399192 et 50161390088), correctif de relecture de PB-176 compris, dont les durées ne sont pas remesurées. Le 18/12/2026, avec l'accord du mainteneur donné le 17/12/2026 : commit de version de `0.3.0-preview.8` sur `main`, `Directory.Build.props`, les lignes d'installation, les liens des README à l'étiquette `v0.3.0-preview.8`, le paragraphe « Status and limitations » du README et la section de `CHANGELOG.md` datée du 18/12/2026. `AnalyzerReleases.Unshipped.md` ne tenait aucune règle. L'étiquette a suivi la CI verte de ce commit. Le mainteneur a annulé la publication le 18/12/2026, avant NuGet : **`0.3.0-preview.8` n'existe sur NuGet.org pour aucun paquet**, seule son étiquette reste. `main` revient à `0.3.0-preview.7`, dernière version publiée, et la suite est en PB-178.

Mesures sur trois clones de Brenier, un par niveau, avec les paquets du commit 27ba252. Le détail est dans [check-loop.md](../performance/check-loop.md).

| Critère | Mesure | Tenu |
|---|---|---|
| Après un check passé, 5 s au plus | 1,8 s au plus, aux trois niveaux | oui |
| `light`, 15 s au plus en médiane | 8,0 s pour `Rentals`, 10,4 s pour `Shared/`, 9,0 s et 11,6 s à froid | oui |
| `standard`, 60 s au plus en médiane | 50,2 s pour `Rentals`, 32,3 s pour `Shared/`, 56,7 s et 58,2 s à froid | oui, de peu à froid |
| `standard`, 90 s au plus | 60,2 s au plus sur 66 fins de tour | oui |
| `standard`, `Rentals` changé : erreurs du module et de son lecteur refusées | 10 sur 10 après un check complet passé | oui, pas toujours à froid |
| Aucune erreur de règle, de compilation ou de marqueur n'échappe | 9 sur 9 refusées, aux trois niveaux | oui |
| `standard` et `strict` : aucune erreur de test unitaire ou d'architecture n'échappe | 6 sur 6 refusées | oui |

- À froid, sans check complet passé, la première fin de tour en `standard` n'a refusé qu'une erreur d'intégration sur huit. Les suivantes refusent en général, mais une série sur quatre s'est arrêtée à la deuxième fin sans verdict. PB-176 l'annonce, et le critère ne précise pas cet état.
- Une erreur d'intégration causée par un changement de `Shared/` n'est vue qu'en `strict` et par la vérification complète : en `standard`, aucun test d'intégration n'a tenu dans le plafond après ce changement.
- `strict` a pris 69,8 s pour `Rentals`, 137,4 s pour `Shared/`, 194,4 s et 182,5 s à froid.
- Défaut trouvé, non corrigé ici : `TestDurations.KeepStopped` remplace le temps retenu par le dernier, même plus court. Des tests arrêtés à 23 s puis à 17 s sont donc repartis pour 22 s, contre la règle de PB-176. Cela coûte une vingtaine de secondes à une fin de tour à froid, sans dépasser le plafond. Suite proposée : garder le plus long des deux temps, avec un test qui échoue avant la correction.
- Vérifié en local : `dotnet build`, `dotnet test` complet (2 027 tests) et les neuf groupes de `scripts/test-template.sh`.

**Contenu**

1. Sur un clone de Brenier hors de son dépôt, mesurer la fin de tour aux trois niveaux, avec la méthode de PB-175 : après un check passé, `Rentals` changé, `Shared/` changé, et les deux derniers à froid.
2. Rejouer aux trois niveaux chaque erreur de PB-175, et dire à quel moment chacune est vue.
3. Lancer en local `dotnet build`, `dotnet test` et les neuf groupes de `scripts/test-template.sh`.
4. Écrire les résultats dans `docs/performance/check-loop.md`, même défavorables.

**Critères de décision**

- Fin de tour après un check passé : 5 s au plus, à tous les niveaux.
- `light` : 15 s au plus en médiane.
- `standard` : 60 s au plus en médiane, à froid compris, et 90 s au plus dans tous les cas, sur une machine peu chargée.
- `standard`, `Rentals` changé : l'erreur d'intégration du module et celle de son lecteur refusent la fin.
- À chaque niveau, aucune erreur de règle, de compilation ou de marqueur n'échappe à la fin de tour. En `standard` et en `strict`, aucune erreur de test unitaire ou d'architecture non plus.
- Si un critère manque, le ticket dit lequel et propose la suite. Pousser la série, lancer la CI et préparer `0.3.0-preview.8` attendent l'accord du mainteneur.

### Arbitrage du 18/12/2026 : ce que HardSlice garde et ce qu'il retire

Le mainteneur, après les deux séries du benchmark et avant la publication de `0.3.0-preview.8` : « Je veux vraiment faire un framework qui est très utile et qui ne fait pas de trucs qui ne servent à rien, qui prennent du temps et qui rajoute de la friction. » Il a annulé cette préversion et demandé une version qui améliore l'expérience en enlevant ce qui est inutile.

37. **Aucun hook d'agent, un contrôle avant le commit, tout en CI (PB-178 à PB-181).**
    1. Le hook de fin de tour, dans les sessions de Claude sur trois projets réels (Brenier, Ottawa, Ghostline) : 627 exécutions, environ 15,6 heures d'attente. Médiane de 76 s sur Brenier, 63 s sur Ottawa. 20 refus : 13 pour des tests en échec, 4 pour des marqueurs, 3 pour une compilation, **aucun pour une règle HardSlice**. 28 exécutions ont fini avec le code 1 sans message, cause non étudiée. L'essentiel de cette attente date d'avant `0.3.0-preview.7`, plus rapide.
    2. Le hook après édition : 185 refus pour 292 éditions de fichiers C#, dont 118 erreurs de compilation ou de xUnit, 35 diagnostics HS015 ou HS004, tous passagers, et 32 marqueurs. Il signale surtout un changement en cours.
    3. Le hook avant édition : aucun refus réel dans ces projets, ni dans les 90 runs du benchmark.
    4. Ce que le benchmark montre : les violations de conception tombent de 33 à 0 dans la série avec Haiku, et de 31 à 0 dans celle avec Sonnet, avec les consignes et les skills (configuration B), et restent à 0 avec les contrôles en plus (configuration C). Les contrôles n'y ont rien ajouté de mesurable. Les skills seules n'ont pas été testées.
    5. Les agents lancent déjà la vérification eux-mêmes : 318 fois par un script, 110 fois par `check --build`.
    6. Gardé : les règles dans le build, les templates, les skills, `AGENTS.md`, `check --build` pendant le travail, `check --changed` une fois avant le commit, le hook pre-commit facultatif, la CI complète et sa protection des fichiers qui portent les règles.
    7. Retiré : les hooks des trois CLI, les trois niveaux de PB-176 et le plafond de PB-174, jamais publiés, et la protection des réglages d'agents.
    8. Ce que l'on perd : un agent qui rend la main sans lancer la vérification n'est plus relancé. La CI le refuse ensuite.

### PB-178 : Retirer les hooks, les trois niveaux et le plafond

Statut : terminé le 18/12/2026. Arbitrage 37.

- `.claude/settings.json`, `.codex/hooks.json` et `.github/hooks/hardslice.json` ne sont plus générés. `dotnet hardslice hook` ne fait rien et sort avec le code `0`, pour une solution pas encore mise à niveau.
- `dotnet hardslice upgrade` enlève les hooks de HardSlice de ces trois fichiers, garde ce que l'application y a ajouté et supprime un fichier qui ne tenait rien d'autre.
- Les fichiers protégés ne comprennent plus les réglages des agents : restent `.claude/skills/`, `.claude/CLAUDE.md` et `.agents/skills/`, que la mise à niveau réécrit.
- `AGENTS.md` et les six skills demandent une seule vérification, quand toute la tâche est finie. Chaque skill demandait la sienne, donc un enchaînement `add-module`, `add-aggregate`, `add-slice` en lançait trois.
- Piste laissée de côté, puis prise par PB-182 : `check --changed` lançait la vérification complète tant qu'aucune n'était passée dans le dossier, ce que payait chaque nouveau worktree.

### PB-179 : Ramener les dates en UTC à un seul endroit

Statut : terminé le 18/12/2026. Arbitrage 37. `UtcParametersInterceptor`, que `AppDbContext` s'ajoute lui-même, envoie tout `DateTimeOffset` en UTC, et `UtcParametersTests` échoue sans lui.

Dans la série du benchmark avec Haiku, trois échecs viennent du même défaut : une date reçue avec un décalage autre que UTC, comme `+05:00`, fait répondre 500, Npgsql n'écrivant que de l'UTC dans `timestamp with time zone`. Le code généré convertit en un seul endroit, avec un test qui envoie un décalage autre que UTC.

### PB-180 : Raccourcir les consignes et les skills

Statut : terminé le 18/12/2026. Arbitrage 37. Les six skills chargeaient environ 28 400 mots, dont 11 600 pour `add-slice` seule. `SKILL.md` ne garde que les étapes et les cas courants (9 800 mots, dont 4 600 pour `add-slice`). Chaque cas rare a sa fiche dans `references/`, lue seulement quand la tâche le demande, et aucune consigne n'est supprimée. L'effet sur le coût et sur les erreurs n'est pas mesuré : proposer au mainteneur une série du benchmark.

### PB-181 : Préparer `0.3.0-preview.9`

Statut : terminé, `0.3.0-preview.9` publiée le 19/12/2026 avec l'accord du mainteneur, avec PB-182 à PB-184 (arbitrage 38), PB-185 et PB-186 (arbitrage 39). Étiquette sur `5c65258`, CI 50403006850 et publication 50406690553 vertes, paquets vérifiés depuis NuGet.org par `scripts/verify-published.sh`, prerelease GitHub créée.

### Arbitrage du 18/12/2026 : trois points à solidifier avant l'étiquette

La version était prête et verte. Le mainteneur a préféré y mettre d'abord trois améliorations que la conclusion du benchmark laissait ouvertes.

38. **Une première vérification ciblée, un `AGENTS.md` court, des règles justifiées (PB-182 à PB-184).** Le numéro reste `0.3.0-preview.9`, jamais publié. Une règle qui n'a rien attrapé dans aucun relevé part, sauf si son absence laisse les autres se taire. Écarté : garder ces règles en simple suggestion, puisqu'une suggestion que personne ne lit coûte sa fiche, ses tests et sa place dans les consignes.

### PB-182 : Partir de la branche principale pour la vérification ciblée

Statut : terminé le 18/12/2026. Arbitrage 38.

- `check --changed` compare avec la dernière vérification passée ou avec la base commune de la branche principale d'`origin`, et prend ce qui laisse le moins de modules à tester. La première vérification d'un nouveau worktree n'est donc plus complète d'office.
- Une migration accompagnée d'un module changé, les lignes de `Program.cs` qui enregistrent un module et les documents à la racine ne font plus basculer vers la vérification complète.
- Une vérification complète qui échoue impose la suivante complète, jusqu'à ce qu'une passe.
- Mesure, par rejeu de l'historique de Brenier, Ottawa et Ghostline (159 commits qui changent un module) : la vérification ciblée suffisait pour 43 (27 %), elle suffit pour 95 (60 %). Par projet : 4 puis 19 sur 53, 31 puis 58 sur 77, 8 puis 18 sur 29.
- Limite : l'hypothèse est que la CI a vérifié la branche principale. Si elle y est rouge, la vérification ciblée ne le voit pas, la CI de la branche de travail le voit.
- Restent complets : `.slnx`, `.csproj`, `Directory.Packages.props`, `AppFactory.cs`, `Shared/`, les autres lignes de `Program.cs`.

### PB-183 : Raccourcir `AGENTS.md`

Statut : terminé le 18/12/2026. Arbitrage 38. `AGENTS.md` passe d'environ 4 900 mots à environ 3 000 dans les deux variantes. Ce qui en sort était déjà dans les skills, les fiches des règles ou `docs/deploying.md`, vérifié point par point avant la coupe. La limite de 150 lignes laissait passer des lignes de 300 mots : un test limite maintenant les mots. L'effet sur le coût et sur les erreurs n'est pas mesuré, comme pour PB-180.

### PB-184 : Trier les règles sur ce qu'elles attrapent

Statut : terminé le 18/12/2026. Arbitrage 38. Relevé sur les 30 runs sans consignes du benchmark (15 avec Sonnet, 15 avec Haiku) et sur 199 traces de sessions de trois projets réels.

- HS009, HS019 et HS901 n'ont rien attrapé : supprimées, avec l'avertissement du nom dans `hardslice-event`.
- HS014 signalait les mêmes tests manquants que HS018 : fusionnée dans HS018, qui demande une méthode de test dans le dossier de chaque slice, et non plus un fichier.
- HS000, HS900 et HS902 restent : sans elles, les autres peuvent se taire sans que personne le voie. HS902 a servi une fois avec Haiku.
- Restent 19 règles. `docs/rules.md` dit pour chacune pourquoi elle est là. Les numéros retirés ne sont jamais réutilisés.
- Le contrat `domainEvent` de `hardslice.json` reste, bien qu'aucun analyseur ne le lise plus : l'enlever casserait la mise à niveau des solutions existantes pour rien.
- Les règles coûtent environ 0,2 s par compilation incrémentale : le tri allège les consignes et l'entretien, pas le temps de l'agent.

### Arbitrage du 18/12/2026 : des README fidèles et une mesure avant l'étiquette

39. **Deux tickets de plus avant l'étiquette (PB-185 et PB-186).** Les README contredisaient les résultats du benchmark, et ceux des paquets sont figés sur NuGet.org à la publication. Le mainteneur a demandé des README fidèles aux résultats (PB-185) et une série de 15 runs avec Haiku sur `0.3.0-preview.9` (PB-186), où l'effet des consignes raccourcies n'est pas encore mesuré.

### PB-185 : Rendre les README fidèles aux résultats du benchmark

Statut : terminé le 18/12/2026. Arbitrage 39. Documentation seule : ni règle, ni template, ni code, ni fichier de `bench/`.

- Le haut du README présente d'abord ce qui a marché, la structure générée, les consignes et les skills, puis le build et la CI comme filet de sécurité.
- « Evidence » donne les deux séries, avec ce qui est moins flatteur : les contrôles sans effet mesurable, aucun gain sur la réussite des tâches, un coût à peu près doublé avec Haiku 5.5, une seule application et trois séquences par configuration. Les chiffres portent sur `0.3.0-preview.7`, hooks compris, et rien n'est promis pour `0.3.0-preview.9`.
- README des paquets : `HardSlice.Analyzers` n'annonce plus HS009, supprimée par PB-184, et `HardSlice.Tool` dit de quel état part `check --changed` depuis PB-182.
- `docs/rules.md` : les 60 runs avec consignes finissent sans règle enfreinte, ce qui n'est pas « aucune enfreinte », puisque les hooks de C ont signalé des HS015 passagers. L'application générée a un `Dockerfile`, que la page niait.
- Les README des démonstrations et le plan n'annoncent plus le benchmark comme à venir.

### PB-186 : Mesurer `0.3.0-preview.9` avec Haiku 5.5

Statut : terminé le 18/12/2026, sur `main`. Arbitrage 39. 15 runs de la configuration C, « guidance and checks », comparés aux 15 de la série précédente sur `0.3.0-preview.7`. Protocole figé avant le premier run dans `bench/series/haiku-5-5-preview9.md`, résultats dans `bench/results/2026-12-18-haiku-5-5-preview9/`.

| Par séquence (s1, s2, s3) | `0.3.0-preview.7` | `0.3.0-preview.9` | Lecture |
|---|---|---|---|
| Violations de conception à la fin | 0, 0, 0 | 0, 0, 0 | pas de différence nette |
| Tâches réussies, sur cinq | 5, 4, 4 | 5, 5, 5 | pas de différence nette |
| Régressions | 0, 0, 0 | 0, 0, 0 | pas de différence nette |
| Coût en USD | 1,71, 1,79, 1,60 | 1,76, 1,97, 2,02 | pas de différence nette |
| Tours | 228, 214, 219 | 246, 229, 270 | nettement plus |

- **La qualité tient** : 15 tâches réussies sur 15, sans violation de conception ni de forme.
- **Aucune économie** : 5,74 USD contre 5,09, soit 13 % de plus. La différence n'est pas nette selon la règle fixée d'avance, mais de 0,03 USD seulement.
- **Les deux réussites de plus viennent du code généré.** Le test du décalage `+05:00` passe grâce à `UtcParametersInterceptor`, et les slices de l'agent ne convertissent toujours pas les dates. Sans ce test, les deux versions réussissent 15 tâches sur 15.
- **Pourquoi le coût ne baisse pas** : le premier appel envoie 17 % de jetons en moins, mais Haiku 5.5 coûte cinq fois plus cher au-delà de 100 000 jetons de contexte, et ces appels font environ neuf dixièmes du coût dans les deux séries. Les tâches longues les atteignent par le code lu et la sortie des commandes, pas par les consignes. L'agent a aussi lancé lui-même `dotnet build` ou `dotnet test` dans 90 commandes contre 24. La série ne peut attribuer aucun de ces effets à un changement précis.
- **Sans hook, l'agent a lancé la vérification dans les 15 runs** : 21 fois `--changed`, 32 fois `--build`, jamais la complète. Chaque run finit sur une vérification passée. Quatre `--changed` ont échoué, dans trois runs, sur de vrais défauts vus par les tests de la solution. Aucune règle de HardSlice n'a rien signalé.
- **Fiches `references/`** : 23 lectures dans 11 runs sur 15, de 10 fiches différentes.
- Le banc accepte une liste de configurations et un préfixe d'images (`BENCH_CONFIGS`, `BENCH_IMAGES`), des paquets locaux (`docker/build-local.sh`) et compare deux séries (`compare.py`). Les tableaux des deux premières séries ressortent identiques.
- Friction relevée, en section 9 : la sortie d'un test d'intégration qui échoue.

Décision prévue par le protocole : publier, sans promettre d'économie.

### Arbitrage du 19/12/2026 : une sortie courte et une consigne, pour la préversion suivante

40. **Deux tickets après `0.3.0-preview.9` (PB-188, puis PB-187).** PB-188 raccourcit ce que l'agent lit quand un test échoue. PB-187 ajoute à une fiche la question qui évite un endpoint ouvert par oubli, option A allégée. Écarté : un test généré sur les politiques (option B), qui n'aurait attrapé aucun oubli réel dans trois projets. Ni étiquette ni publication : la version suivante attend aussi ce que Brenier relèvera en développant sur `0.3.0-preview.9`.

### PB-188 : Dire à la fin quel test a échoué

Statut : terminé le 19/12/2026, sur `ci/pb-188`, dont la CI est lue par PB-187. Arbitrage 40. Reprend la ligne de la section 9 sur la sortie courte de `check`.

**Mesure, avant tout code.** Les traces des trois séries du benchmark (105 runs) et les sessions d'agents de Brenier, de Ghostline et d'Ottawa vs Gatineau. Un cas est une vérification qui échoue sur un test. On compte les commandes lancées ensuite par l'agent jusqu'à ce qu'il ait sous les yeux le test et son message, sans l'attente d'une commande en arrière-plan.

| Source | Cas | Aucune commande | Une | Deux ou trois | Commandes en tout | Vérifications relancées sans changer le code |
|---|---|---|---|---|---|---|
| Série Sonnet 5.5 | 4 | 1 | 3 | 0 | 3 | 2 |
| Série Haiku 5.5, `0.3.0-preview.7` | 23 | 9 | 11 | 3 | 17 | 0 |
| Série Haiku 5.5, `0.3.0-preview.9` | 3 | 1 | 1 | 1 | 4 | 1 |
| Brenier | 15 | 5 | 8 | 2 | 12 | 1 |
| Ottawa vs Gatineau | 16 | 5 | 7 | 4 | 15 | 0 |
| Ghostline | 0 | | | | | |
| **Total** | **61** | **21** | **30** | **10** | **51** | **4** |

- Les deux cas connus ne sont pas isolés : 40 cas sur 61 ont demandé au moins une commande de plus, et 34 des 46 cas dont l'échec est un test d'intégration.
- Le coût est modeste, le plus souvent un `grep` dans un journal que l'agent avait gardé. Les quatre vérifications relancées en entier sont ce qui coûte.
- Classement fait par un script, puis relu à la main pour les cas douteux : à une ou deux unités près.

**Les options du lanceur ne suffisent pas.** Essayées sur une solution générée (SDK 10.0.401, xUnit v3 4.0.2, Microsoft.Testing.Platform 2.5) avec un test d'intégration qui échoue :

- `--show-stdout None` et `--show-stderr None` existent et ne retirent que 3 lignes sur 2 211 : les journaux sont la sortie du processus, que `dotnet test` recopie à la fin, pas la sortie capturée d'un test.
- Les rapports de xUnit v3 (`--report-xunit-ctrf` et les autres) donnent le nom et le message, mais ni les journaux ni rien à l'écran. Un projet de tests d'un autre lanceur refuserait l'option, et la vérification échouerait à tort.

**Solution retenue, dans l'outil seul** (`FailedTests.cs`, `ProcessRunner.RunKept`) : la sortie de `dotnet test` passe à l'écran octet pour octet et dans `TestResults/hardslice-check.log`, que le `.gitignore` du template écarte. Après un échec, la vérification ajoute les dix premiers tests, chacun avec son message sur une ligne de 400 caractères au plus, le nombre des autres et la place du journal. Aucun paquet ni fichier généré ne change.

- Le journal reste jusqu'à la prochaine vérification qui lance les tests. `check --build` le garde, puisque l'agent le lit pendant qu'il corrige.
- Dans un terminal, rien ne change, ni récapitulatif ni journal : `dotnet test` n'y dessine sa progression que s'il écrit lui-même à l'écran. Les agents et la CI lisent une sortie redirigée.
- La lecture suit la forme des lignes et non leurs mots, que `dotnet test` traduit : vérifiée en français et avec les couleurs de la CI. Si un SDK change cette forme, la dernière ligne dit encore où lire, et la sonde du groupe `sample-hooks` échoue.

**Preuve** sur une solution générée, avant et après, avec la même erreur injectée :

| Cas | Lignes de la sortie | Tests nommés dans les 40 dernières lignes, avant | Après | Code |
|---|---|---|---|---|
| Un endpoint répond 500 | environ 2 300 | aucun des 5 | les 5 | 1 |
| Un test unitaire | 46 | le seul | le seul, en dernières lignes | 1 |
| 26 tests en échec | environ 2 700 | aucun | 10, puis `... and 16 more` | 1 |
| Un hôte qui ne démarre pas | environ 3 000 | aucun des 121 | 10, avec l'erreur de démarrage, puis `... and 111 more` | 1 |
| Un processus de test qui tombe | 270 | aucun, `dotnet test` n'en nomme pas | la place du journal, qui a l'erreur | 1 |
| Docker absent | 42 | sans objet | le même message | 1 |
| Vérification verte | 53 | sans objet | les mêmes étapes, aucun journal laissé, 27,0 s contre 27,3 s | 0 |

Dernières lignes avant, pour le 500 :

```text
Test run summary: Failed!
  total: 140
  failed: 5
  succeeded: 135
  skipped: 0
  duration: 13s 520ms
Test run completed with non-success exit code: 2 (see: https://aka.ms/testingplatform/exitcodes)
```

Après, elles sont suivies de celles-ci, dont deux tests sur cinq sont repris ici :

```text
==> 5 tests failed
failed Demo.IntegrationTests.Features.Bookings.GetBooking.GetBookingTests.Reads_a_confirmed_booking_at_the_location_returned_by_its_creation (70ms)
  Shouldly.ShouldAssertException : response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.InternalServerError
failed Demo.IntegrationTests.Features.Bookings.GetBooking.GetBookingTests.Returns_404_for_an_unknown_booking (10ms)
  Shouldly.ShouldAssertException : response.StatusCode should be HttpStatusCode.NotFound but was HttpStatusCode.InternalServerError
==> The whole output of these tests, with the logs of the application, is in TestResults/hardslice-check.log: read it there, without running the check again.
```

**Ce qui est relevé.** Quand un test d'intégration échoue, son nom et son message sont mêlés aux journaux de l'application. Dans la série PB-186, trois runs sur 15 ont eu un `--changed` en échec :

- `s2-c-t5` : trois commandes pour trouver le test dans plus de 3 200 lignes,
- `s3-c-t1` : toute la vérification relancée, seulement pour filtrer sa sortie autrement.

Les agents ne lisent pas ces lignes en entier : ils coupent la sortie avec `tail` ou `grep`. Le coût est donc surtout fait de commandes et de vérifications refaites, pas de jetons lus. Ce qui compte est ce que montrent les dernières lignes.

1. **Mesurer d'abord**, sur les traces des séries et les sessions d'agents des projets réels : après une vérification en échec sur un test, combien de commandes, et combien de vérifications relancées sans modification du code, avant de connaître le test et son message. Si les deux cas ci-dessus sont isolés, s'arrêter là et le dire.
2. **Le plus petit changement qui suffit.** Regarder d'abord les options du lanceur de tests de la solution générée, comme `--show-stdout`, avant d'écrire du code dans l'outil.

Critères d'acceptation :

- Après l'échec d'un test, quel que soit son projet, les 40 dernières lignes de `scripts/check.sh` nomment les tests en échec, avec le message de chacun. Au-delà de dix tests, les dix premiers et le nombre des autres.
- Les journaux de l'application restent accessibles sans relancer la vérification, et la sortie dit où : ils servent à comprendre un 500.
- Une vérification qui passe, les codes de sortie, la sortie du compilateur et la durée ne changent pas. La sortie reste visible pendant l'exécution, en local comme en CI.
- Un test qui ne démarre pas, comme un hôte qui tombe ou un conteneur absent, garde son erreur à l'écran.
- `AGENTS.md` ne grossit pas.

### PB-187 : Refuser par défaut un endpoint qui oublie sa politique

Statut : terminé le 19/12/2026, option A allégée, consigne seule. Arbitrage 40. Reprend la ligne différée de la section 9 sur l'autorisation des endpoints d'écriture (arbitrage 2, option B).

**D'où vient la question.** [Yatt.Templates](https://github.com/YattuX-Pro/dotnet-architecture-templates) génère un test, `EndpointSecurityConventionTests`, qui lit les routes enregistrées par l'application (`EndpointDataSource`) et échoue si un endpoint d'écriture n'exige pas d'autorisation. L'arbitrage 2 avait différé notre règle parce que l'existence d'une politique se lit à l'exécution : un test de ce genre lève cet obstacle.

**Ce que ce test aurait attrapé chez nous : rien.** Rejeu du code de chaque commit de trois projets réels, le 19/12/2026, en cherchant les endpoints d'écriture sans `RequireAuthorization` ni `AllowAnonymous`, sur l'endpoint ou sur le groupe de son module.

| Projet | Commits | Endpoints d'écriture distincts | Sans politique déclarée |
|---|---|---|---|
| Brenier | 106 | 49 | 2 (`Logout`, et `ChangePassword` pendant un temps), tous deux couverts par la `FallbackPolicy` |
| Ghostline | 58 | 3 | 2, avant que l'application ait une authentification, aucun depuis |
| Ottawa vs Gatineau | 194 | 1 | 1, public par choix, dans une application sans authentification |

Limites du rejeu : il lit le texte du code, pas les routes à l'exécution, et ne voit pas un oubli corrigé avant le commit. Un seul des trois projets a beaucoup d'endpoints d'écriture.

**Ce qui reste à améliorer.** Brenier est protégé par sa `FallbackPolicy`, qui refuse un endpoint oublié, lecture comprise, alors que le test ne regarde que les écritures. Or `references/protected-endpoints.md` ne la cite qu'en passant à l'étape 2, et l'étape 1, qui fait écrire le premier schéma d'authentification, n'en parle pas.

Options :

- **Option A, retenue : la consigne.** L'étape 1 de `protected-endpoints.md` demande de choisir, avec le premier schéma, ce que devient un endpoint sans politique :
  - application dont la plupart des endpoints demandent une session : poser la `FallbackPolicy` de `HS015.md`, qui laisse passer une requête sans endpoint, et dire `AllowAnonymous()` sur les endpoints publics,
  - application surtout publique, comme Ghostline : pas de `FallbackPolicy`, et `--require` sur chaque slice protégée.
- **Option B : A, plus un test généré** qui lit `EndpointDataSource` et ne s'active que si l'application a un schéma d'authentification. Il servirait au second cas de A. Écartée pour l'instant : aucun oubli relevé, et un test de plus à entretenir dans chaque solution. À rouvrir au premier oubli réel dans une application sans `FallbackPolicy`.
- **Option C, écartée : ne rien faire.**

Critères d'acceptation de l'option A :

- L'étape 1 donne le choix et ses deux cas, l'étape 2 ne répète pas la `FallbackPolicy`. La recette reste dans `HS015.md` seul, vers laquelle la fiche renvoie.
- La fiche demande, avec une `FallbackPolicy`, un test d'intégration dans l'application : un endpoint sans politique répond 401 à un client sans session. Rien de plus : les tests générés couvrent déjà le 404 d'un chemin inconnu, `GET /health` ouvert sans session et le document OpenAPI sous une `FallbackPolicy`.
- Aucune règle, aucun diagnostic, aucune option de template ni aucun code généré ne change. `AGENTS.md` ne grossit pas.

Version : la première préversion après `0.3.0-preview.9`. Rien ne presse, ce ticket ne justifie pas une préversion à lui seul.

## 8. Incréments suivants

| Incrément | Résultat produit | Contenu principal | Acceptation globale |
|---|---|---|---|
| **3, Analyseurs v0.2** (terminé) | Les dérives principales sont détectées par des diagnostics réparables | Détaillé en section 4 (PB-018 à PB-033) : classification par contrats, HS003 à HS011, HS015 et HS019, diagnostics de configuration HS900 à HS902, niveaux d'analyse, `check`, `explain`, performance, préversion NuGet | Définition de fini de la section 4 |
| **4, Boucle agent v0.3** (terminé, publié en `0.3.0-preview.1` le 07/11/2026) | Un agent génère puis corrige par les chemins officiels | Détaillé en section 5 (PB-034 à PB-051) : templates d'éléments, six skills, fichiers de guidage des quatre agents, hooks après édition et de fin de tâche, HS000, scripts uniques pour hooks, pre-commit et CI, boucles E2E, préversion NuGet | Une slice est générée, complétée et vérifiée sans recréer manuellement sa structure, et les quatre agents ciblés disposent d'un adaptateur natif ou du fallback documenté |
| **5, Benchmark v0.4** | L'effet des garde-fous est mesuré et publié | Configurations A/B/C, tâches Bookings, runner, répétitions, coûts et qualité | Protocole, prompts, versions, résultats bruts et analyse sont publiables et reproductibles |
| **6, Adoption v0.5** | Une équipe ajoute HardSlice sans corriger toute sa dette | `init`, `map`, conventions, baseline, cliquet, `report`, `verify`, mode couches applicable | Les violations existantes sont baselinées, une nouvelle violation est bloquée et une correction réduit la baseline |
| **7, Comparaison v0.6** | Les architectures couches et slices sont comparées | Applications équivalentes, mêmes tâches, agents, modèles et budgets | Les conclusions distinguent l'effet de l'architecture de celui des garde-fous |
| **8, Distribution v1.0** | HardSlice devient un produit open source installable et maintenable | Paquets stables, documentation, site, CI de publication, compatibilité, sécurité et contribution, options de template `--aspire` et SQL Server | Un utilisateur externe réussit les parcours greenfield et adoption depuis la documentation publique |

## 9. Différé, mais non abandonné

| Élément | Incrément prévu |
|---|---:|
| Catalogue initial complet | 3, livré |
| Templates d'éléments, six skills et hooks | 4, livré |
| Claude Code, Codex, GitHub Copilot et Gemini CLI | 4, livré : adaptateur natif pour Claude Code, Codex et Copilot CLI, fallback `AGENTS.md` et vérification pour Gemini CLI |
| Benchmark statistique A/B/C | 5 |
| `init`, `map`, baseline, cliquet, `report` et `verify` | 6 |
| Mode couches complet | 6 et 7 |
| Benchmark couches contre slices | 7 |
| Paquets stables et site public | 8 |
| SQL Server en option et orchestration Aspire (`--aspire`) | 8 |
| Contrat de données de référence immuables hors `IEntity` (HS902), vu par Ghostline | à arbitrer après PB-066 |
| Template d'un service hébergé que ne déclenche pas une horloge (consommer une file, par exemple), et horloge de test générique qui expose ses minuteries (`WaitingClock`, vu par Ghostline) | à arbitrer sur un cas réel. L'heure quotidienne et les reprises passent par le service des commandes récurrentes depuis PB-082, dont `RecurringCommandCycles` donne l'instant attendu |
| Aide d'écriture en masse et verrou consultatif dans `Shared/Persistence` | écarté par l'arbitrage de la section 7, documenté par PB-069 et PB-072 |
| Règle qui exige qu'un endpoint d'écriture déclare son autorisation (`RequireAuthorization` ou `AllowAnonymous`), vue par Ghostline | repris par PB-187 en consigne seule (arbitrage 40) : aucun oubli réel dans l'historique de trois projets |
| Skill `add-authorization` | écarté par l'arbitrage 3 : la consigne va dans `add-slice` (PB-081) et `HS015.md` (PB-079) |
| HS003 étendue, ou une nouvelle règle, pour les services hébergés d'une slice | écarté par l'arbitrage 5 : HS006 étendue par PB-084 |
| Skill `reshape-entity` ou option `--reshape` de `hardslice-entity` | écarté par l'arbitrage 6 : documenté dans `add-aggregate` par PB-085 |
| Marqueurs des parties de l'application dans `AGENTS.md` | écarté par l'arbitrage 9 : la base que PB-095 enregistre dans la solution les garde par la fusion à trois voies |
| Base de la fusion de `dotnet hardslice upgrade` restaurée depuis NuGet.org | écarté par l'arbitrage 9 : la base est enregistrée dans la solution (PB-095), ce qui marche aussi sous une version reconstruite |
| Diagnostic sur l'écriture d'un agrégat d'un autre module (arbitrage 14, option B), vu par Ghostline | à arbitrer sur un cas réel : aucune écriture entre modules à ce jour, la lecture est documentée par PB-098 dans `HS012.md` |
| Commande planifiée fabriquée avec ses paramètres (`AddRecurringCommand` avec une fabrique de la commande), vue par Ghostline | à arbitrer sur un second cas réel (arbitrage 26) : le service du contrat du module, documenté par PB-103, sert un cas d'usage à deux déclencheurs |
| Trace durable de chaque cycle d'une commande récurrente, écrite hors de sa transaction, vue par Ghostline puis par Brenier Demo Location (§9.2 de son socle) | fait par PB-161 le 11/12/2026 (arbitrage 34) : `IRecurringCycleJournal`, appelé à chaque fin de cycle, retenu compris, hors de la transaction de la commande. Avant : pris par PB-161, sur le second cas de Brenier, après l'arbitrage 26 |
| Option `--immutable` de `hardslice-aggregate` | écarté par l'arbitrage 17 : documenté dans `add-aggregate` par PB-101 |
| Liste à part des diffs sans ligne du template dans `dotnet hardslice upgrade` | écarté par l'arbitrage 26 : ne touche qu'une solution sans génération enregistrée |
| Liste, par `dotnet hardslice upgrade`, des fichiers générés par un template d'élément que la nouvelle version écrirait autrement, vue par Ghostline | à arbitrer sur un cas réel qui touche du code et non des commentaires (arbitrage 27) : l'outil ne sait pas quels fichiers viennent d'un template d'élément ni avec quels paramètres, et le `git grep` de la ligne de `CHANGELOG.md` suffit |
| Mise à niveau d'une solution générée par une construction locale non publiée | couverte par PB-086 (option B), qui ne restaure aucune génération de départ, puis par la fusion de PB-095 une fois la base enregistrée |
| Application sans PostgreSQL, ou dont la base arrive avec son premier agrégat, vue par Ottawa vs Gatineau | à arbitrer sur un second cas réel (arbitrage 29) : Ottawa garde sa liste d'attente, et PB-102 isole déjà la base d'un test |
| Vérifications hors .NET dans `hardslice.json` (`extraChecks`), que `check` lance et dont la CI générée hérite, vues par Ottawa vs Gatineau | à arbitrer (arbitrage 29) : l'outil de capture d'Ottawa a sa propre commande, écrite dans son `AGENTS.md` |
| Hook de fin de tour qui saute la partie .NET quand le tour n'a rien changé de ce qu'elle construit, et build après l'édition d'une ressource embarquée, vus par Ottawa vs Gatineau | le saut fait par PB-147, la vérification ciblée prise par PB-150 (arbitrage 34). Le build après l'édition d'une ressource embarquée reste à arbitrer (arbitrage 29) |
| Templates `hardslice-domain-service`, `hardslice-enum` et `hardslice-contract-service`, vus par Ottawa vs Gatineau | écarté pour `0.3.0-preview.2` par l'arbitrage 29 et pour `0.3.0-preview.3` par l'arbitrage 30 : la forme est documentée par PB-117 et PB-126, à rouvrir si un second projet les écrit autrement |
| Type énumération et type liste dans `--parameters` des templates de slice, vus par Ottawa vs Gatineau | à arbitrer sur un second cas réel (arbitrage 30) : la chaîne vérifiée contre ses codes donne le 400 qui nomme le champ, documentée par PB-126 |
| Option qui ajoute un champ à un objet valeur existant, vue par Ottawa vs Gatineau | à arbitrer (arbitrage 30) : la marche à suivre est documentée par PB-126 |
| Comparaison d'une slice existante à la forme de son template (`--dry-run`), vue par Ottawa vs Gatineau | à arbitrer (arbitrage 30) : régénérer en déplaçant la slice marche, comme pour `CompareHouseholds` |
| Option `--built-at-start <Service>` de `hardslice-module`, qui écrit l'enregistrement d'un service construit au démarrage et ses tests, vue par Ottawa (3.14) | à arbitrer sur un second cas : écarté par l'arbitrage 31, l'enregistrement tient en une ligne qu'`add-module` donne |
| Instantané des réponses d'une slice dans `AppFactory` (horloge fixée, limites levées, dossier des instantanés, variable qui les régénère), vu par Ottawa (5.2) | à arbitrer sur un second cas (arbitrage 31) |
| Sortie courte de `check` quand un test d'intégration échoue : le nom du test et son message sont mêlés aux journaux de l'application, plus de 3 200 lignes dans un run du benchmark (PB-186). Un agent a mis trois commandes à trouver le test, un autre a relancé toute la vérification | fait par PB-188 le 19/12/2026 (arbitrage 40) |
| Méthode `ToQueryString()` générée sur la requête d'une slice, vue par Ottawa (4.2) | à arbitrer sur un second cas : la consigne de PB-136 suffit d'ici là (arbitrage 31) |
| Option qui ajoute un champ au DTO d'une slice existante, vue par Ottawa (4.8) | à arbitrer avec l'option qui ajoute un champ à un objet valeur (arbitrage 31) |
| Objet valeur calculé sur des collections par un service du module (constructeur privé, fabrique statique, tests qui lui donnent des listes), vu par Ghostline (17/11/2026) | à arbitrer sur un second cas (arbitrage 32) |
| Consigne du changement d'une règle qui a calculé des agrégats déjà stockés (valeur de l'ancienne règle dans la migration, recalcul par une commande idempotente, entrées du recalcul encore présentes), vue par Ghostline (17/11/2026) | à arbitrer sur un second cas (arbitrage 32) |

La recherche utilisateur et la mécanique du benchmark ne sont pas des prérequis aux incréments 1 et 2.
