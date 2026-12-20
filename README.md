# TP1 : ASP.NET Core MVC et routage

Présentation du projet et liste des autres TP : [branche `main`](https://github.com/nourchachia/TP-Framework).

## Lancer le projet

Il faut seulement le SDK .NET 10. Les films et les clients sont dans des listes statiques, il n'y a pas de base de données.

```
cd AspCoreFirstApp
dotnet run
```

Puis ouvrir http://localhost:5082.

## Pages et URL

| URL | Action | Question |
|---|---|---|
| `/Movie` | `MovieController.Index`, liste des films | III, IV, 7 |
| `/Movie/Details/1` | `MovieController.Details` | 7 |
| `/Movie/Edit/1` | `MovieController.Edit`, affiche `Test Id1` | V |
| `/Movie/released/2020/03` | `MovieController.ByRelease` | 1 à 4 |
| `/Customer/MovieCustomers` | un film et ses clients, avec `MovieCustomerViewModel` | 5 |
| `/Customer/CustomerDetails/2` | nom du client, ou « Client introuvable » | 6 |

La vue « Test Vue Index » de la partie IV a été remplacée par la liste demandée à la question 7. Le modèle `Movie` n'a que `Id` et `Name`, donc tous les films utilisent la même image (`wwwroot/images/affiche.svg`).

## 1. Systèmes de routage

### Question 1 : route vers ByRelease

Avec le routage conventionnel, la route est déclarée dans `Program.cs`, avant la route `default` :

```csharp
app.MapControllerRoute(
    name: "released",
    pattern: "Movie/released/{year}/{month}",
    defaults: new { controller = "Movie", action = "ByRelease" });
```

Avec le routage par attributs, elle est déclarée sur l'action :

```csharp
[Route("Movie/released/{year}/{month}")]
public IActionResult ByRelease(int month, int year)
```

Les paramètres sont associés par leur nom, donc l'ordre `(month, year)` de la méthode n'a pas besoin de suivre celui de l'URL.

### Question 2 : URL sans le mois

| URL | Résultat |
|---|---|
| `/Movie/released/2020/03` | `Films sortis en 3/2020` |
| `/Movie/released/2020` | 404 |

Sans le mois, l'URL a un segment de moins que la route. Elle ne correspond pas non plus à `default`, car elle donnerait `controller=Movie` et `action=released`, une action qui n'existe pas.

Pour rendre le mois optionnel, on ajoute `?` dans la route : `{month?}`. Ce n'est pas suffisant : si le paramètre de l'action reste un `int`, il prend la valeur 0 et on obtient `Films sortis en 0/2020`. Il faut aussi le déclarer en `int?`, puis traiter le cas où il est nul.

### Question 3 : contraintes

```
Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}
```

| URL | Sans contraintes | Avec contraintes |
|---|---|---|
| `/Movie/released/2020/03` | `3/2020` | `3/2020` |
| `/Movie/released/2020/13` | `13/2020` | 404 |
| `/Movie/released/20/03` | `3/20` | 404 |
| `/Movie/released/abc/03` | `3/0` | 404 |

Sans contraintes, l'action est appelée même avec des valeurs fausses : `abc` ne peut pas être converti en entier, donc `year` vaut 0. Avec les contraintes, la route ne correspond plus à l'URL et l'action n'est pas exécutée.

### Question 4 : routage par attributs

`Index`, `Edit` et `ByRelease` utilisent maintenant `[Route]`. La version conventionnelle de `ByRelease` est gardée en commentaire dans `Program.cs`. `Details` n'a pas d'attribut et passe toujours par la route `default`.

**Faut-il ajouter `app.MapControllers()` ?**

- `MapControllers()` active seulement les routes définies par attributs.
- `MapControllerRoute()` ajoute une route conventionnelle, et active aussi les routes par attributs des contrôleurs.

Nous avons essayé les deux cas :

- sans `MapControllers()`, en gardant la route `default`, les trois actions marchent toujours. Il n'est donc pas obligatoire ici ;
- avec `MapControllers()` seul, `/Movie` et `/Movie/released/2020/03` marchent, mais `/`, `/Movie/Details/1` et `/Customer/MovieCustomers` renvoient 404, car ces actions n'ont pas d'attribut.

Nous l'avons laissé dans `Program.cs` pour que les routes par attributs ne dépendent pas de la présence de la route `default`.

Une action qui a un attribut `[Route]` n'est plus accessible par la route conventionnelle : `/Movie/ByRelease` renvoie 404 dans la version finale.

**Comparaison**

| Critère | Par attributs | Conventionnel |
|---|---|---|
| Lisibilité | l'URL est visible au-dessus de l'action | il faut regarder `Program.cs` pour connaître l'URL |
| Granularité | chaque action a son URL et ses contraintes | une règle commune, les cas particuliers demandent une route en plus |
| Maintenance | les routes sont dispersées dans les contrôleurs, et changer un préfixe peut toucher plusieurs fichiers | un seul endroit à modifier, mais l'ordre des routes compte |
| API ou vues | adapté aux API REST, où l'URL et le verbe HTTP sont précis | adapté aux sites MVC avec des vues, du type `/Controleur/Action/Id` |

## 2. ViewModel

### Question 5

`CustomerController.MovieCustomers` remplit un `MovieCustomerViewModel` avec un film et la liste des clients, et la vue affiche le nom du film puis les noms des clients.

**Pourquoi pas deux `@model` dans la même vue ?** Une vue Razor est compilée en une classe qui hérite de `RazorPage<TModel>`. Elle n'a qu'une seule propriété `Model`, donc un seul type possible. De son côté, `View(...)` ne reçoit qu'un seul objet.

Le ViewModel regroupe dans une seule classe les données dont la page a besoin. On garde le typage et la vérification à la compilation, ce qui n'est pas le cas avec `ViewBag`, et on n'a pas à modifier `Movie` ou `Customer` pour les besoins d'une page.
