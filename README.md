# TP2 : Entity Framework Core et CRUD

Ce TP reprend le projet du [TP1](https://github.com/nourchachia/TP-Framework/tree/TP1). Les films ne sont plus dans une liste statique, ils viennent d'une base SQL Server.

Présentation du projet et liste des autres TP : [branche `main`](https://github.com/nourchachia/TP-Framework).

## Lancer le projet

Il faut le SDK .NET 10, SQL Server LocalDB, l'outil `dotnet-ef` et MongoDB. Pour MongoDB, nous avons utilisé Docker :

```
docker run -d --name mongo -p 27017:27017 mongo
```

Ensuite, depuis la racine du dépôt :

```
cd AspCoreFirstApp
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

L'application est sur http://localhost:5082. Les genres sont créés par les migrations, mais la liste des films est vide au départ : il faut en ajouter avec « Nouveau film » (au moins 6 pour voir la pagination).

Si les bases existent déjà parce qu'un autre TP a été lancé sur la même machine, il faut les supprimer avant, car les migrations du catalogue ne sont pas les mêmes :

```
dotnet ef database drop --context ApplicationDbContext
dotnet ef database drop --context RentalDbContext
```

Les chaînes de connexion sont dans `appsettings.json` :

| Clé | Base | Contenu |
|---|---|---|
| `DefaultConnection` | `CinemaDb` | films et genres |
| `DefaultConnection2` | `CinemaRentalDb` | clients et locations |
| `Mongo` | `CinemaReviews` | avis |

## Migrations

Comme il y a deux contextes, chacun a son dossier de migrations et il faut toujours préciser `--context`.

| Contexte | Migration | Rôle |
|---|---|---|
| `ApplicationDbContext` | `InitialCreate` | tables `Movies` et `Genres` |
| | `SeedGenres` | Action, Drame, Comédie |
| | `AddGenreToMovie` | colonne `GenreId` et clé étrangère |
| | `AddIsAvailable` | colonne `IsAvailable` |
| `RentalDbContext` | `InitialRental` | tables `Customers` et `Rentals`, schéma `rental` |

Deux points à remarquer :

- `AddGenreToMovie` ajoute une colonne obligatoire avec la valeur 0 par défaut. Si la table contient déjà des films, la migration échoue avec un conflit sur `FK_Movies_Genres_GenreId`, car aucun genre n'a l'Id 0. Elle passe si la table est vide.
- EF Core avait généré `defaultValue: false` pour `IsAvailable`, car le `= true` de la classe C# ne concerne que les nouveaux objets. Nous l'avons remplacé par `true` dans la migration, sinon les films déjà présents seraient devenus indisponibles.

## Pages

| URL | Contenu |
|---|---|
| `/Movie` | liste avec genre, tri sur le nom et le genre, 5 films par page |
| `/Movie/Create`, `/Movie/Edit/1`, `/Movie/Delete/1` | ajout, modification, suppression avec confirmation |
| `/Movie/Details/1` | détails d'un film |
| `/Genre`, `/Genre/Create` | liste et ajout de genres |
| `/Review?movieId=1` | avis sur un film (MongoDB) |

Le tri et la pagination passent par l'URL, par exemple `/Movie?sortOrder=genre_asc&page=2&pageSize=3`.

Les pages du TP1 `/Movie/released/2020/03`, `/Customer/MovieCustomers` et `/Customer/CustomerDetails/2` sont toujours là. `Edit` est maintenant une vraie page de modification et remplace le texte `Test Id` du TP1.

## Ce qu'EF Core envoie à la base

En développement, les requêtes SQL s'affichent dans la console (`Microsoft.EntityFrameworkCore.Database.Command` dans `appsettings.Development.json`). Pour la liste des films, on obtient :

```sql
SELECT [m0].[Id], [m0].[GenreId], [m0].[IsAvailable], [m0].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

`Include` devient une jointure, et `Skip`/`Take` deviennent `OFFSET`/`FETCH` : seuls les films de la page demandée sont lus.

## MongoDB : quels changements ?

La connexion se fait dans `ReviewService`, à partir de la section `Mongo` de `appsettings.json`. Par rapport à SQL Server, nous avons noté :

| | SQL Server avec EF Core | MongoDB |
|---|---|---|
| Schéma | tables et colonnes fixes, créées par les migrations | pas de schéma imposé : deux avis de la même collection peuvent avoir des champs différents, et même des types différents pour un même champ |
| Création | `dotnet ef database update` avant de lancer l'application | la base et la collection sont créées au premier avis enregistré |
| Migrations | historique dans `__EFMigrationsHistory` | pas d'outil équivalent. Si la classe `Review` change, les anciens documents restent tels quels et c'est au code de les gérer, par exemple avec `[BsonExtraElements]` |
| Relations | clé étrangère vérifiée par la base | `MovieId` est un simple entier : MongoDB accepte un avis sur un film qui n'existe pas |
| Transactions | `SaveChangesAsync` est une transaction | l'écriture d'un document est atomique. Une transaction sur plusieurs documents demande un replica set, elle est refusée sur notre conteneur qui est un serveur seul |
| Accès dans le code | `DbContext`, suivi des modifications, `SaveChangesAsync` | `IMongoCollection<Review>`, pas de suivi, chaque opération part tout de suite |
| Clé | `int` auto-incrémenté | `ObjectId` généré par le driver |

Les deux bases sont indépendantes : supprimer un film ne supprime pas ses avis. Et si MongoDB est arrêté, le catalogue continue de fonctionner, seule la page des avis affiche un message.
