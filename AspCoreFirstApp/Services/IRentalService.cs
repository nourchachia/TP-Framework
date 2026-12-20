using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);
    Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId);
    Task<RentalHistoryVm?> GetRentalAsync(int rentalId, int customerId);

    // Requêtes 9 et 12
    Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n);
    Task<double> GetAverageRentalsPerCustomerAsync();
}
