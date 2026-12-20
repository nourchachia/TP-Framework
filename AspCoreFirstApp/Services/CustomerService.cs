using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> memberships,
        UserManager<ApplicationUser> userManager, ILogger<CustomerService> logger)
    {
        _customers = customers;
        _memberships = memberships;
        _userManager = userManager;
        _logger = logger;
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

    // ---------- Client lié à un compte ----------

    public async Task<int?> GetCustomerIdAsync(string userId) =>
        (await _userManager.FindByIdAsync(userId))?.CustomerId;

    // Appelée à l'inscription, puis à chaque location : si la création a échoué
    // la première fois, le client est créé à ce moment-là (voir Q8)
    public async Task<int?> GetOrCreateCustomerIdAsync(string userId, string? name = null)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return null;
        if (user.CustomerId != null) return user.CustomerId;

        var customer = new Customer
        {
            Name = string.IsNullOrWhiteSpace(name) ? user.Email! : name.Trim(),
            Email = user.Email,
            MembershipTypeId = 1   // Standard
        };

        try
        {
            await CreateAsync(customer);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Client non créé pour l'utilisateur {UserId}", userId);
            return null;
        }

        user.CustomerId = customer.Id;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Le compte n'a pas été relié : on ne garde pas un client inutile
            _customers.Remove(customer);
            await _customers.SaveChangesAsync();
            return null;
        }
        return customer.Id;
    }
}
