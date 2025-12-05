import {Component, OnInit} from '@angular/core';
import {ActivatedRoute, Router} from '@angular/router';
import {CryptoService, Cryptocurrency} from '../../services/crypto.service';
import {CommonModule} from '@angular/common';
import {ChartModule, UIChart} from 'primeng/chart';
import {Observable} from 'rxjs';


@Component({
  selector: 'app-crypto-detail',
  standalone: true,
  imports: [CommonModule, ChartModule],
  templateUrl: './crypto-detail.component.html',
  styleUrls: ['./crypto-detail.component.css']
})
export class CryptoDetailComponent implements OnInit {
  currency!: Cryptocurrency;
  timeframes = [7, 30, 90, 365];
  selectedDays: number = 7;
  priceData!: Observable<Cryptocurrency[]>;
  chartData: any;
  chartOptions: any;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private cryptoService: CryptoService
  ) {
  }

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      const id = +params['id'];

      this.cryptoService.getCryptocurrencyById(id).subscribe(found => {
        if (found) {
          this.currency = found;
          this.loadHistoricalData(id, this.selectedDays);
          this.initChartOptions();
        } else {
          this.router.navigate(['/']);
        }
      });
    });
  }

  loadHistoricalData(id: number, days: number): void {
    this.selectedDays = days;
    this.cryptoService.getHistoricalPrices(id, days).subscribe(data => {
      this.prepareChartData(data);
    });
  }

  prepareChartData(historicalData: Cryptocurrency[]): void {
    console.log('Preparing chart data with:', historicalData);
    const labels = historicalData.map((item, index) => {
      const date = new Date();
      date.setDate(date.getDate() - (historicalData.length - 1 - index));

      return date.toLocaleDateString('en-US', {month: 'short', day: 'numeric'});
    });

    const prices = historicalData.map(item => item.price);

    console.log('Chart labels:', labels);
    console.log('Chart prices:', prices);

    this.chartData = {
      labels: labels,
      datasets: [
        {
          label: `${this.currency.symbol} Price`,
          data: prices,
          fill: true,
          borderColor: '#10b981',
          backgroundColor: 'rgba(16, 185, 129, 0.1)',
          tension: 0.4,
          pointRadius: 0,
          pointHoverRadius: 6,
          pointHoverBackgroundColor: '#10b981',
          pointHoverBorderColor: '#fff',
          pointHoverBorderWidth: 2
        }
      ]
    };
  }

  initChartOptions(): void {
    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          display: false
        },
        tooltip: {
          mode: 'index',
          intersect: false,
          backgroundColor: 'rgba(31, 41, 55, 0.9)',
          titleColor: '#f3f4f6',
          bodyColor: '#f3f4f6',
          borderColor: '#4b5563',
          borderWidth: 1,
          padding: 12,
          displayColors: false,
          callbacks: {
            label: (context: any) => {
              return `Price: ${this.formatCurrency(context.parsed.y, this.getPriceDecimals())}`;
            }
          }
        }
      },
      scales: {
        x: {
          grid: {
            color: 'rgba(75, 85, 99, 0.2)',
            drawBorder: false
          },
          ticks: {
            color: '#9ca3af',
            maxRotation: 0,
            autoSkipPadding: 20
          }
        },
        y: {
          grid: {
            color: 'rgba(75, 85, 99, 0.2)',
            drawBorder: false
          },
          ticks: {
            color: '#9ca3af',
            callback: (value: any) => {
              return this.formatCurrency(value, this.getPriceDecimals());
            }
          }
        }
      },
      interaction: {
        mode: 'nearest',
        axis: 'x',
        intersect: false
      }
    };
  }

  onTimeframeChange(days: number): void {
    if (this.currency) {
      this.loadHistoricalData(this.currency.rank, days);
    }
  }

  goBack(): void {
    this.router.navigate(['/']);
  }

  formatCurrency(num: number, decimals: number = 2): string {
    return this.cryptoService.formatCurrency(num, decimals);
  }

  formatNumber(num: number): string {
    return new Intl.NumberFormat('en-US').format(num);
  }

  getPriceDecimals(): number {
    return this.currency && this.currency.price >= 1 ? 2 : 4;
  }

  // getMaxSupply(): number {
  //   return this.currency ? Math.round(this.currency.supply * (1 + Math.random() * 0.5)) : 0;
  // }
  //
  // getAllTimeHigh(): number {
  //   return this.currency ? this.currency.price * (1.1 + Math.random() * 0.2) : 0;
  // }
}
