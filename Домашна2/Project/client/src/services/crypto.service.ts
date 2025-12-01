import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable } from 'rxjs';

export interface Cryptocurrency {
  rank: number;
  name: string;
  symbol: string;
  price: number;
  marketCap: number;
  volume24H: number;
  change24H: number;
  supply: number;
}

@Injectable({
  providedIn: 'root'
})
export class CryptoService {
  private cryptocurrenciesSubject = new BehaviorSubject<Cryptocurrency[]>([]);
  public cryptocurrencies$: Observable<Cryptocurrency[]> = this.cryptocurrenciesSubject.asObservable();

  constructor(private http: HttpClient) {
    this.loadCryptocurrencies();
  }

  private loadCryptocurrencies(): void {
    this.http.get<Cryptocurrency[]>('http://localhost:5185/api/cryptocurrency/currencies')
      .subscribe({
        next: (data) => {
          this.cryptocurrenciesSubject.next(data);
        },
        error: (error) => {
          console.error('Error fetching cryptocurrencies:', error);
          // Fallback to mock data if API fails
          this.generateMockData(1000);
        }
      });
  }

  private generateMockData(count: number): void {
    const data: Cryptocurrency[] = [];
    const baseNames = ["Coin", "Token", "Protocol", "Chain", "Finance", "Labs", "Network"];
    const prefixes = ["Alpha", "Beta", "Zen", "Neo", "Quantum", "Hyper", "Terra", "Luna", "Sol", "Aero"];
    const symbols = ["ABC", "XYZ", "QRT", "LMN", "PQR", "STU", "VWX", "YZA", "BCD", "EFG"];

    for (let i = 1; i <= count; i++) {
      const prefix = prefixes[i % prefixes.length];
      const baseName = baseNames[Math.floor(Math.random() * baseNames.length)];
      const name = `${prefix}${baseName}${i > 10 ? ' ' + Math.floor(Math.random() * 99) : ''}`;
      const symbol = i <= 10
        ? ["BTC", "ETH", "SOL", "BNB", "XRP", "ADA", "DOGE", "AVAX", "DOT", "MATIC"][i - 1]
        : `${symbols[Math.floor(Math.random() * symbols.length)]}${i}`;

      const rankFactor = 1 / Math.log(i + 1);
      const basePrice = 10000 * rankFactor * (0.5 + Math.random());
      const price = Math.max(0.0001, basePrice);
      const marketCap = 100000000000 * rankFactor * (0.5 + Math.random());
      const volume24H = marketCap * (0.01 + Math.random() * 0.05);
      const change24H = (Math.random() * 6) - 3;
      const supply = Math.round(marketCap / price * (0.8 + Math.random() * 0.4));

      data.push({
        rank: i,
        name,
        symbol,
        price,
        marketCap,
        volume24H,
        change24H,
        supply
      });
    }

    this.cryptocurrenciesSubject.next(data);
  }

  getCryptocurrencies(): Observable<Cryptocurrency[]> {
    return this.cryptocurrencies$;
  }

  getCryptocurrencyBySymbol(symbol: string): Cryptocurrency | undefined {
    return this.cryptocurrenciesSubject.value.find(c => c.symbol === symbol);
  }

  formatNumber(num: number): string {
    return new Intl.NumberFormat('en-US', {
      notation: 'compact',
      compactDisplay: 'short',
      maximumFractionDigits: 1
    }).format(num);
  }

  formatCurrency(num: number, decimals: number = 2): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals,
    }).format(num);
  }
}
