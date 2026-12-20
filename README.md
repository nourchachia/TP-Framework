# TP-Framework

Travaux pratiques du module Frameworks de développement (GL3), réalisés avec ASP.NET Core MVC.

Le projet est une petite application de gestion de films, `AspCoreFirstApp`, qui évolue d'un TP à l'autre : d'abord des pages MVC avec des données en mémoire, puis une base SQL Server, la location de films, les avis dans MongoDB, et enfin une architecture en couches avec authentification.

## Membres de l'équipe

- Nour Chachia
- Abdelaziz Mseddi
- Badis Bouali
- Oussema Ben Arfa
- Seifeddine Bhiri
- Mohamed Amine Kallel

## Les branches

Chaque TP est dans sa propre branche. La branche `main` ne contient que cette présentation.

| Branche | Contenu |
|---|---|
| [`TP1`](https://github.com/nourchachia/TP-Framework/tree/TP1) | MVC, routage conventionnel et par attributs, ViewModel |
| [`TP2`](https://github.com/nourchachia/TP-Framework/tree/TP2) | EF Core, migrations, CRUD, tri et pagination, deuxième DbContext, MongoDB |
| [`TP3`](https://github.com/nourchachia/TP-Framework/tree/TP3) | Relations, seed, clients et abonnements, location sur deux bases, avis |
| [`TP4`](https://github.com/nourchachia/TP-Framework/tree/TP4) | Repositories et services, LINQ, Identity, réponses Q1 à Q11 |

Le README de chaque branche est propre au TP : installation, pages à tester et réponses aux questions.

Les TP se suivent : `TP2` part du code de `TP1`, `TP3` de celui de `TP2` et `TP4` de celui de `TP3`. Chaque branche montre donc le projet tel qu'il est à la fin du TP correspondant.

## Outils nécessaires

| Outil | Pour quels TP |
|---|---|
| [SDK .NET 10](https://dotnet.microsoft.com/download) | tous |
| SQL Server LocalDB (installé avec Visual Studio ou SQL Server Express) | TP2, TP3, TP4 |
| Outil `dotnet-ef` : `dotnet tool install --global dotnet-ef` | TP2, TP3, TP4 |
| MongoDB, par exemple avec Docker Desktop | TP2, TP3, TP4 |

## Lancer un TP

```
git clone https://github.com/nourchachia/TP-Framework.git
cd TP-Framework
git switch TP1
cd AspCoreFirstApp
dotnet run
```

L'application est ensuite disponible sur http://localhost:5082.

Le TP1 n'a besoin d'aucune base de données. Pour les autres, la création des bases et la configuration sont expliquées dans le README de sa branche.

## Bonnes pratiques

**TP1 — Pourquoi créer un ViewModel pour la page des réservations ?**

La [vue Razor](https://github.com/nourchachia/TP-Framework/blob/d2da1d899e1cc11a40697b01eb234b4f0815aa42/AspCoreFirstApp/Views/Customer/MovieCustomers.cshtml#L1-L12) affiche à la fois le film et les clients qui l'ont réservé. `MovieCustomerViewModel` regroupe les deux. Si on écrit `Model.Clients` au lieu de `Model.Customers`, on repère l'erreur dès la compilation.

**TP2 — Pourquoi ajouter un tri par identifiant si on trie déjà par titre ?**

Deux films peuvent avoir le même titre. Dans [`MovieController.Index`](https://github.com/nourchachia/TP-Framework/blob/6955717e854c29ebd571f0a84b41a2b269f1a4ce/AspCoreFirstApp/Controllers/MovieController.cs#L28-L41), `ThenBy(m => m.Id)` les départage avant `Skip` et `Take`. À catalogue inchangé, on évite ainsi de retrouver le même film en bas d'une page et en haut de la suivante.

**TP3 — Et si deux clients cliquent sur « Louer » en même temps ?**

Les deux peuvent avoir lu que le film était disponible. On a donc configuré [`IsAvailable` comme jeton de concurrence](https://github.com/nourchachia/TP-Framework/blob/439d017ee858d061c3d5a09f0cd3349b19d2e794/AspCoreFirstApp/Data/ApplicationDbContext.cs#L25-L29). EF Core vérifie encore sa valeur au moment de l'écriture. Si le premier client vient de réserver le film, [`RentAsync`](https://github.com/nourchachia/TP-Framework/blob/439d017ee858d061c3d5a09f0cd3349b19d2e794/AspCoreFirstApp/Services/RentalService.cs#L36-L51) signale le conflit au second.

**TP4 — Pourquoi vérifier à qui appartient la location si le client est déjà connecté ?**

Un client connecté peut changer le numéro de location dans l'URL. [`Details`](https://github.com/nourchachia/TP-Framework/blob/cfc3b53b145aab5b096cab2a9388a3c5fa7045eb/AspCoreFirstApp/Controllers/RentalController.cs#L56-L64) récupère donc l'identifiant du client à partir de son compte. [`GetRentalAsync`](https://github.com/nourchachia/TP-Framework/blob/cfc3b53b145aab5b096cab2a9388a3c5fa7045eb/AspCoreFirstApp/Services/RentalService.cs#L88-L93) filtre sur les deux identifiants. Si la location appartient à quelqu'un d'autre, la page renvoie une erreur 404.
