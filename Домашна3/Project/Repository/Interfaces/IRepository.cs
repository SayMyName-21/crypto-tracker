using System.Linq.Expressions;
using Domain.Models;
using Microsoft.EntityFrameworkCore.Query;

namespace Repository.Interfaces
{
    public interface IRepository<T> where T : class
    {
        T Insert(T entity);
        Task<T> InsertAsync(T entity);
        Task<T> UpdateAsync(T entity);
        T Update(T entity);
        Task<T> DeleteAsync(T entity);
        T Delete(T entity);

        E? Get<E>(Expression<Func<T, E>> selector,
            Expression<Func<T, bool>>? predicate = null, //where
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null); //eager loading 

        Task<E?> GetAsync<E>(Expression<Func<T, E>> selector,
            Expression<Func<T, bool>>? predicate = null, //where
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool asNoTracking = false
        ); //eager loading 

        Task<List<E>> GetAllAsync<E>(Expression<Func<T, E>> selector,
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool asNoTracking = false);

        //
        // Task<PaginatedResult<E>> GetAllPagedAsync<E>(
        //     Expression<Func<T, E>> selector,
        //     int pageNumber,
        //     int pageSize,
        //     Expression<Func<T, bool>>? predicate = null,
        //     Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        //     Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
        //     bool asNoTracking = false);
        Task<List<Cryptocurrencyprice>> GetHistoricalPricesAsync(int cryptocurrencyId, int days);
        IEnumerable<E> RunQuery<E>(string query, Dictionary<string, string>? parameters) where E : class;
        IEnumerable<E> RunQueryAsync<E>(string query, Dictionary<string, string>? parameters) where E : class;
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
        Task<Cryptocurrency> GetByIdAsync(int cryptoId);
    }
}