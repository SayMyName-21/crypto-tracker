import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CryptoService, Cryptocurrency } from '../../services/crypto.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-crypto-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './crypto-detail.component.html',
  styleUrls: ['./crypto-detail.component.css']
})
export class CryptoDetailComponent implements OnInit {
  currency!: Cryptocurrency;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private cryptoService: CryptoService
  ) {}

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      const symbol = params['symbol'];
      const found = this.cryptoService.getCryptocurrencyBySymbol(symbol);

      if (found) {
        this.currency = found;
      } else {
        this.router.navigate(['/']);
      }
    });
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

  getMaxSupply(): number {
    return this.currency ? Math.round(this.currency.supply * (1 + Math.random() * 0.5)) : 0;
  }

  getAllTimeHigh(): number {
    return this.currency ? this.currency.price * (1.1 + Math.random() * 0.2) : 0;
  }
}
