using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Interfaces;

namespace Service;

public class CryptoCurrenciesService
{
    private readonly IRepository<Cryptocurrency>  _cryptocurrenciesRepository;

    public CryptoCurrenciesService(IRepository<Cryptocurrency> cryptocurrenciesRepository)
    {
        _cryptocurrenciesRepository = cryptocurrenciesRepository;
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
}