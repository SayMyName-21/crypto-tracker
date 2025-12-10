import {Injectable} from '@angular/core';
import {HttpClient} from '@angular/common/http';
import {BehaviorSubject, map, Observable} from 'rxjs';

export interface Cryptocurrency {
  rank: number;
  name: string;
  symbol: string;
  price: number;
  volume24H: number;
  change24H: number;
  marketCap: number;
  supply: number;
}

export interface IndicatorSignal {
  name: string;
  type: string;
  latestValue: number;
  signal: string;
  high: number;
  low: number;
}

export interface TimeframeAnalysis {
  timeframe: string;
  timeframeDecision: string;
  latestPrice: number;
  indicatorSignals: IndicatorSignal[];
}

export interface TechnicalAnalysis {
  symbol: string;
  overallDecision: string;
  dailyAnalysis: TimeframeAnalysis;
  weeklyAnalysis: TimeframeAnalysis;
  monthlyAnalysis: TimeframeAnalysis;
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
        }
      });
  }

  getHistoricalPrices(id: number, days: number): Observable<Cryptocurrency[]> {
    return this.http.get<Cryptocurrency[]>(`http://localhost:5185/api/cryptocurrency/currency/${id}/last/${days}`);
  }

  getCryptocurrencies(): Observable<Cryptocurrency[]> {
    return this.cryptocurrencies$;
  }

  getCryptocurrencyBySymbol(symbol: string): Cryptocurrency | undefined {
    return this.cryptocurrenciesSubject.value.find(c => c.symbol == symbol);
  }

  getCryptocurrencyById(id: number): Observable<Cryptocurrency | undefined> {
    return this.cryptocurrencies$.pipe(
      map(cryptos => cryptos.find(c => c.rank === id))
    );
  }

  getTechnicalAnalysis(id: number): Observable<TechnicalAnalysis> {
    return this.http.get<TechnicalAnalysis>(`http://localhost:5185/api/cryptocurrency/analysis/${id}`);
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
