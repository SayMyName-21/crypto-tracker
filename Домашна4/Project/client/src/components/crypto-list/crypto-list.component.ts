import {ChangeDetectorRef, Component, OnInit} from '@angular/core';
import { Router } from '@angular/router';
import { CryptoService, Cryptocurrency, PaginatedResult } from '../../services/crypto.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-crypto-list',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './crypto-list.component.html',
  styleUrls: ['./crypto-list.component.css']
})
export class CryptoListComponent implements OnInit {
  cryptocurrencies: Cryptocurrency[] = [];
  currentPage = 0;
  pageSize = 10;
  totalPages = 0;
  totalCount = 0;
  isLoading = false;
  Math = Math;

  constructor(
    private cryptoService: CryptoService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    console.log("Initializing CryptoListComponent");
    this.loadPage(0);
    this.cdr.detectChanges();
  }

  loadPage(pageNumber: number): void {
    this.isLoading = true;
    this.cryptoService.getCryptocurrenciesPaged(pageNumber, this.pageSize)
      .subscribe({
        next: (result: PaginatedResult<Cryptocurrency>) => {
          this.cryptocurrencies = result.items;
          this.currentPage = result.pageNumber;
          this.totalPages = result.totalPages;
          this.totalCount = result.totalCount;
          this.isLoading = false;
          this.cdr.detectChanges();
          console.log(result);
          console.log("loading done")
        },
        error: (err) => {
          console.error('Error loading cryptocurrencies:', err);
          this.isLoading = false;
        }
      });
  }

  onCryptoClick(id: number): void {
    console.log(id);
    this.router.navigate(['/detail', id]);
    console.log("going to " + id);
  }

  nextPage(): void {
    console.log('Next page clicked. Current:', this.currentPage, 'Total:', this.totalPages);
    if (this.currentPage < this.totalPages - 1) {
      this.loadPage(this.currentPage + 1);
      this.cdr.detectChanges();
    } else {
      console.log('Already on last page');
    }
  }

  previousPage(): void {
    console.log('Previous page clicked. Current:', this.currentPage);
    if (this.currentPage > 0) {
      this.loadPage(this.currentPage - 1);
      this.cdr.detectChanges();
    } else {
      console.log('Already on first page');
    }
  }

  goToPage(pageNumber: number): void {
    console.log('Go to page clicked:', pageNumber);
    if (pageNumber >= 0 && pageNumber < this.totalPages) {
      this.loadPage(pageNumber);
      this.cdr.detectChanges();
    } else {
      console.log('Invalid page number:', pageNumber);
    }
  }

  getPageNumbers(): number[] {
    const pages: number[] = [];
    const maxPagesToShow = 5;
    let startPage = Math.max(0, this.currentPage - Math.floor(maxPagesToShow / 2));
    let endPage = Math.min(this.totalPages - 1, startPage + maxPagesToShow - 1);

    if (endPage - startPage < maxPagesToShow - 1) {
      startPage = Math.max(0, endPage - maxPagesToShow + 1);
    }

    for (let i = startPage; i <= endPage; i++) {
      pages.push(i);
    }

    return pages;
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
