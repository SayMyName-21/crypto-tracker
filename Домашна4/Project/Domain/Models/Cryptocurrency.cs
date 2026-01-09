using System;
using System.Collections.Generic;

namespace Domain.Models;

public partial class Cryptocurrency
{
    public int Id { get; set; }

    public string Symbol { get; set; } = null!;

    public virtual ICollection<Cryptocurrencyprice> Cryptocurrencyprices { get; set; } = new List<Cryptocurrencyprice>();
}
