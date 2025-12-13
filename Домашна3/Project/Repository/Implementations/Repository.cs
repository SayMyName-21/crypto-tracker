using System.Linq.Expressions;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Repository.Interfaces;
using Npgsql;


namespace Repository.Implementations;

public class Repository<T> : IRepository<T> where T : class
{
    private readonly CryptoDbContext _context;
    private readonly DbSet<T> entities;
    private IRepository<T> _repositoryImplementation;

    public Repository(CryptoDbContext context)
    {
        _context = context;
        this.entities = _context.Set<T>();
    }

    public async Task<T> DeleteAsync(T entity)
    {
        _context.Remove(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public T Delete(T entity)
    {
        _context.Remove(entity);
        _context.SaveChanges();
        return entity;
    }

    public E? Get<E>(Expression<Func<T, E>> selector,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null)
    {
        IQueryable<T> query = entities;
        if (predicate != null)
            query = query.Where(predicate);
        if (include != null)
            query = include(query);
        if (orderBy != null)
            return orderBy(query).Select(selector).FirstOrDefault();
        return query.Select(selector).FirstOrDefault();
    }

    public Task<E?> GetAsync<E>(Expression<Func<T, E>> selector, Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
        bool asNoTracking = false)
    {
        IQueryable<T> query = entities;
        if (predicate != null)
            query = query.Where(predicate);
        if (include != null)
            query = include(query);
        if (asNoTracking)
            query = query.AsNoTracking();
        if (orderBy != null)
            return orderBy(query).Select(selector).FirstOrDefaultAsync();
        return query.Select(selector).FirstOrDefaultAsync();
    }

    public Task<List<E>> GetAllAsync<E>(Expression<Func<T, E>> selector,
        Expression<Func<T, bool>>? predicate = null, Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
        bool asNoTracking = false)
    {
        IQueryable<T> query = entities;
        if (predicate != null)
            query = query.Where(predicate);

        if (include != null)
            query = include(query);

        if (orderBy != null)
            query = orderBy(query);

        if (asNoTracking)
            query = query.AsNoTracking();

        return query.Select(selector).ToListAsync();
    }

    public async Task<List<Cryptocurrencyprice>> GetHistoricalPricesAsync(int cryptocurrencyId, int days)
    {
        var startDate = DateTime.UtcNow.AddDays(-days);

        return await _context.Cryptocurrencyprices
            .Where(p => p.Cryptocurrencyid == cryptocurrencyId
                        && p.Timestamp >= startDate)
            .OrderBy(p => p.Timestamp)
            .ToListAsync();
    }
    
    public async Task<Cryptocurrency?> GetByIdAsync(int id)
    {
        return await _context.Cryptocurrencies
            .FirstOrDefaultAsync(c => c.Id == id);
    }
    
    //
    // public async Task<PaginatedResult<E>> GetAllPagedAsync<E>(
    //     Expression<Func<T, E>> selector,
    //     int pageNumber,
    //     int pageSize,
    //     Expression<Func<T, bool>>? predicate = null,
    //     Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
    //     Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
    //     bool asNoTracking = false)
    // {
    //     IQueryable<T> query = entities;
    //     
    //     if (asNoTracking)
    //     {
    //         query = query.AsNoTracking();
    //     }
    //
    //     if (include != null)
    //     {
    //         query = include(query);
    //     }
    //
    //     if (predicate != null)
    //     {
    //         query = query.Where(predicate);
    //     }
    //
    //     var totalCount = await query.CountAsync();
    //
    //     IQueryable<E> pagedQuery;
    //
    //     if (orderBy != null)
    //     {
    //         pagedQuery = orderBy(query)
    //             .Skip(pageNumber * pageSize)
    //             .Take(pageSize)
    //             .Select(selector);
    //     }
    //     else
    //     {
    //         pagedQuery = query
    //             .Skip(pageNumber * pageSize)
    //             .Take(pageSize)
    //             .Select(selector);
    //     }
    //
    //     var items = await pagedQuery.ToListAsync();
    //     var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
    //
    //     return new PaginatedResult<E>
    //     {
    //         Items = items,
    //         TotalCount = totalCount,
    //         PageNumber = pageNumber,
    //         PageSize = pageSize,
    //         TotalPages = totalPages
    //     };
    // }

    public IEnumerable<E> RunQuery<E>(string query, Dictionary<String, String>? parameters) where E : class
    {
        object[]? sqlParams = parameters?.Select(p => new NpgsqlParameter(p.Key, p.Value))
            .ToArray();
        return sqlParams != null
            ? _context.Database.SqlQueryRaw<E>(query, parameters: sqlParams).AsEnumerable()
            : _context.Database.SqlQueryRaw<E>(query).AsEnumerable();
    }
    
    public IEnumerable<E> RunQueryAsync<E>(string query, Dictionary<string, string>? parameters) where E : class
    {
        throw new NotImplementedException();
    }

    public T Insert(T entity)
    {
        _context.Add(entity);
        _context.SaveChanges();
        return entity;
    }

    async Task<T> IRepository<T>.InsertAsync(T entity)
    {
        _context.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    async Task<T> IRepository<T>.UpdateAsync(T entity)
    {
        _context.Update(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public T Update(T entity)
    {
        _context.Update(entity);
        _context.SaveChanges();
        return entity;
    }

    public Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
    {
        return entities.AnyAsync(predicate);
    }
}