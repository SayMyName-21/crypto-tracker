using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Interfaces;

namespace Service;

public class CryptoCurrenciesService
{
    private readonly IRepository<Cryptocurrency> _cryptocurrenciesRepository;
    private readonly CryptoDbContext _context;

    public CryptoCurrenciesService(IRepository<Cryptocurrency> cryptocurrenciesRepository, CryptoDbContext context)
    {
        _cryptocurrenciesRepository = cryptocurrenciesRepository;
        _context = context;
    }

    public async Task<List<Cryptocurrency>> GetAllCryptocurrencies()
    {
        return await _cryptocurrenciesRepository.GetAllAsync(selector: curr => curr);
    }


    public async Task<Cryptocurrency> GetCryptocurrencyByIdNotNullAsync(int id)
    {
        var cryptocurrency = await _cryptocurrenciesRepository.GetAsync(
            selector: curr => curr,
            predicate: curr => curr.Id == id);

        if (cryptocurrency == null)
        {
            throw new KeyNotFoundException($"Cryptocurrency with id {id} not found");
        }

        return cryptocurrency;
    }

    public async Task<Cryptocurrency> GetCryptocurrencyByIdWithAllPricesNotNullAsync(int id)
    {
        var cryptocurrency = await _cryptocurrenciesRepository.GetAsync(
            selector: curr => curr,
            predicate: curr => curr.Id == id,
            include: curr => curr.Include(c => c.Cryptocurrencyprices));

        if (cryptocurrency == null)
        {
            throw new KeyNotFoundException($"Cryptocurrency with id {id} not found");
        }

        return cryptocurrency;
    }

    public async Task<List<CryptocurrencyDto>> GetLastNDaysOfCryptocurrencyInfoByIdWithAllPricesNotNullAsync(int id,
        int nDays)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-(nDays + 1)).AddHours(-2);
        var dtos = await _context.Cryptocurrencyprices
            .Include(price => price.Cryptocurrency)
            .Where(price => price.Cryptocurrency.Id == id
                            && price.Timestamp >= limit
                            && price.Close != null
                            && price.Volume != null
                            && price.Change != null)
            .OrderByDescending(price => price.Timestamp)
            .Select(price => new CryptocurrencyDto()
            {
                Rank = price.Cryptocurrency.Id,
                Name = price.Cryptocurrency.Symbol,
                Symbol = price.Cryptocurrency.Symbol,
                Price = price.Close!.Value,
                Volume24H = price.Volume!.Value,
                Change24H = price.Change!.Value,
                MarketCap = price.Close!.Value * price.Volume!.Value,
                Supply = price.Volume!.Value * 1000
            })
            .ToListAsync();

        return dtos;
    }

    public async Task<IEnumerable<CryptocurrencyDto>> GetAllCurrenciesWithLatestPricesAsync()
    {
        var dtos = await _context.Cryptocurrencies
            .Select(currency => new
            {
                Currency = currency,
                LatestPrice = _context.Cryptocurrencyprices
                    .Where(price => price.Cryptocurrencyid == currency.Id)
                    .OrderByDescending(price => price.Timestamp)
                    .FirstOrDefault()
            })
            .Where(x => x.LatestPrice != null)
            .Select(x => new CryptocurrencyDto
            {
                Rank = x.Currency.Id,
                Name = x.Currency.Symbol,
                Symbol = x.Currency.Symbol,

                Price = x.LatestPrice!.Close ?? 0,
                Volume24H = x.LatestPrice!.Volume ?? 0,
                Change24H = x.LatestPrice!.Change ?? 0,

                MarketCap = x.LatestPrice!.Close * x.LatestPrice!.Volume ?? 0,
                Supply = (decimal)(x.LatestPrice!.Volume * 1000)!
            })
            .OrderByDescending(dto => dto.Price)
            .ToListAsync();

        return dtos;
    }

    public async Task<List<Cryptocurrencyprice>> GetHistoricalPricesAsync(int cryptoId, int days)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-(days + 1)).AddHours(-2);
        return await _context.Cryptocurrencyprices
            .Include(price => price.Cryptocurrency)
            .Where(price => price.Cryptocurrencyid == cryptoId
                            && price.Timestamp >= limit
                            && price.Close != null)
            .OrderBy(price => price.Timestamp)
            .ToListAsync();
    }

    public async Task<string> GetSymbolByIdAsync(int cryptoId)
    {
        var cryptocurrency = await _cryptocurrenciesRepository.GetAsync(
            selector: curr => curr,
            predicate: curr => curr.Id == cryptoId);

        if (cryptocurrency == null)
        {
            throw new KeyNotFoundException($"Cryptocurrency with id {cryptoId} not found");
        }

        return cryptocurrency.Symbol;
    }
}