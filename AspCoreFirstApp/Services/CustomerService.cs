using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> memberships)
    {
        _customers = customers;
        _memberships = memberships;
    }

    // Méthode 1 : Include -> charge les entités Customer + MembershipType complètes
    public Task<List<Customer>> GetAllWithMembershipAsync() => WithMembership().ToListAsync();

    public string GetAllWithMembershipSql() => WithMembership().ToQueryString();

    private IQueryable<Customer> WithMembership() =>
        _customers.Query()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

    // Méthode 2 : Select vers un ViewModel -> seules les colonnes utiles
    public Task<List<CustomerListItemViewModel>> GetListAsync() => ListItems().ToListAsync();

    public string GetListSql() => ListItems().ToQueryString();

    private IQueryable<CustomerListItemViewModel> ListItems() =>
        _customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

    public Task<Customer?> GetByIdAsync(int id) => _customers.GetByIdAsync(id);

    // Clients ayant loué un film
    public Task<List<Customer>> GetByMovieAsync(int movieId) =>
        _customers.Query()
            .Where(c => c.Rentals.Any(r => r.MovieId == movieId))
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<List<MembershipType>> GetMembershipTypesAsync() => _memberships.GetAllAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _customers.SaveChangesAsync();
    }
}
