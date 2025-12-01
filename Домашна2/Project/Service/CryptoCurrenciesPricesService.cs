using Domain.Models;
using Repository.Interfaces;

namespace Service;

public class CryptoCurrenciesPricesService
{
    private readonly IRepository<Cryptocurrencyprice> _cryptoPricesRepository;
    private readonly CryptoCurrenciesService _cryptoService;

    public CryptoCurrenciesPricesService(IRepository<Cryptocurrencyprice> cryptoPricesRepository, CryptoCurrenciesService cryptoService)
    {
        _cryptoPricesRepository = cryptoPricesRepository;
        _cryptoService = cryptoService;
    }

    public async Task<List<Cryptocurrencyprice>> GetAllPricesByCryptoIdAsync(int id)
    {
        throw new NotImplementedException();
    }
    
}