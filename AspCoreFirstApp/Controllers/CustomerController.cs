using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    private readonly ApplicationDbContext _catalog;

    public CustomerController(RentalDbContext db, ApplicationDbContext catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    // Méthode 1 : Include -> charge les entités Customer + MembershipType complètes
    public async Task<IActionResult> Index()
    {
        var query = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        ViewBag.Sql = query.ToQueryString();
        var customers = await query.ToListAsync();
        return View(customers);
    }

    // Méthode 2 : Select vers un ViewModel -> seules les colonnes utiles
    public async Task<IActionResult> IndexSelect()
    {
        var query = _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

        ViewBag.Sql = query.ToQueryString();
        var customers = await query.ToListAsync();
        return View(customers);
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            LoadMemberships();
            return View(c);
        }

        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    // TP1 : un film et ses clients, maintenant lus dans les deux bases
    public async Task<IActionResult> MovieCustomers(int id)
    {
        var movie = await _catalog.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        var vm = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = await _db.Customers
                .AsNoTracking()
                .Where(c => c.Rentals.Any(r => r.MovieId == id))
                .OrderBy(c => c.Name)
                .ToListAsync()
        };
        return View(vm);
    }

    // TP1
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null)
            return Content("Client introuvable");

        return Content(customer.Name);
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
