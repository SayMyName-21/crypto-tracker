import { Routes } from '@angular/router';
import { CryptoListComponent } from '../components/crypto-list/crypto-list.component';
import { CryptoDetailComponent } from '../components/crypto-detail/crypto-detail.component';

export const routes: Routes = [
  { path: '', component: CryptoListComponent },
  { path: 'detail/:id', component: CryptoDetailComponent },
  { path: '**', redirectTo: '' }
];
