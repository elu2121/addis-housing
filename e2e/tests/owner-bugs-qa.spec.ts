import { test, expect } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';

const SHOT_DIR = process.env['QA_SHOT_DIR'] || 'C:/Users/Eleni/.gemini/antigravity/brain/896f114b-9978-405c-a587-04e51c18cc38/scratch/qa-screenshots';
const BASE_URL = process.env['E2E_BASE_URL'] || 'http://localhost:4200';

// Minimal valid 1x1 PNG buffer
const TINY_PNG = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
  'base64'
);

test('Owner QA: Create Listing, Active count, and My Listings actions', async ({ browser }) => {
  test.setTimeout(10 * 60_000);
  fs.mkdirSync(SHOT_DIR, { recursive: true });
  const photoPath = path.join(SHOT_DIR, 'qa-photo.png');
  fs.writeFileSync(photoPath, TINY_PNG);

  const context = await browser.newContext({ viewport: { width: 1366, height: 850 } });
  const page = await context.newPage();

  const consoleErrors: string[] = [];
  const pageErrors: string[] = [];
  const postEvents: Array<{ url: string; status: number; body: string }> = [];
  let navigations = 0;

  page.on('console', (msg) => {
    if (msg.type() === 'error') consoleErrors.push(msg.text());
  });
  page.on('pageerror', (err) => pageErrors.push(err.message));
  page.on('framenavigated', (frame) => {
    if (frame === page.mainFrame()) navigations++;
  });
  page.on('response', async (res) => {
    const req = res.request();
    if (req.method() === 'POST' && res.url().includes('/api/')) {
      let body = '';
      try {
        body = await res.text();
      } catch {
        body = '<unreadable>';
      }
      postEvents.push({ url: res.url(), status: res.status(), body: body.slice(0, 600) });
    }
  });

  // 1. Open login page and wait for manual Owner login (no password in code or chat)
  await page.goto(`${BASE_URL}/login`, { waitUntil: 'domcontentloaded' });
  console.log('WAITING_FOR_OWNER_LOGIN: Please log in as Owner in the visible browser window.');

  await page.waitForFunction(
    () => !location.pathname.startsWith('/login') && !location.pathname.startsWith('/register'),
    null,
    { timeout: 5 * 60_000 }
  );
  await page.waitForLoadState('networkidle');
  console.log('LOGGED_IN_URL:', page.url());
  await page.screenshot({ path: path.join(SHOT_DIR, '01-after-login.png'), fullPage: true });

  // 2. Check Active count on My Listings BEFORE posting
  await page.goto(`${BASE_URL}/owner/listings`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(1000);
  const beforeActiveTab = await page.getByRole('button', { name: /Active\s*\(/i }).first().textContent().catch(() => '');
  const beforeReviewTab = await page.getByRole('button', { name: /Unpaid|Review/i }).first().textContent().catch(() => '');
  console.log('BEFORE_POST_ACTIVE_TAB:', beforeActiveTab?.trim());
  console.log('BEFORE_POST_REVIEW_TAB:', beforeReviewTab?.trim());
  await page.screenshot({ path: path.join(SHOT_DIR, '02-my-listings-before.png'), fullPage: true });

  // 3. Go to Create Listing
  await page.goto(`${BASE_URL}/owner/listings/new`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(1000);
  await page.screenshot({ path: path.join(SHOT_DIR, '03-create-listing-empty.png'), fullPage: true });

  const qaTitle = `QA Rent House ${Date.now()}`;
  await page.locator('input[name="title"]').fill(qaTitle);
  await page.locator('textarea[name="description"]').fill('QA automated browser test rent listing in Bole.');
  await page.locator('select[name="purpose"]').selectOption('ForRent');
  await page.locator('input[name="priceEtb"]').fill('25000');
  await page.locator('input[name="bedrooms"]').fill('2');
  await page.locator('input[name="bathrooms"]').fill('1');
  await page.locator('input[name="areaSqm"]').fill('95');
  await page.locator('input[name="landAreaSqm"]').fill('150');
  await page.locator('input[name="buildingAreaSqm"]').fill('95');
  await page.locator('input[name="contactPhone"]').fill('0912345678');
  await page.locator('input[name="ownerFullName"]').fill('Abebe Bikila');
  await page.locator('input[name="ownerNationalId"]').fill('FAKE-1000-0001');
  await page.locator('input[name="houseNumber"]').fill('H-101');
  await page.locator('input[type="file"]').setInputFiles(photoPath);
  await page.locator('input[name="consentAccepted"]').check();

  // Check if map exists on create listing page
  const mapCount = await page.locator('.leaflet-container').count();
  console.log('MAP_CONTAINER_COUNT_ON_CREATE:', mapCount);
  if (mapCount > 0) {
    await page.locator('.leaflet-container').first().click({ position: { x: 120, y: 120 } });
  }

  await page.screenshot({ path: path.join(SHOT_DIR, '04-create-listing-filled.png'), fullPage: true });

  const navBeforeSave = navigations;
  const postBeforeSave = postEvents.length;
  consoleErrors.length = 0;
  pageErrors.length = 0;

  // Click Save and wait to see whether page reloads, POST fires, or errors appear
  await page.locator('button[type="submit"]').click();
  await page.waitForTimeout(4000);

  const navAfterSave = navigations;
  const savePosts = postEvents.slice(postBeforeSave);
  console.log('SAVE_URL_AFTER:', page.url());
  console.log('SAVE_MAIN_FRAME_NAVIGATIONS:', navAfterSave - navBeforeSave);
  console.log('SAVE_POST_EVENTS:', JSON.stringify(savePosts, null, 2));
  console.log('SAVE_CONSOLE_ERRORS:', JSON.stringify(consoleErrors, null, 2));
  console.log('SAVE_PAGE_ERRORS:', JSON.stringify(pageErrors, null, 2));
  await page.screenshot({ path: path.join(SHOT_DIR, '05-after-save.png'), fullPage: true });

  // 4. Check Active count on My Listings AFTER posting
  await page.goto(`${BASE_URL}/owner/listings`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(1000);
  const afterActiveTab = await page.getByRole('button', { name: /Active\s*\(/i }).first().textContent().catch(() => '');
  const afterReviewTab = await page.getByRole('button', { name: /Unpaid|Review/i }).first().textContent().catch(() => '');
  console.log('AFTER_POST_ACTIVE_TAB:', afterActiveTab?.trim());
  console.log('AFTER_POST_REVIEW_TAB:', afterReviewTab?.trim());
  await page.screenshot({ path: path.join(SHOT_DIR, '06-my-listings-after.png'), fullPage: true });

  await context.close();
});
