using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class CustomerController : Controller
{
    private static readonly List<Customer> _customers = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
        new Customer { Id = 3, Name = "Sarra Gharbi" }
    };

    // Un film et les clients qui l'ont réservé
    public IActionResult MovieCustomers()
    {
        var vm = new MovieCustomerViewModel
        {
            Movie = new Movie { Id = 1, Name = "Inception" },
            Customers = _customers
        };
        return View(vm);
    }

    public IActionResult CustomerDetails(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);
        if (customer == null)
            return Content("Client introuvable");

        return Content(customer.Name);
    }
}
