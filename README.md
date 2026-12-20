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

| Branche | Contenu | Compte rendu |
|---|---|---|
| [`TP1`](https://github.com/nourchachia/TP-Framework/tree/TP1) | MVC, routage conventionnel et par attributs, ViewModel | [TP1/README.md](https://github.com/nourchachia/TP-Framework/blob/TP1/TP1/README.md) |
| [`TP2`](https://github.com/nourchachia/TP-Framework/tree/TP2) | EF Core, migrations, CRUD, tri et pagination, deuxième DbContext, MongoDB | [TP2/README.md](https://github.com/nourchachia/TP-Framework/blob/TP2/TP2/README.md) |
| [`TP3`](https://github.com/nourchachia/TP-Framework/tree/TP3) | Relations, seed, clients et abonnements, location sur deux bases, avis | [TP3/README.md](https://github.com/nourchachia/TP-Framework/blob/TP3/TP3/README.md) |
| [`TP4`](https://github.com/nourchachia/TP-Framework/tree/TP4) | Repositories et services, LINQ, Identity, réponses Q1 à Q11 | [TP4/README.md](https://github.com/nourchachia/TP-Framework/blob/TP4/TP4/README.md) |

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

Le TP1 n'a besoin d'aucune base de données. Pour les autres, la création des bases et la configuration sont expliquées dans le compte rendu du TP, dans sa branche.
