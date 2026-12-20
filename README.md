# TP4 : architecture en couches, LINQ et Identity

Présentation du projet et liste des autres TP : [branche `main`](https://github.com/nourchachia/TP-Framework).

Ce TP reprend le projet du [TP3](https://github.com/nourchachia/TP-Framework/tree/TP3) et le découpe en services et repositories.

## Lancer le projet

Il faut le SDK .NET 10, SQL Server LocalDB, l'outil `dotnet-ef` et MongoDB, par exemple avec Docker :

```
docker run -d --name mongo -p 27017:27017 mongo
```

Puis :

```
cd AspCoreFirstApp
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

L'application est sur http://localhost:5082.

| URL | Contenu |
|---|---|
| `/Linq` | résultats des requêtes 1 à 12 et de l'historique d'un client |
| `/Movie/Search` | recherche avec filtres optionnels (requête 7) |
| `/Genre` | ajout, modification et suppression des genres |

Les pages des TP précédents sont toujours là.

# Partie I : services et repositories

## Organisation

```
Controllers -> Services -> Repositories -> DbContext
```

Aucun contrôleur n'utilise de `DbContext`. `ApplicationDbContext` s'appelle maintenant `CatalogDbContext`, comme dans l'énoncé. Le contexte a changé de nom mais pas la base, donc les migrations existantes restent valables.

| Dossier | Contenu |
|---|---|
| `Repositories/` | `GenericRepository<T>`, `CatalogRepository<T>`, `RentalRepository<T>`, `MovieRepository`, `ReviewRepository` |
| `Services/` | `MovieService`, `GenreService`, `CustomerService`, `RentalService`, `ReviewService` |

## Q1. Pourquoi une InvalidOperationException ?

Avec l'enregistrement de l'énoncé :

```csharp
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

l'application s'arrête au démarrage avec :

```
Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext'
while attempting to activate 'GenericRepository`1[AspCoreFirstApp.Models.Rental]'.
```

Le constructeur de `GenericRepository<T>` demande un `DbContext`. Or `AddDbContext<CatalogDbContext>` enregistre le type `CatalogDbContext`, pas sa classe mère `DbContext`. Le conteneur cherche le type exact et ne trouve rien.

Ajouter un enregistrement pour `DbContext` ne suffirait pas. Il y a deux contextes, et un seul serait choisi pour toutes les entités. Avec `CatalogDbContext`, le repository de `Rental` échouerait, car `Rental` n'est pas dans ce modèle.

**Notre solution** : un repository par contexte, qui hérite du générique et reçoit le bon contexte.

```csharp
public class CatalogRepository<T> : GenericRepository<T> where T : class
{
    public CatalogRepository(CatalogDbContext context) : base(context) { }
}
```

`Program.cs` relie ensuite chaque entité à son contexte :

```csharp
builder.Services.AddScoped<IGenericRepository<Genre>, CatalogRepository<Genre>>();
builder.Services.AddScoped<IGenericRepository<Rental>, RentalRepository<Rental>>();
```

**L'alternative** est un paramètre de type supplémentaire, `IGenericRepository<T, TContext>`. Elle demande une seule ligne d'enregistrement, mais les services devraient alors écrire `IGenericRepository<Rental, RentalDbContext>`. Ils connaîtraient donc le contexte, ce que la règle de dépendance cherche à éviter. Avec notre solution, ils demandent seulement `IGenericRepository<Rental>`. L'inconvénient est une ligne de plus dans `Program.cs` pour chaque nouvelle entité.

## Q2. Où appeler SaveChangesAsync ?

Dans le service. `AddAsync`, `Update` et `Remove` préparent la modification, et le service décide quand enregistrer :

```csharp
_movies.Remove(movie);
await _movies.SaveChangesAsync();
```

- **Dans chaque méthode du repository** : chaque ajout ou suppression serait enregistré tout de suite. Un service qui fait deux modifications liées ne pourrait plus les enregistrer ensemble, dans une seule transaction.
- **Dans le service** : c'est lui qui connaît l'opération complète. Dans `RentalService`, l'ordre des deux enregistrements est important, puisqu'il faut d'abord réserver le film, puis créer la location.
- **Dans une classe Unit of Work** : utile quand un service modifie plusieurs repositories du même contexte. Ici aucun service ne le fait, et `DbContext` joue déjà ce rôle. Une Unit of Work ne rendrait pas non plus atomique une écriture sur deux bases.

Le service n'a pas accès au `DbContext`, donc `SaveChangesAsync()` est exposée par le repository. Elle enregistre tout le contexte, pas seulement l'entité `T`.

## Q3. Pourquoi IReviewRepository n'hérite pas de IGenericRepository<T> ?

`IGenericRepository<T>` est conçu pour EF Core, et les avis sont dans MongoDB :

- `Update`, `Remove` et `SaveChangesAsync` supposent un contexte qui suit les modifications. Avec le driver MongoDB, `InsertOneAsync` écrit immédiatement, il n'y a rien à enregistrer ensuite.
- `Query()` retourne un `IQueryable` utilisé avec `Include` et `ToListAsync` d'EF Core, qui ne fonctionnent pas sur une collection MongoDB.
- L'application ne modifie et ne supprime jamais un avis. Il faudrait écrire ces méthodes avec `NotSupportedException`.

`IReviewRepository` contient donc seulement ce qui sert : lire les avis d'un film, en ajouter un, calculer la moyenne.

## Requêtes LINQ

Elles sont dans les services, en syntaxe méthode.

| N° | Méthode | Opérateurs |
|---|---|---|
| 1 | `MovieService.GetByGenreNameAsync` | `Where`, `OrderBy` |
| 2 | `MovieService.GetAllSortedAsync` | `OrderBy`, `ThenBy` |
| 3 | `MovieService.GetByGenreIdAsync` | `Where`, `Include` |
| 4 | `MovieService.GetAvailableByGenreAsync` | `Where`, `OrderBy`, `Skip`, `Take` |
| 5 | `MovieService.GetMovieListAsync` | `Select` |
| 6 | `GenreService.GetMovieCountByGenreAsync` | `GroupBy`, `Count`, `OrderByDescending` |
| 7 | `MovieService.SearchAsync` | `Where` chaînés |
| 8 | `GenreService.CanDeleteGenreAsync` | `Any` |
| 9 | `RentalService.GetLastRentalsAsync` | `OrderByDescending`, `Take` |
| 10 | `MovieService.GetMostRentedMoviesAsync` | `GroupBy`, `Count`, `Take` |
| 11 | `MovieService.GetNeverRentedMoviesAsync` | `Contains`, deux contextes |
| 12 | `RentalService.GetAverageRentalsPerCustomerAsync` | `Average`, `Count` |

Trois points à noter :

- **Requête 6** : grouper directement les films ferait disparaître les genres vides. On part donc des genres, avec `DefaultIfEmpty()` qui donne un `LEFT JOIN`.
- **Requête 8** : elle est utilisée par la suppression d'un genre, qui affiche un message si le genre contient encore des films.
- **Requête 12** : on part des clients et pas des locations, sinon les clients sans location ne seraient pas comptés dans la moyenne.

### SQL de la requête 4

Obtenu avec `ToQueryString()` et affiché en bas de `/Linq` :

```sql
SELECT [m0].[Id], [m0].[GenreId], [m0].[IsAvailable], [m0].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[GenreId] = @genreId AND [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

`Skip` devient `OFFSET @p ROWS` et `Take` devient `FETCH NEXT @p2 ROWS ONLY`. Ils sont dans la sous-requête, donc la base choisit d'abord les films de la page, puis fait la jointure avec les genres.

### Avec un ToList() trop tôt

`GetAvailableByGenreTooEarlyAsync` appelle `ToListAsync()` avant le filtre. Le SQL devient :

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

Il n'y a plus ni `WHERE`, ni tri, ni pagination. Le résultat affiché est le même, mais tous les films sont chargés en mémoire, même pour une page de deux films.

Une requête `IQueryable` a une exécution différée : `Where`, `OrderBy` ou `Skip` ne font que la compléter. Elle est envoyée à la base quand on demande le résultat, avec `ToListAsync()`, `CountAsync()` ou un `foreach`. Après `ToListAsync()`, on travaille sur une liste en mémoire, et EF Core ne peut plus traduire la suite en SQL.

`SearchAsync` profite de cette exécution différée : les filtres sont ajoutés un par un, et une seule requête part à la fin.

## Q4. Un service sur deux contextes

`Rental` est dans `CinemaRentalDb` et `Movie` dans `CinemaDb`. Nous avons essayé un `Join` entre les deux :

```
InvalidOperationException: Cannot use multiple context instances within a single query
execution. Ensure the query uses a single context instance.
```

Un `DbContext` a son propre modèle et sa propre connexion. EF Core traduit une requête pour un seul contexte, et ne peut pas savoir que les deux bases sont sur le même serveur. Elles pourraient d'ailleurs être sur deux machines différentes.

`RentalService.GetRentalHistoryAsync` fait donc deux requêtes, puis assemble le résultat en mémoire :

```sql
SELECT [r].[Id], [r].[CustomerId], [r].[MovieId], [r].[RentedAt]
FROM [rental].[Rentals] AS [r]
WHERE [r].[CustomerId] = @customerId
ORDER BY [r].[RentedAt] DESC

SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
FROM [Movies] AS [m]
WHERE [m].[Id] IN (@ids1, @ids2, @ids3)
```

Le piège est le « N+1 » : une requête pour les locations, puis une requête par location pour trouver le titre. Un client avec 100 locations donnerait 101 requêtes. Ici il y en a toujours deux, grâce à `ids.Contains(m.Id)` qui devient un `IN`. Les titres sont mis dans un dictionnaire pour les retrouver par Id.

Un film supprimé du catalogue peut encore avoir des locations, car il n'y a pas de clé étrangère entre les bases. Dans ce cas, l'historique affiche « Film supprimé ».

## Q5. MovieService en singleton

Un singleton est créé une seule fois pour toute l'application. `CatalogDbContext` est *scoped* : il est créé à chaque requête HTTP, puis libéré. Si `MovieService` est un singleton, il garde le premier contexte reçu jusqu'à l'arrêt de l'application. C'est une *captive dependency* : un service de courte durée est retenu par un service de longue durée.

**En développement**, l'application refuse de démarrer, car ASP.NET Core vérifie les durées de vie :

```
Cannot consume scoped service 'AspCoreFirstApp.Repositories.IMovieRepository'
from singleton 'AspCoreFirstApp.Services.IMovieService'.
```

**En production**, cette vérification est désactivée. L'application démarre et semble fonctionner, mais toutes les requêtes partagent le même contexte :

- Avec 20 utilisateurs simultanés sur `/Movie`, 56 requêtes sur 60 ont échoué : `A second operation was started on this context instance before a previous operation completed`. Un `DbContext` ne supporte pas deux opérations en même temps. Avec `AddScoped`, les 60 ont réussi.
- Le contexte garde en mémoire les films déjà modifiés. Nous avons modifié un film dans l'application, changé son statut directement en SQL, puis modifié le film à nouveau : `DbUpdateConcurrencyException`, car le contexte utilisait encore l'ancien statut.

La solution est de garder `AddScoped` pour tous les services qui dépendent d'un `DbContext`. `ReviewRepository` peut être un singleton, car il n'utilise pas de `DbContext` et `MongoClient` est prévu pour être partagé.
