import { Routes } from '@angular/router';
import { adminGuard, authGuard, checkerGuard, ownerGuard, seekerGuard } from './core/guards/auth.guards';
import { AdminAssignCheckerComponent } from './features/admin/admin-assign-checker.component';
import { AdminCheckersHubComponent } from './features/admin/admin-checkers-hub.component';
import { AdminDashboardComponent } from './features/admin/admin-dashboard.component';
import { AdminFlaggedPricesComponent } from './features/admin/admin-flagged-prices.component';
import { AdminHouseApprovalComponent } from './features/admin/admin-house-approval.component';
import { AdminOrganizationsComponent } from './features/admin/admin-organizations.component';
import { AdminFeesHubComponent } from './features/admin/admin-fees-hub.component';
import { AdminProblemsHubComponent } from './features/admin/admin-problems-hub.component';
import { AdminPaymentsComponent } from './features/admin/admin-payments.component';
import { AdminRegistryComponent } from './features/admin/admin-registry.component';
import { AdminSystemLogComponent } from './features/admin/admin-system-log.component';
import { AdminUsersHubComponent } from './features/admin/admin-users-hub.component';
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
import { AgreementPrintComponent } from './features/agreements/agreement-print.component';
import { AboutComponent } from './features/info/about.component';
import { FaqComponent } from './features/info/faq.component';
import { TermsComponent } from './features/info/terms.component';
import { ContactComponent } from './features/info/contact.component';
import { PublicCheckComponent } from './features/info/public-check.component';
import { LandingComponent } from './features/landing/landing.component';
import { ListingDetailComponent } from './features/listings/listing-detail.component';
import { ListingSearchComponent } from './features/listings/listing-search.component';
import { MarketComponent } from './features/listings/market.component';
import { ShortTermComponent } from './features/listings/short-term.component';
import { NotificationsComponent } from './features/notifications/notifications.component';
import { GroupRequestsComponent } from './features/owner/group-requests.component';
import { OrganizationApplyComponent } from './features/owner/organization-apply.component';
import { OwnerDashboardComponent } from './features/owner/owner-dashboard.component';
import { OwnerHistoryComponent } from './features/owner/owner-history.component';
import { OwnerInquiriesComponent } from './features/owner/owner-inquiries.component';
import { OwnerListingEditorComponent } from './features/owner/owner-listing-editor.component';
import { OwnerListingsComponent } from './features/owner/owner-listings.component';
import { OwnerPaymentComponent } from './features/owner/owner-payment.component';
import { OwnerPaymentsComponent } from './features/owner/owner-payments.component';
import { OwnerStayRequestsComponent } from './features/owner/owner-stay-requests.component';
import { PortalLayoutComponent, PortalNavItem } from './shared/components/portal-layout.component';
import { HousingNeedsComponent } from './features/seeker/housing-needs.component';
import { MatchAlertsComponent } from './features/seeker/match-alerts.component';
import { SeekerFavoritesComponent } from './features/seeker/seeker-favorites.component';
import { SeekerRecommendationsComponent } from './features/seeker/seeker-recommendations.component';
import { SeekerStayRequestsComponent } from './features/seeker/seeker-stay-requests.component';
import { SeekerInquiriesComponent } from './features/seeker/seeker-inquiries.component';
import { PlaceholderPageComponent } from './shared/components/placeholder-page.component';

export const routes: Routes = [
  { path: '', component: LandingComponent },
  { path: 'agreements', canActivate: [authGuard], component: AgreementPrintComponent },
  { path: 'about', component: AboutComponent },
  { path: 'terms', component: TermsComponent },
  { path: 'faq', component: FaqComponent },
  { path: 'contact', component: ContactComponent },
  { path: 'check', component: PublicCheckComponent },
  { path: 'listings', component: ListingSearchComponent },
  { path: 'rent', component: ListingSearchComponent, data: { purpose: 'ForRent' } },
  { path: 'sale', component: ListingSearchComponent, data: { purpose: 'ForSale' } },
  { path: 'short-term', component: ShortTermComponent },
  { path: 'market', component: MarketComponent },
  { path: 'listings/:id', canActivate: [authGuard], component: ListingDetailComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'verify-email', component: VerifyEmailComponent },
  { path: 'verify-phone', component: VerifyPhoneComponent },
  { path: 'forgot-password', component: ForgotPasswordComponent },
  { path: 'reset-password', component: ResetPasswordComponent },
  { path: 'profile', canActivate: [authGuard], component: ProfileComponent },
  { path: 'notifications', canActivate: [authGuard], component: NotificationsComponent },
  {
    path: 'seeker',
    canActivate: [seekerGuard],
    component: PortalLayoutComponent,
    data: {
      titleKey: 'NAV.DASHBOARD',
      items: [
        { labelKey: 'SEEKER.FAVORITES', route: '/seeker/favorites' },
        { labelKey: 'REC.TITLE', route: '/seeker/recommendations' },
        { labelKey: 'NAV.HOUSING_NEEDS', route: '/seeker/needs' },
        { labelKey: 'SEEKER.MATCH_ALERTS_TITLE', route: '/seeker/matches' },
        { labelKey: 'SEEKER.MY_INQUIRIES', route: '/seeker/inquiries' },
        { labelKey: 'STAY.MY_REQUESTS', route: '/seeker/stay-requests' },
        { labelKey: 'NOTIF.TITLE', route: '/notifications' },
        { labelKey: 'NAV.PROFILE', route: '/profile' }
      ] as PortalNavItem[]
    },
    children: [
      { path: '', redirectTo: 'favorites', pathMatch: 'full' },
      { path: 'needs', component: HousingNeedsComponent },
      { path: 'matches', component: MatchAlertsComponent },
      { path: 'inquiries', component: SeekerInquiriesComponent },
      { path: 'favorites', component: SeekerFavoritesComponent },
      { path: 'recommendations', component: SeekerRecommendationsComponent },
      { path: 'stay-requests', component: SeekerStayRequestsComponent }
    ]
  },
  {
    path: 'owner',
    canActivate: [ownerGuard],
    component: PortalLayoutComponent,
    data: {
      titleKey: 'OWNER_NAV.TITLE',
      items: [
        { labelKey: 'OWNER_NAV.DASHBOARD', route: '/owner/dashboard' },
        { labelKey: 'OWNER_NAV.MY_LISTINGS', route: '/owner/listings', exact: true },
        { labelKey: 'OWNER_NAV.POST_NEW', route: '/owner/listings/new' },
        { labelKey: 'OWNER_NAV.PAYMENTS', route: '/owner/payments' },
        { labelKey: 'OWNER_NAV.STAY_REQUESTS', route: '/owner/stay-requests' },
        { labelKey: 'ORG.APPLY_TITLE', route: '/owner/organization' },
        { labelKey: 'ORG.GROUP_TITLE', route: '/owner/group-requests' },
        { labelKey: 'OWNER_NAV.NOTIFICATIONS', route: '/owner/notifications' },
        { labelKey: 'OWNER_NAV.SETTINGS', route: '/owner/settings' }
      ] as PortalNavItem[]
    },
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: OwnerDashboardComponent },
      { path: 'listings', component: OwnerListingsComponent },
      { path: 'listings/new', component: OwnerListingEditorComponent },
      { path: 'listings/:id/pay', component: OwnerPaymentComponent },
      { path: 'listings/:id/edit', component: OwnerListingEditorComponent },
      { path: 'listings/:id/inquiries', component: OwnerInquiriesComponent },
      { path: 'payments', component: OwnerPaymentsComponent },
      { path: 'stay-requests', component: OwnerStayRequestsComponent },
      { path: 'organization', component: OrganizationApplyComponent },
      { path: 'group-requests', component: GroupRequestsComponent },
      { path: 'history', redirectTo: 'listings', pathMatch: 'full' },
      { path: 'notifications', component: NotificationsComponent },
      { path: 'settings', redirectTo: '/profile', pathMatch: 'full' }
    ]
  },
  { path: 'payments/fake', canActivate: [authGuard], component: FakePaymentComponent },
  { path: 'payments/verify', canActivate: [authGuard], component: PaymentVerifyComponent },
  {
    path: 'checker',
    canActivate: [checkerGuard],
    component: PortalLayoutComponent,
    data: {
      titleKey: 'NAV.CHECKER',
      items: [
        { labelKey: 'NAV.CHECKER', route: '/checker', exact: true },
        { labelKey: 'NOTIF.TITLE', route: '/notifications' },
        { labelKey: 'NAV.PROFILE', route: '/profile' }
      ] as PortalNavItem[]
    },
    children: [
      { path: '', component: CheckerDashboardComponent }
    ]
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    component: PortalLayoutComponent,
    data: {
      titleKey: '',
      items: [
        { labelKey: 'NAV.ADMIN', route: '/admin', exact: true },
        { labelKey: 'ADMIN_NAV.HOUSE_APPROVAL', route: '/admin/house-approval' },
        { labelKey: 'ADMIN_NAV.CHECKERS', route: '/admin/checkers' },
        { labelKey: 'ADMIN_NAV.USERS', route: '/admin/users' },
        { labelKey: 'ADMIN_NAV.MONEY', route: '/admin/money' },
        { labelKey: 'ADMIN_NAV.PROBLEMS', route: '/admin/problems' },
        { labelKey: 'ADMIN_NAV.REPORTS_ANALYSIS', route: '/admin/analytics' },
        { labelKey: 'ADMIN_NAV.SYSTEM', route: '/admin/system' }
      ] as PortalNavItem[]
    },
    children: [
      { path: '', component: AdminDashboardComponent, data: { section: 'overview' } },
      { path: 'house-approval', component: AdminHouseApprovalComponent },
      { path: 'registry', component: AdminRegistryComponent },
      { path: 'checkers', component: AdminCheckersHubComponent },
      { path: 'assign-checker', component: AdminAssignCheckerComponent },
      { path: 'listings', component: AdminDashboardComponent, data: { section: 'listings' } },
      { path: 'problems', component: AdminProblemsHubComponent },
      {
        path: 'checker-problems',
        loadComponent: () => import('./features/admin/admin-checker-problems.component').then((m) => m.AdminCheckerProblemsComponent)
      },
      {
        path: 'reports',
        loadComponent: () => import('./features/admin/admin-reports-hub.component').then((m) => m.AdminReportsHubComponent)
      },
      { path: 'users', component: AdminUsersHubComponent },
      { path: 'messages', component: AdminDashboardComponent, data: { section: 'messages' } },
      {
        path: 'money',
        loadComponent: () => import('./features/admin/admin-money-hub.component').then((m) => m.AdminMoneyHubComponent)
      },
      {
        path: 'system',
        loadComponent: () => import('./features/admin/admin-system-hub.component').then((m) => m.AdminSystemHubComponent)
      },
      { path: 'fees', component: AdminFeesHubComponent },
      { path: 'payments', component: AdminPaymentsComponent },
      { path: 'flagged-prices', component: AdminFlaggedPricesComponent },
      { path: 'organizations', component: AdminOrganizationsComponent },
      {
        path: 'analytics',
        loadComponent: () => import('./features/admin/admin-reports-analysis-hub.component').then((m) => m.AdminReportsAnalysisHubComponent)
      },
      {
        path: 'analytics/:type',
        loadComponent: () => import('./features/admin/admin-report-detail.component').then((m) => m.AdminReportDetailComponent)
      },
      { path: 'system-log', component: AdminSystemLogComponent },
      { path: 'settings', redirectTo: '/profile', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: '' }
];
