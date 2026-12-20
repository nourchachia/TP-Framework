using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = "Admin")]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;
    private readonly IMovieService _movies;

    public CustomerController(ICustomerService customers, IMovieService movies)
    {
        _customers = customers;
        _movies = movies;
    }

    // Méthode 1 : Include
    public async Task<IActionResult> Index()
    {
        ViewBag.Sql = _customers.GetAllWithMembershipSql();
        return View(await _customers.GetAllWithMembershipAsync());
    }

    // Méthode 2 : Select vers un ViewModel
    public async Task<IActionResult> IndexSelect()
    {
        ViewBag.Sql = _customers.GetListSql();
        return View(await _customers.GetListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            await LoadMembershipsAsync();
            return View(c);
        }

        await _customers.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }

    // TP1 : un film et les clients qui l'ont loué
    public async Task<IActionResult> MovieCustomers(int id)
    {
        var movie = await _movies.GetWithGenreAsync(id);
        if (movie == null) return NotFound();

        return View(new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = await _customers.GetByMovieAsync(id)
        });
    }

    // TP1
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        if (customer == null)
            return Content("Client introuvable");

        return Content(customer.Name);
    }

    private async Task LoadMembershipsAsync()
    {
        ViewBag.Memberships = (await _customers.GetMembershipTypesAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
