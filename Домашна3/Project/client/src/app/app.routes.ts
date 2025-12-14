import { Routes } from '@angular/router';
import { CryptoListComponent } from '../components/crypto-list/crypto-list.component';
import { CryptoDetailComponent } from '../components/crypto-detail/crypto-detail.component';
import { LstmPredictionComponent } from '../components/lstm-prediction/lstm-prediction.component';

export const routes: Routes = [
  { path: '', component: CryptoListComponent },
  { path: 'detail/:id', component: CryptoDetailComponent },
  { path: 'ai/:id', component: LstmPredictionComponent },
  { path: '**', redirectTo: '' }
];
