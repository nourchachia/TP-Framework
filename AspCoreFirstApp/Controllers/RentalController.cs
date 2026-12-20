using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, ICustomerService customers, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _customers = customers;
        _userManager = userManager;
    }

    [HttpPost("Rental/Louer/{movieId:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var customerId = await _customers.GetOrCreateCustomerIdAsync(_userManager.GetUserId(User)!);

        var result = customerId == null
            ? new RentalResult(false, "Votre fiche client n'a pas pu être créée, réessayez plus tard.")
            : await _rentals.RentAsync(movieId, customerId.Value);

        if (result.Success)
            TempData["RentSuccess"] = "Film loué avec succès.";
        else
            TempData["RentError"] = result.Error;

        return RedirectToAction(nameof(MesLocations));
    }

    // Après une connexion demandée pendant la location, le navigateur revient ici en GET
    [HttpGet("Rental/Louer/{movieId:int}")]
    public IActionResult RetourAuFilm(int movieId) =>
        RedirectToAction("Details", "Movie", new { id = movieId });

    // Uniquement les locations de l'utilisateur courant
    public async Task<IActionResult> MesLocations()
    {
        var customerId = await _customers.GetCustomerIdAsync(_userManager.GetUserId(User)!);

        return View(customerId == null
            ? new List<RentalHistoryVm>()
            : await _rentals.GetRentalHistoryAsync(customerId.Value));
    }

    public async Task<IActionResult> Details(int id)
    {
        var customerId = await _customers.GetCustomerIdAsync(_userManager.GetUserId(User)!);
        if (customerId == null) return NotFound();

        var rental = await _rentals.GetRentalAsync(id, customerId.Value);
        if (rental == null) return NotFound();
        return View(rental);
    }
}
