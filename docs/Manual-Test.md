# Addis Housing — Manual Browser Test Steps (Must Features)

Start both servers before testing:
- Backend: `dotnet run --project backend/AddisHousing.Api --urls http://localhost:5050`
- Frontend: `cd frontend; npm start` (opens `http://localhost:4200`)

## 1. Auth, Profiles & Language (`FR-AUTH-01..05`, `FR-LANG-01`)
1. Open `http://localhost:4200` and switch between **English** and **አማርኛ**; refresh (`Ctrl+R`) and verify the selected language persists.
2. Switch theme between **Light**, **Dark**, and **System**; refresh and verify no white flash in Dark mode.
3. **Register (email):** Go to `/register`, fill name, email, password (8+ chars, 1 letter, 1 digit), pick Seeker/Owner → redirected to `/verify-phone` or `/verify-email`. Try logging in before verifying → blocked (`403`). Enter OTP → redirected home & welcome email sent.
4. **Register (phone-only):** Register with `09...` or `07...` → redirected to `/verify-phone`. Enter SMS OTP (with 60s resend cooldown).
5. **Forgot/Reset Password:** Click **Forgot password?** on `/login` → enter email → enter 6-digit OTP & new password → log in with new password.
6. **Profile:** Open `/profile`, update full name, preferred language, and Seeker/Owner flags; change password.
7. **Logout:** Click **Log Out** → protected routes redirect to `/login`.

## 2. Listings & Tiers (`FR-LIST-01..04`, `FR-TIER-01..04`, `FR-SRCH-01`)
1. Log in as an Owner → `/owner/listings/new` → create a listing with 1–10 JPEG/PNG/WebP photos (≤ 5 MB). Confirm default status is `Pending` and tier is `Free`. Open `/owner/listings/:id/edit` to add/remove photos (cannot delete the last remaining photo).
2. Log in as Admin → `/admin` → review the **Pending & Suspended Listings**, **Pending Verifications**, and **Open Reports** queue tables, click **Select** to populate IDs, and approve the listing (confirm unverified `Agent` listing is blocked).
3. As a guest on `/listings`, search/filter by purpose, property type, neighborhood, price, bedrooms, and facilities.
4. Confirm ordering is `Premium -> Featured -> Free` then newest.
5. Open `/listings/:id` as a guest → owner phone is hidden (`Log in to see contact details`) and bilingual safety notice is shown. Log in → owner phone is visible.

## 3. National ID Verification & Anti-Scam (`FR-VER-01..06`, `FR-SCAM-01..04`)
1. Go to `/verification` → submit ID document photo → status becomes `Pending`.
2. As Admin on `/admin`, approve/reject verification with reason.
3. Confirm unverified owners are blocked after 2 active listings (or 5 created/day).
4. Report an approved listing from 3 different user accounts → listing auto-suspends.

## 4. Housing Needs, Matching & Notifications (`FR-NEED-01..05`, `FR-NOTIF-01`)
1. As a Seeker, go to `/seeker/needs` → save an incomplete Need → badge shows matching inactive.
2. Save a complete Need with required & preferred facilities → matching approved listings appear on `/seeker/matches` and increment the navbar unread notification badge.
3. Open `/notifications` → mark one / all notifications as read.

## 5. Inquiries & Favorites (`FR-INQ-01..06`, `FR-FAV-01`)
1. On `/listings/:id` as a Seeker, save/remove favorite and check `/seeker/favorites`.
2. Submit an inquiry → verify own-listing inquiry and duplicate inquiry are rejected.
3. As the Owner, open `/owner/listings/:id/inquiries` → confirm cards are neutral (no auto-ranking) and Seeker phone/email are hidden on `New`/`UnderReview`.
4. Change status to `Shortlisted`, `Contacted`, or `Selected` → confirm Seeker phone/email become visible.
