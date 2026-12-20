# TP4 : architecture en couches, LINQ et Identity

Présentation du projet et liste des autres TP : [branche `main`](https://github.com/nourchachia/TP-Framework).

Ce TP reprend le projet du [TP3](https://github.com/nourchachia/TP-Framework/tree/TP3), le découpe en services et repositories, puis ajoute les comptes et les rôles avec Identity.

Le compte rendu court est dans [`Compte-rendu-TP4.pdf`](Compte-rendu-TP4.pdf). Ce README contient les réponses détaillées :

- [Partie I](#partie-i--services-et-repositories) : Q1 à Q5 et requêtes LINQ
- [Partie II](#partie-ii--identity) : Q6 à Q11
- [Partie III](#partie-iii--scénario) : captures des 8 étapes
- [Ce qui n'a pas marché et comment nous l'avons résolu](#ce-qui-na-pas-marché-et-comment-nous-lavons-résolu)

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
dotnet ef database update --context AppIdentityDbContext
dotnet user-secrets set "Admin:Password" "VotreMotDePasse"
dotnet run
```

Si les bases du TP3 existent déjà sur la machine, elles sont réutilisées. Si ce sont celles du TP2, il faut d'abord les supprimer avec `dotnet ef database drop`, pour `CatalogDbContext` puis `RentalDbContext`, car l'Id des genres a changé de type.

Le mot de passe de l'administrateur doit avoir au moins 8 caractères, avec une majuscule, une minuscule et un chiffre. Le compte `admin@cinema.tn` est créé au premier démarrage.

Le mot de passe n'est pas dans le dépôt, comme demandé dans l'énoncé. Chacun choisit donc le sien avec la commande ci-dessus, et il n'est valable que sur sa machine. Pour tester en tant que client, il suffit de créer un compte avec la page d'inscription.

L'application est sur http://localhost:5082.

| URL | Contenu |
|---|---|
| `/Movie` | catalogue, ouvert à tous |
| `/Movie/Search` | recherche avec filtres optionnels (requête 7) |
| `/Identity/Account/Register` | inscription, avec la ville |
| `/Rental/MesLocations` | locations de l'utilisateur connecté |
| `/Genre` | genres, modifiables par l'administrateur |
| `/UserManagement` | liste des utilisateurs (administrateur) |
| `/Linq` | résultats des requêtes LINQ (administrateur) |
| `/Customer` | clients (administrateur) |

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
| 8 | `GenreService.CanDeleteGenreAsync` | `Any` (ou `All`) |
| 9 | `RentalService.GetLastRentalsAsync` | `OrderByDescending`, `Take` |
| 10 | `MovieService.GetMostRentedMoviesAsync` | `GroupBy`, `Count`, `Take` |
| 11 | `MovieService.GetNeverRentedMoviesAsync` | `Contains`, deux contextes |
| 12 | `RentalService.GetAverageRentalsPerCustomerAsync` | `Average`, `Count` |

Quelques remarques :

- **Requête 6** : grouper directement les films ferait disparaître les genres vides. On part donc des genres, avec `DefaultIfEmpty()` qui donne un `LEFT JOIN`.
- **Requête 7** : pour ignorer la casse, le mot cherché et le nom du film sont mis en minuscules avec `ToLower()`.
- **Requête 8** : elle sert à la suppression d'un genre, qui affiche un message si le genre contient encore des films. `!Any(m => m.GenreId == id)` revient à écrire `All(m => m.GenreId != id)`. Nous avons gardé `Any`, plus simple à lire.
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

# Partie II : Identity

## Q6. Où placer Identity ?

Dans un troisième contexte, `AppIdentityDbContext`, avec sa propre base `CinemaIdentityDb`. Chaque contexte garde ainsi une seule responsabilité :

| Contexte | Responsabilité |
|---|---|
| `CatalogDbContext` | films et genres |
| `RentalDbContext` | clients, abonnements, locations |
| `AppIdentityDbContext` | comptes, mots de passe, rôles |

- **Dans `CatalogDbContext`** : un film n'a aucun lien avec un compte. Les tables `AspNet*` seraient mélangées au catalogue, qui est la partie publique de l'application.
- **Dans `RentalDbContext`** : c'est plus défendable, car un client est lié à un utilisateur, et l'inscription pourrait se faire dans une seule transaction. Mais un compte n'est pas forcément un client, par exemple l'administrateur.

Avec un contexte séparé, les données sensibles sont isolées et une mise à jour d'Identity ne touche pas aux migrations des autres bases. En contrepartie, l'inscription écrit dans deux bases (voir Q8).

`ApplicationUser` ajoute `City` et `CustomerId` à `IdentityUser`. `CustomerId` est un simple `int?`, sans clé étrangère : SQL Server n'accepte pas de clé étrangère vers une table d'une autre base. C'est donc le code qui garantit que le client existe.

### Tables créées

La migration `InitialIdentity` crée ces tables dans `CinemaIdentityDb` :

```
AspNetRoleClaims   AspNetRoles        AspNetUserClaims   AspNetUserLogins
AspNetUserRoles    AspNetUsers        AspNetUserTokens
```

Les colonnes ajoutées dans `AspNetUsers` :

```
name        type      longueur  is_nullable
City        nvarchar  100       0
CustomerId  int                 1
```

### Pages Identity

Les pages Inscription, Connexion, Déconnexion et Accès refusé sont dans `Areas/Identity/Pages/Account`. Elles ont été générées avec `dotnet aspnet-codegenerator identity`, puis simplifiées et traduites. L'inscription demande en plus le nom et la ville.

Les règles de mot de passe sont dans `Program.cs` avec `Configure<IdentityOptions>` : 8 caractères, un chiffre, une majuscule et une minuscule. Après 5 mots de passe faux, le compte est bloqué 5 minutes.

## Q7. Inverser UseAuthentication et UseAuthorization

`UseAuthentication` lit le cookie et remplit `HttpContext.User`. `UseAuthorization` utilise ensuite `User` pour accepter ou refuser l'accès.

Nous avons inversé les deux lignes, puis connecté l'administrateur :

| Page | Résultat |
|---|---|
| Connexion | réussie, le cookie est créé |
| `/` | affichée, avec le menu de l'administrateur |
| `/Genre/Create` | `302` vers la page de connexion |
| `/UserManagement` | `302` vers la page de connexion |
| `/Rental/MesLocations` | `302` vers la page de connexion |

Au moment où l'autorisation est vérifiée, le cookie n'a pas encore été lu et l'utilisateur est considéré comme anonyme. Toutes les pages protégées renvoient donc vers la connexion, même après s'être connecté. Le menu est correct, car la vue est exécutée après les deux middlewares. Il n'y a ni exception ni message d'erreur, ce qui rend le problème difficile à trouver.

## Q8. Inscription sur deux bases

L'inscription crée l'utilisateur dans `CinemaIdentityDb`, puis le client dans `CinemaRentalDb`, et enregistre l'Id du client dans `ApplicationUser.CustomerId`. L'énoncé parle de créer le client « dans le catalogue », mais depuis le TP2 `Customer` est dans la base de location.

Si la deuxième écriture échoue, il reste un utilisateur sans client. Deux stratégies sont possibles :

- **Compensation** : supprimer l'utilisateur et afficher une erreur. Mais si l'application s'arrête avant la suppression, ou si la suppression échoue aussi, le compte reste bloqué : l'e-mail est déjà pris et la location est impossible.
- **Création paresseuse** : garder l'utilisateur et créer le client quand on en a besoin, à la première location.

Nous avons choisi la création paresseuse, car un compte incomplet se répare tout seul. Comme l'énoncé demande un client dès l'inscription, la même méthode `CustomerService.GetOrCreateCustomerIdAsync` est appelée à deux endroits : à l'inscription, puis à chaque location. Si le client existe déjà, elle retourne simplement son Id.

Pour le tester, nous avons renommé la table `Customers` pendant une inscription :

| Étape | `CustomerId` |
|---|---|
| Inscription avec la table absente | `NULL`, le compte est créé et connecté |
| Location avec la table absente | `NULL`, message « Votre fiche client n'a pas pu être créée, réessayez plus tard. » |
| Location après avoir remis la table | `6`, client créé et film loué |

Le nom saisi à l'inscription n'est pas gardé dans le compte, donc un client créé plus tard prend l'e-mail comme nom.

Il reste un cas : si l'application s'arrête entre la création du client et l'enregistrement de `CustomerId`, un client sans compte reste dans la base. Il n'a aucune location et ne gêne pas l'utilisateur, qui aura un nouveau client à sa première location.

## Rôles et administrateur

`IdentitySeeder` est appelé au démarrage. Il crée les rôles `Admin` et `Customer`, puis le compte administrateur s'il n'existe pas.

Le mot de passe n'est ni dans le code, ni dans `appsettings.json`. Il est lu avec :

```csharp
var password = config["Admin:Password"];
```

En développement, la valeur vient des User Secrets, enregistrés dans le profil Windows et pas dans le projet. Sur un serveur, on utilise la variable d'environnement `Admin__Password`. Si le mot de passe n'est pas configuré, l'application démarre quand même et affiche un avertissement, sans créer le compte.

## Autorisations

| Ressource | Anonyme | Client | Admin |
|---|---|---|---|
| Liste, détails et recherche des films | oui | oui | oui |
| Liste des genres | oui | oui | oui |
| Ajout, modification et suppression de films et de genres | connexion | refusé | oui |
| Louer un film, Mes locations | connexion | oui | oui |
| Donner un avis | connexion | oui | oui |
| Liste des utilisateurs | connexion | refusé | oui |
| Clients et requêtes LINQ | connexion | refusé | oui |

L'énoncé ne précise rien pour les avis, les clients et `/Linq`. Les pages des clients et `/Linq` affichent les e-mails et les locations de tous les clients, donc nous les avons réservées à l'administrateur.

`MovieController` et `GenreController` ont `[Authorize(Roles = "Admin")]` sur la classe, et `[AllowAnonymous]` sur les actions de lecture. Une nouvelle action est donc protégée par défaut. Les vues cachent aussi les liens inutiles, mais c'est seulement pour l'affichage : la vraie protection est sur les actions.

## Q9. Non connecté ou mauvais rôle

Pour `GET /Genre/Create` :

| Utilisateur | Réponse |
|---|---|
| Non connecté | `302` vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` |
| Connecté, sans le rôle `Admin` | `302` vers `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` |
| Administrateur | `200` |

Dans le premier cas, l'application ne sait pas qui est l'utilisateur. Elle lui demande de se connecter (*challenge*), et `ReturnUrl` permet de revenir ensuite à la page. Dans le deuxième cas, elle le connaît mais il n'a pas le droit (*forbid*). Se reconnecter ne changerait rien.

En HTTP, ces deux cas correspondent à `401` et `403`. Avec l'authentification par cookie, ASP.NET Core les remplace par des redirections, plus adaptées à un navigateur. La page Accès refusé elle-même répond `200`.

## Louer un film

`POST /Rental/Louer/{movieId}` remplace la liste déroulante de clients du TP3. L'utilisateur vient de `_userManager.GetUserId(User)`, donc on ne peut plus louer au nom d'un autre client.

1. Le service retrouve le client lié au compte, ou le crée.
2. Il vérifie que le film existe et qu'il est disponible.
3. Il passe `IsAvailable` à `false` dans le catalogue, puis ajoute la location. L'ordre est inversé par rapport à l'énoncé : le film est réservé en premier pour que le contrôle de concurrence bloque le deuxième client avant d'écrire une location.
4. Il redirige vers Mes locations avec un message.

Sans jeton `[ValidateAntiForgeryToken]`, la requête reçoit une erreur `400`.

## Q10. Deux clients louent le même film

Sans protection, le scénario est le suivant :

| Temps | Client A | Client B |
|---|---|---|
| 1 | lit le film, `IsAvailable = 1` | |
| 2 | | lit le film, `IsAvailable = 1` |
| 3 | `IsAvailable = 0` | |
| 4 | | `IsAvailable = 0` |
| 5 | ajoute sa location | |
| 6 | | ajoute sa location |

Nous avons retiré la protection et ajouté une petite attente entre la lecture et l'écriture, puis envoyé les deux demandes en même temps. Les deux clients ont vu « Film loué avec succès. » et le film 3 a été loué deux fois :

```
Id|MovieId|CustomerId|RentedAt
1 |3      |3         |2026-12-20 11:51:09.9069665
2 |3      |4         |2026-12-20 11:51:09.9071091
```

La protection est `.IsConcurrencyToken()` sur `Movie.IsAvailable`, dans `CatalogDbContext`. C'est l'équivalent de `[ConcurrencyCheck]` avec l'API Fluent. Le SQL change :

```sql
-- sans protection
UPDATE [Movies] SET [IsAvailable] = @p0 OUTPUT 1 WHERE [Id] = @p1;

-- avec protection
UPDATE [Movies] SET [IsAvailable] = @p0 OUTPUT 1 WHERE [Id] = @p1 AND [IsAvailable] = @p2;
```

Avec la même attente et la protection, le deuxième `UPDATE` ne trouve aucune ligne, car `IsAvailable` vaut déjà 0. EF Core lève une `DbUpdateConcurrencyException`. Le service l'attrape, n'ajoute pas de location et renvoie « Ce film vient d'être loué par un autre client. ». Il n'y a qu'une seule location dans la base.

Il ne faut pas réessayer automatiquement, car le film n'est plus disponible. Une colonne `RowVersion` fonctionnerait aussi, mais elle créerait un conflit dès qu'un champ du film change, par exemple si l'administrateur corrige le nom pendant la location.

## Q11. Lire la location d'un autre client

Pour montrer la faille, nous avons testé une version de `Details(int id)` qui cherche la location seulement avec son Id :

```csharp
_rentals.FindAsync(r => r.Id == rentalId)
```

Avec la location 3 qui appartient au client A, le client B connecté ouvre `/Rental/Details/3` et reçoit `200`, avec le film et la date. Il suffit de changer le numéro dans l'URL. `[Authorize]` ne protège pas, car B est bien connecté.

C'est une vulnérabilité **IDOR** (*Insecure Direct Object Reference*), classée par l'OWASP dans *Broken Access Control*.

La correction est dans le service, qui demande aussi l'Id du client :

```csharp
_rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId)
```

| Utilisateur | Avant | Après |
|---|---|---|
| Client A, propriétaire | `200` | `200` |
| Client B | `200` | `404` |
| Non connecté | connexion | connexion |

Nous renvoyons `404` et pas `403`, pour ne pas indiquer qu'une location existe avec ce numéro. `customerId` vient du compte connecté, jamais de l'URL ou d'un formulaire.

# Partie III : scénario

Le scénario a été déroulé sur des bases vides, avec un nouveau compte client.

| N° | Scénario | Résultat obtenu |
|---|---|---|
| 1 | Anonyme ouvre le catalogue | liste affichée, pas de lien « Mes locations » |
| 2 | Anonyme tente `/Rental/MesLocations` | redirection vers `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations` |
| 3 | Inscription avec ville | utilisateur et client créés |
| 4 | Client loue un film disponible | location créée, film « Loué » |
| 5 | Même client loue le même film | refus, « Ce film est déjà loué. » |
| 6 | Client tente `/Genre/Create` | page « Accès refusé » |
| 7 | Admin crée un genre | genre « Comédie » ajouté |
| 8 | Admin ouvre la liste des utilisateurs | e-mails et villes affichés |

### 1. Anonyme ouvre le catalogue

![Catalogue sans connexion](captures/01-catalogue-anonyme.jpg)

### 2. Anonyme tente /Rental/MesLocations

![Redirection vers la connexion](captures/02-redirection-connexion.jpg)

### 3. Inscription avec ville

![Formulaire d'inscription](captures/03-inscription.jpg)

Après l'inscription, l'utilisateur est dans `CinemaIdentityDb` et le client dans `CinemaRentalDb`. `CustomerId` relie les deux :

```
Email              City   CustomerId  Role
sarra@example.com  Sfax   3           Customer

Id  Name         Email              MembershipTypeId
3   Sarra Mejri  sarra@example.com  1
```

### 4. Client loue un film disponible

![Location créée](captures/04-location.jpg)

![Film indisponible dans le catalogue](captures/04-film-indisponible.jpg)

### 5. Même client loue le même film

Le bouton « Louer » disparaît quand le film est loué. Nous avons donc ouvert la page du film dans deux onglets, loué dans le premier, puis cliqué dans le second.

![Refus avec message](captures/05-deja-loue.jpg)

### 6. Client tente /Genre/Create

![Accès refusé](captures/06-acces-refuse.jpg)

### 7. Admin crée un genre

![Genre créé](captures/07-genre-cree.jpg)

### 8. Admin ouvre la liste des utilisateurs

![Liste des utilisateurs](captures/08-utilisateurs.jpg)

# Ce qui n'a pas marché et comment nous l'avons résolu

Tous ces problèmes sont résolus aujourd'hui.

**L'application ne démarrait pas avec le repository générique.** L'enregistrement donné dans l'énoncé demande un `DbContext`, qui n'est pas enregistré. Nous avons créé un repository par contexte (voir Q1).

**L'Id des genres est passé de `int` à `Guid` entre le TP2 et le TP3.** SQL Server ne convertit pas une colonne `int` en `uniqueidentifier`. Nous avons supprimé les bases du TP2 et recommencé les migrations du catalogue.

**Deux films du seed avaient le mauvais genre.** Inception et Gladiator étaient inversés. Nous avons corrigé `HasData` et ajouté la migration `FixMovieGenres`, qui met à jour les bases déjà créées.

**`database update` refusait d'appliquer une migration.** EF Core affichait `PendingModelChangesWarning` juste après la création de la migration. Nous utilisions `--no-build`, donc l'outil lisait l'ancienne version compilée. Il fallait lancer `dotnet build` avant.

**La création des bases était parfois très lente ou échouait.** SQL Server LocalDB et Docker Desktop utilisaient presque toute la mémoire du PC. Il suffit de fermer Docker pendant les migrations, puis de le relancer pour les avis.

**NuGet signalait une vulnérabilité.** La version 10.0.15 de `Microsoft.AspNetCore.Identity.EntityFrameworkCore` donnait l'avertissement `NU1902`. Nous sommes passés à la version 10.0.16 pour tous les packages EF Core et Identity.

**Le menu de l'administrateur débordait de la page.** Il a plus de liens que celui d'un client. Nous l'avons vu en faisant les captures, et le menu se replie maintenant sur les écrans étroits.
