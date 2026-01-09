using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Interfaces;

namespace Service;

public class CryptoCurrenciesService
{
    private readonly IRepository<Cryptocurrency> _cryptocurrenciesRepository;
    private readonly IRepository<Cryptocurrencyprice> _cryptocurrencyPricesRepository;

    public CryptoCurrenciesService(
        IRepository<Cryptocurrency> cryptocurrenciesRepository, 
        IRepository<Cryptocurrencyprice> cryptocurrencyPricesRepository)
    {
        _cryptocurrenciesRepository = cryptocurrenciesRepository;
        _cryptocurrencyPricesRepository = cryptocurrencyPricesRepository;
    }

    public async Task<List<Cryptocurrency>> GetAllCryptocurrencies()
    {
        return await _cryptocurrenciesRepository.GetAllAsync(selector: curr => curr);
    }
    
    public async Task<PaginatedResult<CryptocurrencyDto>> GetAllCurrenciesWithLatestPricesPaginatedAsync(int pageNumber, int pageSize)
    {
        var results = await _cryptocurrenciesRepository.GetAllAsync(
            include: query => query.Include(c => c.Cryptocurrencyprices),
            selector: c => new
            {
                Currency = c,
                LatestPrice = c.Cryptocurrencyprices
                    .OrderByDescending(p => p.Timestamp)
                    .FirstOrDefault()
            }
        );

        var filteredResults = results
            .Where(x => x.LatestPrice != null)
            .Select(x => new CryptocurrencyDto
            {
                Rank = x.Currency.Id,
                Name = x.Currency.Symbol,
                Symbol = x.Currency.Symbol,
                Price = x.LatestPrice!.Close ?? 0,
                Volume24H = x.LatestPrice!.Volume ?? 0,
                Change24H = x.LatestPrice!.Change ?? 0,
                MarketCap = (x.LatestPrice!.Close ?? 0) * (x.LatestPrice!.Volume ?? 0),
                Supply = (decimal)(x.LatestPrice!.Volume * 1000 ?? 0)
            })
            .OrderByDescending(dto => dto.Price)
            .ToList();

        var totalCount = filteredResults.Count;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        
        var items = filteredResults
            .Skip(pageNumber * pageSize)
            .Take(pageSize)
            .ToList();

        return new PaginatedResult<CryptocurrencyDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalPages = totalPages
        };
    }

    public async Task<IEnumerable<CryptocurrencyDto>> GetAllCurrenciesWithLatestPricesAsync()
    {
        var results = await _cryptocurrenciesRepository.GetAllAsync(
            include: query => query.Include(c => c.Cryptocurrencyprices),
            selector: c => new
            {
                Currency = c,
                LatestPrice = c.Cryptocurrencyprices
                    .OrderByDescending(p => p.Timestamp)
                    .FirstOrDefault()
            }
        );

        return results
            .Where(x => x.LatestPrice != null)
            .Select(x => new CryptocurrencyDto
            {
                Rank = x.Currency.Id,
                Name = x.Currency.Symbol,
                Symbol = x.Currency.Symbol,
                Price = x.LatestPrice!.Close ?? 0,
                Volume24H = x.LatestPrice!.Volume ?? 0,
                Change24H = x.LatestPrice!.Change ?? 0,
                MarketCap = (x.LatestPrice!.Close ?? 0) * (x.LatestPrice!.Volume ?? 0),
                Supply = (decimal)(x.LatestPrice!.Volume * 1000 ?? 0)
            })
            .OrderByDescending(dto => dto.Price);
    }

    public async Task<Cryptocurrency> GetCryptocurrencyByIdNotNullAsync(int id)
    {
        var cryptocurrency = await _cryptocurrenciesRepository.GetAsync(
            selector: curr => curr,
            predicate: curr => curr.Id == id);

        if (cryptocurrency == null) throw new KeyNotFoundException($"ID {id} not found");
        return cryptocurrency;
    }

    public async Task<List<CryptocurrencyDto>> GetLastNDaysOfCryptocurrencyInfoByIdWithAllPricesNotNullAsync(int id, int nDays)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-(nDays + 1)).AddHours(-2);

        return await _cryptocurrencyPricesRepository.GetAllAsync(
            include: query => query.Include(p => p.Cryptocurrency),
            predicate: p => p.Cryptocurrencyid == id 
                         && p.Timestamp >= limit 
                         && p.Close != null 
                         && p.Volume != null 
                         && p.Change != null,
            selector: p => new CryptocurrencyDto
            {
                Rank = p.Cryptocurrency.Id,
                Name = p.Cryptocurrency.Symbol,
                Symbol = p.Cryptocurrency.Symbol,
                Price = p.Close!.Value,
                Volume24H = p.Volume!.Value,
                Change24H = p.Change!.Value,
                MarketCap = p.Close.Value * p.Volume.Value,
                Supply = p.Volume.Value * 1000
            },
            orderBy: query => query.OrderByDescending(p => p.Timestamp)
        );
    }

    public async Task<List<Cryptocurrencyprice>> GetHistoricalPricesAsync(int cryptoId, int days)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-(days + 1)).AddHours(-2);

        return await _cryptocurrencyPricesRepository.GetAllAsync(
            include: query => query.Include(p => p.Cryptocurrency),
            predicate: p => p.Cryptocurrencyid == cryptoId 
                         && p.Timestamp >= limit 
                         && p.Close != null,
            selector: p => p,
            orderBy: query => query.OrderBy(p => p.Timestamp)
        );
    }

    public async Task<string> GetSymbolByIdAsync(int cryptoId)
    {
        return await _cryptocurrenciesRepository.GetAsync(
            selector: curr => curr.Symbol,
            predicate: curr => curr.Id == cryptoId) 
            ?? throw new KeyNotFoundException($"ID {cryptoId} not found");
    }
}