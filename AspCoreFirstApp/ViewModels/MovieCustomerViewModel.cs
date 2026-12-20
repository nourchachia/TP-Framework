using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new Movie();
    public List<Customer> Customers { get; set; } = new List<Customer>();
}