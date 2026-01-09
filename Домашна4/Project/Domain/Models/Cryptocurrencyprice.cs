using System;
using System.Collections.Generic;

namespace Domain.Models;

public partial class Cryptocurrencyprice
{
    public int Cryptocurrencyid { get; set; }
    
    public DateTime Timestamp { get; set; }

    public decimal? Open { get; set; }

    public decimal? High { get; set; }

    public decimal? Low { get; set; }

    public decimal? Close { get; set; }

    public decimal? Volume { get; set; }

    public decimal? Quotevolume { get; set; }

    public int? Numbertrades { get; set; }

    public decimal? Range { get; set; }

    public decimal? Change { get; set; }

    public virtual Cryptocurrency Cryptocurrency { get; set; } = null!;
}
