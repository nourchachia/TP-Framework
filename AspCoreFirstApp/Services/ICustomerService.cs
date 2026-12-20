using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface ICustomerService
{
    // Les deux méthodes du TP3, avec leur SQL
    Task<List<Customer>> GetAllWithMembershipAsync();
    string GetAllWithMembershipSql();
    Task<List<CustomerListItemViewModel>> GetListAsync();
    string GetListSql();

    Task<Customer?> GetByIdAsync(int id);
    Task<List<Customer>> GetByMovieAsync(int movieId);
    Task<List<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);

    // Client lié à un compte utilisateur
    Task<int?> GetCustomerIdAsync(string userId);
    Task<int?> GetOrCreateCustomerIdAsync(string userId, string? name = null);
}
