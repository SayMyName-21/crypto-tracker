import {ChangeDetectorRef, Component, OnInit, ViewChild} from '@angular/core';
import {ActivatedRoute, Router} from '@angular/router';
import {Cryptocurrency, CryptoService, TechnicalAnalysis} from '../../services/crypto.service';
import {CommonModule} from '@angular/common';
import {ChartModule} from 'primeng/chart';
import {Observable} from 'rxjs';
import {UIChart} from 'primeng/chart';

@Component({
  selector: 'app-crypto-detail',
  standalone: true,
  imports: [CommonModule, ChartModule, UIChart],
  templateUrl: './crypto-detail.component.html',
  styleUrls: ['./crypto-detail.component.css']
})
export class CryptoDetailComponent implements OnInit {
  currency!: Cryptocurrency;
  technicalAnalysis?: TechnicalAnalysis;
  oscillators: any[] = [];
  movingAverages: any[] = [];
  selectedTimeframe: 'daily' | 'weekly' | 'monthly' = 'daily';
  timeframes = [7, 30, 90, 365, 3650];
  selectedDays: number = 7;
  prices!: Observable<Cryptocurrency[]>;
  chartData: any;
  chartOptions: any;
  @ViewChild('chart') chart!: UIChart;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private cryptoService: CryptoService,
    private cdr: ChangeDetectorRef
  ) {
  }

  ngOnInit(): void {
    console.log('=== DETAIL COMPONENT ngOnInit CALLED ===');
    this.route.params.subscribe(params => {
      console.log('Route params received:', params);
      const id = +params['id'];
      console.log('Extracted ID:', id, 'Type:', typeof id);

      if (!id || isNaN(id)) {
        console.error('Invalid ID:', id);
        return;
      }

      console.log('Calling getHistoricalPrices for ID:', id);

      this.cryptoService.getHistoricalPrices(id, 1).subscribe({
        next: (data) => {
          console.log('=== getHistoricalPrices SUCCESS ===');
          console.log('Data received:', data);
          console.log('Data length:', data?.length);
          console.log('First item:', data?.[0]);

          if (data && data.length > 0) {
            this.currency = data[0];
            console.log('Currency assigned:', this.currency);
            this.initChartOptions();
            this.loadTechnicalAnalysis(id);
            this.loadHistoricalData(id, this.selectedDays);
            this.cdr.detectChanges();
          } else {
            console.error('No data received or empty array');
          }
        },
        error: (error) => {
          console.error('=== getHistoricalPrices ERROR ===');
          console.error('Error:', error);
          console.error('Status:', error.status);
          console.error('Message:', error.message);
        }
      });
    });
  }

  loadTechnicalAnalysis(id: number): void {
    this.cryptoService.getTechnicalAnalysis(id).subscribe({
      next: (data) => {
        this.technicalAnalysis = data;
        this.updateIndicators();
        this.cdr.detectChanges();
        console.log('Technical Analysis:', data);
      },
      error: (error) => {
        console.error('Error loading technical analysis:', error);
        this.cdr.detectChanges();
      }
    });
  }

  updateIndicators(): void {
    if (!this.technicalAnalysis) return;

    let analysis;
    switch (this.selectedTimeframe) {
      case 'daily':
        analysis = this.technicalAnalysis.dailyAnalysis;
        break;
      case 'weekly':
        analysis = this.technicalAnalysis.weeklyAnalysis;
        break;
      case 'monthly':
        analysis = this.technicalAnalysis.monthlyAnalysis;
        break;
    }

    this.oscillators = analysis.indicatorSignals.filter(
      indicator => indicator.type === 'Oscillator'
    );
    this.movingAverages = analysis.indicatorSignals.filter(
      indicator => indicator.type === 'Moving Average'
    );
    this.cdr.detectChanges();
  }

  selectTimeframe(timeframe: 'daily' | 'weekly' | 'monthly'): void {
    this.selectedTimeframe = timeframe;
    this.updateIndicators();
  }

  loadHistoricalData(id: number, days: number): void {
    this.selectedDays = days;

    console.log(this.selectedDays);

    this.cryptoService.getHistoricalPrices(id, days)
      .pipe().subscribe({
      next: (data) => {
        const newData = this.prepareChartData(data);

        this.chartData = {...newData, datasets: [...newData.datasets]};
        this.chartOptions = {...this.chartOptions};

        this.cdr.detectChanges();

        setTimeout(() => {
          this.chart?.chart?.update();
          this.cdr.detectChanges();
        }, 30);
      },
      error: (error) => {
        console.error('Error loading historical data:', error);
        this.cdr.detectChanges();
      }
    });
  }

  navigateToLstmPrediction() {
    this.router.navigate(['/ai', this.currency!.rank]);
  }

  prepareChartData(historicalData: Cryptocurrency[]): any {
    console.log('Preparing chart data with:', historicalData);
    const sortedData = [...historicalData].reverse();

    const labels = sortedData.map((item, index) => {
      const date = new Date();
      date.setDate(date.getDate() - (sortedData.length - 1 - index));
      return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    });

    const prices = sortedData.map(item => item.price);

    console.log('Chart labels:', labels);
    console.log('Chart prices:', prices);

    return {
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

  getDecisionColor(decision: string): string {
    if (decision.includes('STRONG BUY')) return 'text-green-500';
    if (decision.includes('BUY')) return 'text-green-400';
    if (decision.includes('STRONG SELL')) return 'text-red-500';
    if (decision.includes('SELL')) return 'text-red-400';
    if (decision.includes('HOLD') || decision.includes('NEUTRAL')) return 'text-yellow-400';
    return 'text-gray-400';
  }

  getSignalColor(signal: string): string {
    if (signal === 'BUY') return 'text-green-400';
    if (signal === 'SELL') return 'text-red-400';
    if (signal === 'HOLD') return 'text-yellow-400';
    return 'text-gray-400';
  }

  getSignalBadgeColor(signal: string): string {
    if (signal === 'BUY') return 'bg-green-900/30 text-green-400 border-green-500/30';
    if (signal === 'SELL') return 'bg-red-900/30 text-red-400 border-red-500/30';
    if (signal === 'HOLD') return 'bg-yellow-900/30 text-yellow-400 border-yellow-500/30';
    if (signal === 'INSUFFICIENT DATA') return 'bg-gray-900/30 text-gray-400 border-gray-500/30';
    return 'bg-gray-900/30 text-gray-400 border-gray-500/30';
  }

  getSelectedAnalysis() {
    if (!this.technicalAnalysis) return null;
    let analysis;
    switch (this.selectedTimeframe) {
      case 'daily':
        analysis = this.technicalAnalysis.dailyAnalysis;
        this.oscillators = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Oscillator'
        );
        this.movingAverages = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Moving Average'
        );
        return this.technicalAnalysis.dailyAnalysis;
      case 'weekly':
        analysis = this.technicalAnalysis.weeklyAnalysis;
        this.oscillators = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Oscillator'
        );
        this.movingAverages = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Moving Average'
        );
        return this.technicalAnalysis.weeklyAnalysis;
      case 'monthly':
        analysis = this.technicalAnalysis.monthlyAnalysis;
        this.oscillators = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Oscillator'
        );
        this.movingAverages = analysis.indicatorSignals.filter(
          indicator => indicator.type === 'Moving Average'
        );
        return this.technicalAnalysis.monthlyAnalysis;
    }
  }
}
