import { Routes } from '@angular/router';
import { adminGuard, authGuard, ownerGuard, seekerGuard } from './core/guards/auth.guards';
import { LoginComponent } from './features/auth/login.component';
import { ProfileComponent } from './features/auth/profile.component';
import { RegisterComponent } from './features/auth/register.component';
import { ListingDetailComponent } from './features/listings/listing-detail.component';
import { ListingSearchComponent } from './features/listings/listing-search.component';
import { PlaceholderPageComponent } from './shared/components/placeholder-page.component';

export const routes: Routes = [
  { path: '', component: ListingSearchComponent },
  { path: 'listings', component: ListingSearchComponent },
  { path: 'listings/:id', component: ListingDetailComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'profile', canActivate: [authGuard], component: ProfileComponent },
  {
    path: 'housing-needs',
    canActivate: [seekerGuard],
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.NEEDS_TITLE', descKey: 'PAGES.NEEDS_DESC' }
  },
  {
    path: 'owner/listings',
    canActivate: [ownerGuard],
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.OWNER_TITLE', descKey: 'PAGES.OWNER_DESC' }
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.ADMIN_TITLE', descKey: 'PAGES.ADMIN_DESC' }
  },
  { path: '**', redirectTo: '' }
];
