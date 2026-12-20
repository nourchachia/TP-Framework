using AspCoreFirstApp.Data;

namespace AspCoreFirstApp.Repositories;

// Entités de CinemaRentalDb : Customer, MembershipType, Rental
public class RentalRepository<T> : GenericRepository<T> where T : class
{
    public RentalRepository(RentalDbContext context) : base(context) { }
}
