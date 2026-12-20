# TP3 : relations, seed et location sur deux bases

Présentation du projet et liste des autres TP : [branche `main`](https://github.com/nourchachia/TP-Framework).

Ce TP reprend le projet du [TP2](https://github.com/nourchachia/TP-Framework/tree/TP2). Il ajoute les abonnements des clients, le seed, la location d'un film et les avis sur la page du film.

## Lancer le projet

Il faut le SDK .NET 10, SQL Server LocalDB, l'outil `dotnet-ef` et MongoDB, par exemple avec Docker :

```
docker run -d --name mongo -p 27017:27017 mongo
```

Dans le TP2, l'Id d'un genre était un `int`. C'est maintenant un `Guid`, et SQL Server ne sait pas convertir une colonne `int` en `uniqueidentifier`. L'historique des migrations du catalogue repart donc de zéro. Si les bases du TP2 existent sur la machine, il faut les supprimer avant :

```
cd AspCoreFirstApp
dotnet ef database drop --context ApplicationDbContext
dotnet ef database drop --context RentalDbContext
```

Ensuite :

```
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

L'application est sur http://localhost:5082, avec 3 genres, 3 films, 3 abonnements et 2 clients déjà présents.

## Pages

| URL | Contenu |
|---|---|
| `/Movie` | liste des films avec genre et statut |
| `/Movie/Details/1` | détails, location, avis et note moyenne |
| `/Movie/Create` | ajout d'un film, avec messages d'erreur en français |
| `/Customer` | clients, méthode 1 (`Include`) |
| `/Customer/IndexSelect` | clients, méthode 2 (`Select` vers un ViewModel) |
| `/Customer/Create` | ajout d'un client |
| `/Customer/MovieCustomers/1` | clients ayant loué un film (page du TP1, maintenant lue dans la base) |

## 1. Bases de données

`Customer` n'a jamais été dans `ApplicationDbContext`, donc la migration `CatalogV2` demandée par l'énoncé est vide. Côté location, `AddMembershipType` crée la table des abonnements et ajoute `Email` et `MembershipTypeId` aux clients.

### Relations et DeleteBehavior

La relation Genre-Movie est configurée avec l'API Fluent dans `ApplicationDbContext`. Elle était en `Cascade` : supprimer un genre aurait supprimé tous ses films sans avertissement. Nous l'avons passée en `Restrict` (migration `RestrictGenreDelete`). La base refuse maintenant de supprimer un genre qui contient des films :

```
The DELETE statement conflicted with the REFERENCE constraint "FK_Movies_Genres_GenreId".
```

Les relations MembershipType-Customer et Customer-Rental sont déduites par convention et restent en `Cascade`. L'application n'a pas de page pour supprimer un client ou un abonnement.

`Rental.MovieId` pointe vers une autre base, donc aucune clé étrangère ne le protège. C'est le code qui vérifie : `MovieController.DeleteConfirmed` refuse de supprimer un film loué.

## 2. Clients

### Include ou Select

SQL obtenu avec `ToQueryString()`, affiché aussi en bas des deux pages.

Méthode 1, `Include` :

```sql
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Méthode 2, `Select` :

```sql
SELECT [c].[Id], [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

La jointure est la même dans les deux cas. `Include` lit toutes les colonnes des deux tables, car il reconstruit des objets `Customer` et `MembershipType` complets. `Select` ne lit que les colonnes utilisées. Ici la différence est de deux colonnes, mais elle compte si les tables sont larges. Avec `Select`, pas besoin d'`Include` : EF Core ajoute la jointure parce que la projection utilise `MembershipType`.

### AsNoTracking

Par défaut, EF Core garde une copie de chaque entité lue pour détecter les modifications au moment de `SaveChanges`. `AsNoTracking()` désactive ce suivi. Le SQL ne change pas, mais la lecture utilise moins de mémoire. C'est adapté à une page d'affichage. En contrepartie, modifier un objet lu ainsi puis appeler `SaveChanges` n'enregistre rien.

`IndexSelect` n'en a pas besoin : le résultat est un ViewModel, pas une entité, et n'est donc pas suivi.

### ModelState

En envoyant un nom vide, un email incorrect et du texte à la place de l'abonnement, la liste affiche :

- The Name field is required.
- The Email field is not a valid e-mail address.
- The value 'texte' is not valid for MembershipTypeId.

Les deux premiers messages sont des erreurs de validation, qui viennent des attributs `[Required]` et `[EmailAddress]`. Le troisième est une erreur de liaison : `texte` ne peut pas être converti en `int`.

`ModelState.Values` contient une entrée par champ, chacune avec sa liste d'erreurs. `SelectMany` les réunit en une seule liste et `Select` garde le message. La vue affiche donc toutes les erreurs en haut du formulaire, en plus du message sous chaque champ. Il faut aussi recharger les abonnements avant de renvoyer la vue, car `ViewBag` ne survit pas d'une requête à l'autre.

## 3. Seed

Les genres viennent de `Data/Seed/genres.json`, les films et les clients sont écrits dans `OnModelCreating`.

Dans la première version du seed, les genres de Inception et Gladiator étaient inversés. Après correction, la migration `FixMovieGenres` ne contient que deux `UpdateData`, un par film. Cela montre le rôle des clés explicites : EF Core compare l'ancien et le nouveau modèle, et sait quelles lignes modifier.

## 4. Location d'un film

`RentalService.RentAsync` écrit dans deux bases :

1. `CinemaDb` : `IsAvailable` passe à `false` ;
2. `CinemaRentalDb` : une ligne est ajoutée dans `Rentals`.

Chaque `SaveChangesAsync` est une transaction, mais il n'y a pas de transaction commune aux deux bases. Il faut donc gérer deux problèmes.

**Deux clients louent le même film en même temps.** `IsAvailable` est un jeton de concurrence, donc EF Core l'ajoute dans le `WHERE` :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT 1
WHERE [Id] = @p1 AND [IsAvailable] = @p2;
```

Si un autre client a loué le film entre la lecture et l'écriture, aucune ligne n'est modifiée. EF Core lève une `DbUpdateConcurrencyException` et le service renvoie « Ce film vient d'être loué par un autre client. ». Pour le vérifier, nous avons gardé le film verrouillé dans une transaction SQL pendant la location : le message s'affiche et aucune ligne n'est ajoutée dans `Rentals`.

**La deuxième écriture échoue.** Le film serait indisponible sans location correspondante. Le service fait alors une compensation : il remet `IsAvailable` à `true` et renvoie un message d'erreur. Nous l'avons testé en renommant la table `Rentals` avant de louer : le film est resté disponible.

La compensation n'est pas aussi sûre qu'une transaction. Si l'application s'arrête entre les deux écritures, le film reste indisponible.

## 5. Avis dans MongoDB

`ReviewService` récupère les avis d'un film, en ajoute un, et calcule la moyenne. La moyenne est calculée par MongoDB avec une agrégation (`$match` puis `$group`), pas en chargeant tous les avis dans l'application.

`MovieController.Details` lit le film dans SQL Server, puis les avis et la moyenne dans MongoDB, et transmet le tout avec `MovieDetailsViewModel`. Si MongoDB est arrêté, la page s'affiche quand même avec un message à la place des avis.

Le tableau qui compare SQL Server et MongoDB (schéma, relations, transactions, migrations) est dans le README du [TP2](https://github.com/nourchachia/TP-Framework/tree/TP2). Ce TP ajoute deux remarques :

- **Structure variable.** Nous avons ajouté un avis avec les champs `spoiler` et `langue` directement dans `mongosh`. Il s'affiche avec les autres, sans migration ni changement de code : les champs inconnus sont rangés dans la propriété `Extra` grâce à `[BsonExtraElements]`. Sans cet attribut, la lecture échouerait.
- **Outillage.** `dotnet ef` ne concerne que SQL Server. Pour MongoDB, on regarde et on modifie les documents avec `mongosh` ou MongoDB Compass.
