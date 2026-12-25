import { Routes } from '@angular/router';
import { adminGuard, authGuard, checkerGuard, ownerGuard, seekerGuard } from './core/guards/auth.guards';
import { AdminDashboardComponent } from './features/admin/admin-dashboard.component';
import { AdminRegistryComponent } from './features/admin/admin-registry.component';
import { CheckerDashboardComponent } from './features/checker/checker-dashboard.component';
import { FakePaymentComponent } from './features/payments/fake-payment.component';
import { PaymentVerifyComponent } from './features/payments/payment-verify.component';
import { ForgotPasswordComponent } from './features/auth/forgot-password.component';
import { LoginComponent } from './features/auth/login.component';
import { ProfileComponent } from './features/auth/profile.component';
import { RegisterComponent } from './features/auth/register.component';
import { ResetPasswordComponent } from './features/auth/reset-password.component';
import { VerifyEmailComponent } from './features/auth/verify-email.component';
import { VerifyPhoneComponent } from './features/auth/verify-phone.component';
import { AboutComponent } from './features/info/about.component';
import { ContactComponent } from './features/info/contact.component';
import { PublicCheckComponent } from './features/info/public-check.component';
import { LandingComponent } from './features/landing/landing.component';
import { ListingDetailComponent } from './features/listings/listing-detail.component';
import { ListingSearchComponent } from './features/listings/listing-search.component';
import { ShortTermComponent } from './features/listings/short-term.component';
import { VerificationComponent } from './features/verification/verification.component';
import { NotificationsComponent } from './features/notifications/notifications.component';
import { OwnerDashboardComponent } from './features/owner/owner-dashboard.component';
import { OwnerHistoryComponent } from './features/owner/owner-history.component';
import { OwnerInquiriesComponent } from './features/owner/owner-inquiries.component';
import { OwnerLayoutComponent } from './features/owner/owner-layout.component';
import { OwnerListingEditorComponent } from './features/owner/owner-listing-editor.component';
import { OwnerListingsComponent } from './features/owner/owner-listings.component';
import { OwnerPaymentsComponent } from './features/owner/owner-payments.component';
import { OwnerStayRequestsComponent } from './features/owner/owner-stay-requests.component';
import { HousingNeedsComponent } from './features/seeker/housing-needs.component';
import { MatchAlertsComponent } from './features/seeker/match-alerts.component';
import { SeekerFavoritesComponent } from './features/seeker/seeker-favorites.component';
import { SeekerStayRequestsComponent } from './features/seeker/seeker-stay-requests.component';
import { SeekerInquiriesComponent } from './features/seeker/seeker-inquiries.component';
import { PlaceholderPageComponent } from './shared/components/placeholder-page.component';

export const routes: Routes = [
  { path: '', component: LandingComponent },
  { path: 'about', component: AboutComponent },
  { path: 'contact', component: ContactComponent },
  { path: 'check', component: PublicCheckComponent },
  { path: 'listings', component: ListingSearchComponent },
  { path: 'short-term', component: ShortTermComponent },
  { path: 'listings/:id', canActivate: [authGuard], component: ListingDetailComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'verify-email', component: VerifyEmailComponent },
  { path: 'verify-phone', component: VerifyPhoneComponent },
  { path: 'forgot-password', component: ForgotPasswordComponent },
  { path: 'reset-password', component: ResetPasswordComponent },
  { path: 'profile', canActivate: [authGuard], component: ProfileComponent },
  { path: 'verification', canActivate: [authGuard], component: VerificationComponent },
  { path: 'notifications', canActivate: [authGuard], component: NotificationsComponent },
  { path: 'seeker/needs', canActivate: [seekerGuard], component: HousingNeedsComponent },
  { path: 'seeker/matches', canActivate: [seekerGuard], component: MatchAlertsComponent },
  { path: 'seeker/inquiries', canActivate: [seekerGuard], component: SeekerInquiriesComponent },
  { path: 'seeker/favorites', canActivate: [seekerGuard], component: SeekerFavoritesComponent },
  { path: 'seeker/stay-requests', canActivate: [seekerGuard], component: SeekerStayRequestsComponent },
  {
    path: 'owner',
    canActivate: [ownerGuard],
    component: OwnerLayoutComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: OwnerDashboardComponent },
      { path: 'listings', component: OwnerListingsComponent },
      { path: 'listings/new', component: OwnerListingEditorComponent },
      { path: 'listings/:id/edit', component: OwnerListingEditorComponent },
      { path: 'listings/:id/inquiries', component: OwnerInquiriesComponent },
      { path: 'payments', component: OwnerPaymentsComponent },
      { path: 'stay-requests', component: OwnerStayRequestsComponent },
      { path: 'history', component: OwnerHistoryComponent },
      { path: 'notifications', component: NotificationsComponent },
      { path: 'settings', component: ProfileComponent }
    ]
  },
  { path: 'payments/fake', canActivate: [authGuard], component: FakePaymentComponent },
  { path: 'payments/verify', canActivate: [authGuard], component: PaymentVerifyComponent },
  { path: 'checker', canActivate: [checkerGuard], component: CheckerDashboardComponent },
  {
    path: 'admin',
    canActivate: [adminGuard],
    component: AdminDashboardComponent
  },
  {
    path: 'admin/registry',
    canActivate: [adminGuard],
    component: AdminRegistryComponent
  },
  { path: '**', redirectTo: '' }
];
