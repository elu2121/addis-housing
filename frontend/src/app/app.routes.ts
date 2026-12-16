import { Routes } from '@angular/router';
import { adminGuard, authGuard, ownerGuard, seekerGuard } from './core/guards/auth.guards';
import { PlaceholderPageComponent } from './shared/components/placeholder-page.component';

export const routes: Routes = [
  {
    path: '',
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.HOME_TITLE', descKey: 'PAGES.HOME_DESC' }
  },
  {
    path: 'login',
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.LOGIN_TITLE', descKey: 'PAGES.LOGIN_DESC' }
  },
  {
    path: 'register',
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.REGISTER_TITLE', descKey: 'PAGES.REGISTER_DESC' }
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    component: PlaceholderPageComponent,
    data: { titleKey: 'PAGES.PROFILE_TITLE', descKey: 'PAGES.PROFILE_DESC' }
  },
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
