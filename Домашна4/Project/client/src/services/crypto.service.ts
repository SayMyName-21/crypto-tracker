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

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasPrevious: boolean;
  hasNext: boolean;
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
    // this.loadCryptocurrencies();
  }

  private loadCryptocurrencies(): void {
    this.http.get<Cryptocurrency[]>('http://localhost:5185/api/cryptocurrency/currencies')
      .subscribe({
        next: (data) => {
          this.cryptocurrenciesSubject.next(data);
        }
      });
  }

  getCryptocurrenciesPaged(pageNumber: number, pageSize: number): Observable<PaginatedResult<Cryptocurrency>> {
    const timestamp = new Date().getTime();
    const url = `http://localhost:5185/api/cryptocurrency/currencies/paged?pageNumber=${pageNumber}&pageSize=${pageSize}&_=${timestamp}`;
    console.log('Fetching from:', url);
    return this.http.get<PaginatedResult<Cryptocurrency>>(url);
  }

  getHistoricalPrices(id: number, days: number): Observable<Cryptocurrency[]> {
    return this.http.get<Cryptocurrency[]>(`http://localhost:5185/api/cryptocurrency/currency/${id}/last/${days}`);
  }

  // move to detail

  getCryptocurrencies(): Observable<Cryptocurrency[]> {
    return this.cryptocurrencies$;
  }

  getCryptocurrencyBySymbol(symbol: string): Cryptocurrency | undefined {
    return this.cryptocurrenciesSubject.value.find(c => c.symbol == symbol);
  }

  getCryptocurrencyById(id: number): Observable<Cryptocurrency | undefined> {
    return this.cryptocurrencies$.pipe(
      map(cryptos => {
        console.log('getCryptocurrencyById - cryptos type:', typeof cryptos);
        console.log('getCryptocurrencyById - cryptos is array:', Array.isArray(cryptos));
        console.log('getCryptocurrencyById - cryptos:', cryptos);

        if (!Array.isArray(cryptos)) {
          console.error('cryptos is not an array!');
          return undefined;
        }

        return cryptos.find(c => c.rank === id);
      })
    );
  }

  getTechnicalAnalysis(id: number): Observable<TechnicalAnalysis> {
    return this.http.get<TechnicalAnalysis>(`http://localhost:5185/api/cryptocurrency/analysis/${id}?type=technical`);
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
