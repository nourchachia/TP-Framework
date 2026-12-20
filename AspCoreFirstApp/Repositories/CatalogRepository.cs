using AspCoreFirstApp.Data;

namespace AspCoreFirstApp.Repositories;

// Entités de CinemaDb : Movie, Genre
public class CatalogRepository<T> : GenericRepository<T> where T : class
{
    public CatalogRepository(CatalogDbContext context) : base(context) { }
}
