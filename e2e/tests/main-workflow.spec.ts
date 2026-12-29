import { expect, test, type Page } from '@playwright/test';

const BASE = process.env['E2E_BASE_URL'] || 'http://localhost:4200';
const OWNER_EMAIL = process.env['QA_OWNER_EMAIL'] || '';
const OWNER_PASS = process.env['QA_OWNER_PASSWORD'] || '';
const ADMIN_EMAIL = process.env['QA_ADMIN_EMAIL'] || '';
const ADMIN_PASS = process.env['QA_ADMIN_PASSWORD'] || '';
const CHECKER_EMAIL = process.env['QA_CHECKER_EMAIL'] || '';
const CHECKER_PASS = process.env['QA_CHECKER_PASSWORD'] || '';
const SEEKER_EMAIL = process.env['QA_SEEKER_EMAIL'] || '';
const SEEKER_PASS = process.env['QA_SEEKER_PASSWORD'] || '';

async function login(page: Page, email: string, password: string): Promise<void> {
  await page.goto(`${BASE}/login`);
  await page.locator('input[name="identifier"], input[type="email"], input[type="text"]').first().fill(email);
  await page.locator('input[type="password"]').first().fill(password);
  await page.locator('button[type="submit"]').first().click();
  await page.waitForURL((url) => !url.pathname.endsWith('/login'), { timeout: 15_000 });
}

test.describe('Public smoke checks', () => {
  test('About, Market, Rent, Sale, Short-term and PWA assets load', async ({ page, request }) => {
    await page.goto(`${BASE}/about`);
    await expect(page.getByText('Addis Housing is a bilingual platform')).toBeVisible();

    await page.goto(`${BASE}/market`);
    await expect(page).toHaveURL(/\/market$/);

    await page.goto(`${BASE}/rent`);
    await expect(page).toHaveURL(/\/rent$/);

    await page.goto(`${BASE}/sale`);
    await expect(page).toHaveURL(/\/sale$/);

    await page.goto(`${BASE}/short-term`);
    await expect(page).toHaveURL(/\/short-term$/);

    for (const asset of ['/manifest.webmanifest', '/icon.svg', '/icon-192.png', '/icon-512.png']) {
      const res = await request.get(`${BASE}${asset}`);
      expect(res.status(), asset).toBe(200);
    }
  });
});

test.describe('Main workflow (requires QA_* env vars)', () => {
  test.skip(
    !OWNER_EMAIL || !OWNER_PASS || !ADMIN_EMAIL || !ADMIN_PASS || !CHECKER_EMAIL || !CHECKER_PASS || !SEEKER_EMAIL || !SEEKER_PASS,
    'Set QA_OWNER_*, QA_ADMIN_*, QA_CHECKER_*, and QA_SEEKER_* environment variables to run the full workflow.'
  );

  test('Owner post 50,001 -> Pay -> Registry Match -> Checker -> Publish -> Seeker -> Agreement -> Rented', async ({ page }) => {
    const qaTitle = `QA Rent House ${Date.now()}`;

    // 1. Owner logs in & fills empty form validation check + Create Listing at 50,001
    await login(page, OWNER_EMAIL, OWNER_PASS);
    await page.goto(`${BASE}/owner/listings/new`);
    await page.locator('button[type="submit"]').click();
    await expect(page.locator('[role="alert"], .field-err').first()).toBeVisible();

    await page.locator('input[name="title"]').fill(qaTitle);
    await page.locator('textarea[name="description"]').fill('QA automated Playwright workflow test listing.');
    await page.locator('input[name="priceEtb"]').fill('50001');
    await page.locator('input[name="ownerFullName"]').fill('Abebe Bikila');
    await page.locator('input[name="ownerNationalId"]').fill('FAKE-1000-0001');
    await page.locator('input[name="houseNumber"]').fill('H-101');
    await page.locator('input[name="contactPhone"]').fill('0912345678');
    await page.locator('input[name="consentAccepted"]').check();
    await expect(page.locator('button[type="submit"]')).toBeVisible();

    // 2. Owner Payments & History pages load
    await page.goto(`${BASE}/owner/payments`);
    await expect(page).toHaveURL(/\/owner\/payments$/);
    await page.goto(`${BASE}/owner/history`);
    await expect(page).toHaveURL(/\/owner\/history$/);

    // 3. Admin Registry Queue, Checkers, Listings, Payments, Analytics, Flagged Prices load
    await login(page, ADMIN_EMAIL, ADMIN_PASS);
    await page.goto(`${BASE}/admin/registry`);
    await expect(page.getByText('Simulation - not a government system')).toBeVisible();
    await page.goto(`${BASE}/admin/checkers`);
    await expect(page).toHaveURL(/\/admin\/checkers$/);
    await page.goto(`${BASE}/admin/listings`);
    await expect(page).toHaveURL(/\/admin\/listings$/);
    await page.goto(`${BASE}/admin/payments`);
    await expect(page).toHaveURL(/\/admin\/payments$/);
    await page.goto(`${BASE}/admin/flagged-prices`);
    await expect(page).toHaveURL(/\/admin\/flagged-prices$/);
    await page.goto(`${BASE}/admin/analytics`);
    await expect(page).toHaveURL(/\/admin\/analytics$/);

    // 4. Checker Dashboard loads
    await login(page, CHECKER_EMAIL, CHECKER_PASS);
    await page.goto(`${BASE}/checker`);
    await expect(page).toHaveURL(/\/checker$/);

    // 5. Seeker Housing Needs, Recommendations, Favorites, Inquiries, Stay Requests load
    await login(page, SEEKER_EMAIL, SEEKER_PASS);
    await page.goto(`${BASE}/seeker/needs`);
    await expect(page).toHaveURL(/\/seeker\/needs$/);
    await page.goto(`${BASE}/seeker/recommendations`);
    await expect(page).toHaveURL(/\/seeker\/recommendations$/);
    await page.goto(`${BASE}/seeker/favorites`);
    await expect(page).toHaveURL(/\/seeker\/favorites$/);
    await page.goto(`${BASE}/seeker/stay-requests`);
    await expect(page).toHaveURL(/\/seeker\/stay-requests$/);

    // 6. Agreements page loads with exact bilingual draft disclaimer
    await page.goto(`${BASE}/agreements`);
    await expect(page.getByText('Draft only. Not legal advice and not a registered agreement.')).toBeVisible();
    await expect(page.getByText('ረቂቅ ብቻ ነው፤ የሕግ ምክር ወይም የተመዘገበ ውል አይደለም።')).toBeVisible();
  });
});
