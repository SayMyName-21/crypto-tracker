import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { CryptoService, Cryptocurrency } from '../../services/crypto.service';
import { Observable } from 'rxjs';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-crypto-list',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './crypto-list.component.html',
  styleUrls: ['./crypto-list.component.css']
})
export class CryptoListComponent implements OnInit {
  cryptocurrencies$: Observable<Cryptocurrency[]>;

  constructor(
    private cryptoService: CryptoService,
    private router: Router
  ) {
    this.cryptocurrencies$ = this.cryptoService.getCryptocurrencies();
  }

  ngOnInit(): void {
  }

  onCryptoClick(symbol: string): void {
    this.router.navigate(['/detail', symbol]);
  }

  formatNumber(num: number): string {
    return this.cryptoService.formatNumber(num);
  }

  formatCurrency(num: number, decimals: number = 2): string {
    return this.cryptoService.formatCurrency(num, decimals);
  }

  getPriceDecimals(price: number): number {
    return price >= 1 ? 2 : 4;
  }
}
