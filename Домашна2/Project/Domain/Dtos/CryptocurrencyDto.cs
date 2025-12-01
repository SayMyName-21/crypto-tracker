namespace Domain.Dtos;

public class CryptocurrencyDto
{
    // These names match the TypeScript interface Cryptocurrency.
    // .NET will automatically convert these to camelCase in the JSON response.
    public CryptocurrencyDto(int rank, string name, string symbol, decimal price, decimal marketCap, decimal volume24H, decimal change24H, decimal supply)
    {
        Rank = rank;
        Name = name;
        Symbol = symbol;
        Price = price;
        MarketCap = marketCap;
        Volume24H = volume24H;
        Change24H = change24H;
        Supply = supply;
    }

    public CryptocurrencyDto()
    {
    }

    public int Rank { get; set; }
    public string Name { get; set; }
    public string Symbol { get; set; }
    public decimal Price { get; set; }
    public decimal MarketCap { get; set; }
    public decimal Volume24H { get; set; }
    public decimal Change24H { get; set; }
    public decimal Supply { get; set; }
}