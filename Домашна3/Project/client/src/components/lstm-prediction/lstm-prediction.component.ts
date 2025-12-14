// lstm-prediction.component.ts
import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { ChartModule } from 'primeng/chart';
import { HttpClient } from '@angular/common/http';

interface PredictionPoint {
  date: string;
  predictedPrice: number;
  actualPrice: number;
  confidence: {
    lower: number;
    upper: number;
    confidenceLevel: number;
  };
  trend: string;
}

interface ModelMetrics {
  rmse: number;
  mape: number;
  rSquared: number;
  mae: number;
  epochsTrained: number;
  trainingLoss: number;
  validationLoss: number;
}

interface LstmPrediction {
  cryptoId: number;
  cryptoName: string;
  predictions: PredictionPoint[];
  metrics: ModelMetrics;
  trainedOn: string;
  lookbackPeriod: number;
  trainingDataPoints: number;
}

@Component({
  selector: 'app-lstm-prediction',
  standalone: true,
  imports: [CommonModule, ChartModule],
  templateUrl: './lstm-prediction.component.html',
  styleUrls: ['./lstm-prediction.component.css']
})
export class LstmPredictionComponent implements OnInit {
  cryptoId: number = 0;
  prediction: LstmPrediction | null = null;
  loading: boolean = true;
  error: string | null = null;

  chartData: any;
  chartOptions: any;

  selectedDaysAhead: number = 7;
  daysAheadOptions: number[] = [1, 3, 7, 14, 30];

  // Change this to your actual API URL
  private apiUrl = 'http://localhost:5000'; // or whatever port your .NET API runs on

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.cryptoId = Number(this.route.snapshot.paramMap.get('id'));
    this.setupChartOptions();
    this.loadPrediction();
  }

  loadPrediction() {
    this.loading = true;
    this.error = null;
    this.prediction = null;
    this.cdr.detectChanges();

    const url = `http://localhost:5185/api/lstmprediction/${this.cryptoId}/predict?daysAhead=${this.selectedDaysAhead}`;
    console.log('Fetching prediction from:', url);

    this.http.get<LstmPrediction>(url).subscribe({
      next: (data) => {
        console.log('Prediction data received:', data);
        this.prediction = data;
        this.setupChartData();
        this.loading = false;
        this.cdr.detectChanges();
        console.log('Loading set to false, change detection triggered');
      },
      error: (err) => {
        console.error('Error loading prediction:', err);
        this.error = err.error?.message || 'Failed to load prediction. Model may need training.';
        this.loading = false;
        this.cdr.detectChanges();
      },
      complete: () => {
        console.log('HTTP request completed');
      }
    });
  }

  setupChartData() {
    if (!this.prediction || !this.prediction.predictions || this.prediction.predictions.length === 0) {
      console.warn('No prediction data available for chart');
      return;
    }

    console.log('Setting up chart with predictions:', this.prediction.predictions.length);

    const labels = this.prediction.predictions.map(p =>
      new Date(p.date).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
    );

    const predictedPrices = this.prediction.predictions.map(p => p.predictedPrice);
    const lowerBounds = this.prediction.predictions.map(p => p.confidence.lower);
    const upperBounds = this.prediction.predictions.map(p => p.confidence.upper);

    this.chartData = {
      labels: labels,
      datasets: [
        {
          label: 'Predicted Price',
          data: predictedPrices,
          borderColor: '#10b981',
          backgroundColor: 'rgba(16, 185, 129, 0.1)',
          borderWidth: 3,
          fill: false,
          tension: 0.4,
          pointRadius: 5,
          pointHoverRadius: 7,
          pointBackgroundColor: '#10b981',
          pointBorderColor: '#ffffff',
          pointBorderWidth: 2
        },
        {
          label: 'Upper Bound (95%)',
          data: upperBounds,
          borderColor: '#6b7280',
          backgroundColor: 'rgba(107, 114, 128, 0.1)',
          borderWidth: 1,
          borderDash: [5, 5],
          fill: '+1',
          tension: 0.4,
          pointRadius: 0
        },
        {
          label: 'Lower Bound (95%)',
          data: lowerBounds,
          borderColor: '#6b7280',
          backgroundColor: 'rgba(107, 114, 128, 0.1)',
          borderWidth: 1,
          borderDash: [5, 5],
          fill: false,
          tension: 0.4,
          pointRadius: 0
        }
      ]
    };

    console.log('Chart data setup complete');
  }

  setupChartOptions() {
    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      interaction: {
        mode: 'index',
        intersect: false
      },
      plugins: {
        legend: {
          display: true,
          position: 'top',
          labels: {
            color: '#9ca3af',
            font: { size: 12, family: 'Inter, system-ui, sans-serif' },
            padding: 15,
            usePointStyle: true
          }
        },
        tooltip: {
          mode: 'index',
          intersect: false,
          backgroundColor: 'rgba(17, 24, 39, 0.95)',
          titleColor: '#f3f4f6',
          bodyColor: '#d1d5db',
          borderColor: '#374151',
          borderWidth: 1,
          padding: 12,
          displayColors: true,
          callbacks: {
            label: (context: any) => {
              let label = context.dataset.label || '';
              if (label) {
                label += ': ';
              }
              if (context.parsed.y !== null) {
                label += new Intl.NumberFormat('en-US', {
                  style: 'currency',
                  currency: 'USD'
                }).format(context.parsed.y);
              }
              return label;
            }
          }
        }
      },
      scales: {
        x: {
          grid: {
            color: '#374151',
            drawBorder: false
          },
          ticks: {
            color: '#9ca3af',
            font: { size: 11 }
          }
        },
        y: {
          grid: {
            color: '#374151',
            drawBorder: false
          },
          ticks: {
            color: '#9ca3af',
            font: { size: 11 },
            callback: function(value: any) {
              return '$' + value.toLocaleString();
            }
          }
        }
      }
    };
  }

  onDaysAheadChange(days: number) {
    this.selectedDaysAhead = days;
    this.loadPrediction();
  }

  goBack() {
    this.router.navigate(['/detail', this.cryptoId]);
  }

  formatCurrency(value: number, decimals: number = 2): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals
    }).format(value);
  }

  formatPercentage(value: number): string {
    return `${value.toFixed(2)}%`;
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleDateString('en-US', {
      weekday: 'short',
      year: 'numeric',
      month: 'short',
      day: 'numeric'
    });
  }

  getTrendColor(trend: string): string {
    switch(trend.toLowerCase()) {
      case 'bullish': return 'text-green-400';
      case 'bearish': return 'text-red-400';
      default: return 'text-gray-400';
    }
  }

  getTrendIcon(trend: string): string {
    switch(trend.toLowerCase()) {
      case 'bullish': return '↗';
      case 'bearish': return '↘';
      default: return '→';
    }
  }

  getMetricColor(metricName: string, value: number): string {
    if (metricName === 'rSquared') {
      return value > 0.8 ? 'text-green-400' : value > 0.6 ? 'text-yellow-400' : 'text-red-400';
    }
    if (metricName === 'mape') {
      return value < 5 ? 'text-green-400' : value < 10 ? 'text-yellow-400' : 'text-red-400';
    }
    return 'text-gray-300';
  }

  getMetricQuality(metricName: string, value: number): string {
    if (metricName === 'rSquared') {
      return value > 0.8 ? 'Excellent' : value > 0.6 ? 'Good' : 'Needs Improvement';
    }
    if (metricName === 'mape') {
      return value < 5 ? 'Excellent' : value < 10 ? 'Good' : 'Needs Improvement';
    }
    return '';
  }
}
