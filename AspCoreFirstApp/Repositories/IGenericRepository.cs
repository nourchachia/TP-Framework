using System.Linq.Expressions;

namespace AspCoreFirstApp.Repositories;

public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);

    // Lecture seule, pour les requêtes LINQ écrites dans les services
    IQueryable<T> Query();

    // Appelée par les services (voir Q2)
    Task<int> SaveChangesAsync();
}
