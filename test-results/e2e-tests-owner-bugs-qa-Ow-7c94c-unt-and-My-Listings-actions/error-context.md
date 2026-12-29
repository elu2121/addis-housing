# Instructions

- Following Playwright test failed.
- Explain why, be concise, respect Playwright best practices.
- Provide a snippet of code with the fix, if possible.

# Test info

- Name: e2e\tests\owner-bugs-qa.spec.ts >> Owner QA: Create Listing, Active count, and My Listings actions
- Location: e2e\tests\owner-bugs-qa.spec.ts:14:1

# Error details

```
TimeoutError: page.waitForFunction: Timeout 300000ms exceeded.
```

# Page snapshot

```yaml
- generic [ref=f1e2]:
  - banner [ref=f1e3]:
    - generic [ref=f1e4]:
      - link "Addis Housing" [ref=f1e5] [cursor=pointer]:
        - /url: ""
      - navigation [ref=f1e9]:
        - link "Home" [ref=f1e10] [cursor=pointer]:
          - /url: ""
        - link "Listings" [ref=f1e11] [cursor=pointer]:
          - /url: listings
        - link "For Rent" [ref=f1e12] [cursor=pointer]:
          - /url: rent
        - link "For Sale" [ref=f1e13] [cursor=pointer]:
          - /url: sale
        - link "Short-term" [ref=f1e14] [cursor=pointer]:
          - /url: short-term
        - link "Market Prices" [ref=f1e15] [cursor=pointer]:
          - /url: market
        - link "About us" [ref=f1e16] [cursor=pointer]:
          - /url: about
        - link "Contact" [ref=f1e17] [cursor=pointer]:
          - /url: contact
        - link "Frequently Asked Questions" [ref=f1e18] [cursor=pointer]:
          - /url: faq
        - link "Log In" [ref=f1e19] [cursor=pointer]:
          - /url: login
        - link "Register" [ref=f1e20] [cursor=pointer]:
          - /url: register
        - generic [ref=f1e21]:
          - button "Switch to dark theme" [ref=f1e22] [cursor=pointer]: ☾
          - group "Language" [ref=f1e23]:
            - button "EN" [ref=f1e24] [cursor=pointer]
            - button "አማ" [ref=f1e25] [cursor=pointer]
  - main [ref=f1e26]:
    - generic [ref=f1e28]:
      - heading "Log In" [level=1] [ref=f1e29]
      - paragraph [ref=f1e30]: Sign in to manage listings, Housing Needs, or inquiries.
      - generic [ref=f1e31]:
        - generic [ref=f1e32]:
          - generic [ref=f1e33]: Email or Phone
          - textbox "Email or Phone" [required] [ref=f1e34]
        - generic [ref=f1e35]:
          - generic [ref=f1e36]: Password
          - textbox "Password" [required] [ref=f1e37]
        - link "Forgot password?" [ref=f1e39] [cursor=pointer]:
          - /url: forgot-password
        - button "Log In" [ref=f1e40] [cursor=pointer]
      - paragraph [ref=f1e41]:
        - text: Don't have an account?
        - link "Register" [ref=f1e42] [cursor=pointer]:
          - /url: register
```

# Test source

```ts
  1   | import { test, expect } from '@playwright/test';
  2   | import * as fs from 'node:fs';
  3   | import * as path from 'node:path';
  4   | 
  5   | const SHOT_DIR = process.env['QA_SHOT_DIR'] || 'C:/Users/Eleni/.gemini/antigravity/brain/896f114b-9978-405c-a587-04e51c18cc38/scratch/qa-screenshots';
  6   | const BASE_URL = process.env['E2E_BASE_URL'] || 'http://localhost:4200';
  7   | 
  8   | // Minimal valid 1x1 PNG buffer
  9   | const TINY_PNG = Buffer.from(
  10  |   'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
  11  |   'base64'
  12  | );
  13  | 
  14  | test('Owner QA: Create Listing, Active count, and My Listings actions', async ({ browser }) => {
  15  |   test.setTimeout(10 * 60_000);
  16  |   fs.mkdirSync(SHOT_DIR, { recursive: true });
  17  |   const photoPath = path.join(SHOT_DIR, 'qa-photo.png');
  18  |   fs.writeFileSync(photoPath, TINY_PNG);
  19  | 
  20  |   const context = await browser.newContext({ viewport: { width: 1366, height: 850 } });
  21  |   const page = await context.newPage();
  22  | 
  23  |   const consoleErrors: string[] = [];
  24  |   const pageErrors: string[] = [];
  25  |   const postEvents: Array<{ url: string; status: number; body: string }> = [];
  26  |   let navigations = 0;
  27  | 
  28  |   page.on('console', (msg) => {
  29  |     if (msg.type() === 'error') consoleErrors.push(msg.text());
  30  |   });
  31  |   page.on('pageerror', (err) => pageErrors.push(err.message));
  32  |   page.on('framenavigated', (frame) => {
  33  |     if (frame === page.mainFrame()) navigations++;
  34  |   });
  35  |   page.on('response', async (res) => {
  36  |     const req = res.request();
  37  |     if (req.method() === 'POST' && res.url().includes('/api/')) {
  38  |       let body = '';
  39  |       try {
  40  |         body = await res.text();
  41  |       } catch {
  42  |         body = '<unreadable>';
  43  |       }
  44  |       postEvents.push({ url: res.url(), status: res.status(), body: body.slice(0, 600) });
  45  |     }
  46  |   });
  47  | 
  48  |   // 1. Open login page and wait for manual Owner login (no password in code or chat)
  49  |   await page.goto(`${BASE_URL}/login`, { waitUntil: 'domcontentloaded' });
  50  |   console.log('WAITING_FOR_OWNER_LOGIN: Please log in as Owner in the visible browser window.');
  51  | 
> 52  |   await page.waitForFunction(
      |              ^ TimeoutError: page.waitForFunction: Timeout 300000ms exceeded.
  53  |     () => !location.pathname.startsWith('/login') && !location.pathname.startsWith('/register'),
  54  |     null,
  55  |     { timeout: 5 * 60_000 }
  56  |   );
  57  |   await page.waitForLoadState('networkidle');
  58  |   console.log('LOGGED_IN_URL:', page.url());
  59  |   await page.screenshot({ path: path.join(SHOT_DIR, '01-after-login.png'), fullPage: true });
  60  | 
  61  |   // 2. Check Active count on My Listings BEFORE posting
  62  |   await page.goto(`${BASE_URL}/owner/listings`, { waitUntil: 'networkidle' });
  63  |   await page.waitForTimeout(1000);
  64  |   const beforeActiveTab = await page.getByRole('button', { name: /Active\s*\(/i }).first().textContent().catch(() => '');
  65  |   const beforeReviewTab = await page.getByRole('button', { name: /Unpaid|Review/i }).first().textContent().catch(() => '');
  66  |   console.log('BEFORE_POST_ACTIVE_TAB:', beforeActiveTab?.trim());
  67  |   console.log('BEFORE_POST_REVIEW_TAB:', beforeReviewTab?.trim());
  68  |   await page.screenshot({ path: path.join(SHOT_DIR, '02-my-listings-before.png'), fullPage: true });
  69  | 
  70  |   // 3. Go to Create Listing
  71  |   await page.goto(`${BASE_URL}/owner/listings/new`, { waitUntil: 'networkidle' });
  72  |   await page.waitForTimeout(1000);
  73  |   await page.screenshot({ path: path.join(SHOT_DIR, '03-create-listing-empty.png'), fullPage: true });
  74  | 
  75  |   const qaTitle = `QA Rent House ${Date.now()}`;
  76  |   await page.locator('input[name="title"]').fill(qaTitle);
  77  |   await page.locator('textarea[name="description"]').fill('QA automated browser test rent listing in Bole.');
  78  |   await page.locator('select[name="purpose"]').selectOption('ForRent');
  79  |   await page.locator('input[name="priceEtb"]').fill('25000');
  80  |   await page.locator('input[name="bedrooms"]').fill('2');
  81  |   await page.locator('input[name="bathrooms"]').fill('1');
  82  |   await page.locator('input[name="areaSqm"]').fill('95');
  83  |   await page.locator('input[name="landAreaSqm"]').fill('150');
  84  |   await page.locator('input[name="buildingAreaSqm"]').fill('95');
  85  |   await page.locator('input[name="contactPhone"]').fill('0912345678');
  86  |   await page.locator('input[name="ownerFullName"]').fill('Abebe Bikila');
  87  |   await page.locator('input[name="ownerNationalId"]').fill('FAKE-1000-0001');
  88  |   await page.locator('input[name="houseNumber"]').fill('H-101');
  89  |   await page.locator('input[type="file"]').setInputFiles(photoPath);
  90  |   await page.locator('input[name="consentAccepted"]').check();
  91  | 
  92  |   // Check if map exists on create listing page
  93  |   const mapCount = await page.locator('.leaflet-container').count();
  94  |   console.log('MAP_CONTAINER_COUNT_ON_CREATE:', mapCount);
  95  |   if (mapCount > 0) {
  96  |     await page.locator('.leaflet-container').first().click({ position: { x: 120, y: 120 } });
  97  |   }
  98  | 
  99  |   await page.screenshot({ path: path.join(SHOT_DIR, '04-create-listing-filled.png'), fullPage: true });
  100 | 
  101 |   const navBeforeSave = navigations;
  102 |   const postBeforeSave = postEvents.length;
  103 |   consoleErrors.length = 0;
  104 |   pageErrors.length = 0;
  105 | 
  106 |   // Click Save and wait to see whether page reloads, POST fires, or errors appear
  107 |   await page.locator('button[type="submit"]').click();
  108 |   await page.waitForTimeout(4000);
  109 | 
  110 |   const navAfterSave = navigations;
  111 |   const savePosts = postEvents.slice(postBeforeSave);
  112 |   console.log('SAVE_URL_AFTER:', page.url());
  113 |   console.log('SAVE_MAIN_FRAME_NAVIGATIONS:', navAfterSave - navBeforeSave);
  114 |   console.log('SAVE_POST_EVENTS:', JSON.stringify(savePosts, null, 2));
  115 |   console.log('SAVE_CONSOLE_ERRORS:', JSON.stringify(consoleErrors, null, 2));
  116 |   console.log('SAVE_PAGE_ERRORS:', JSON.stringify(pageErrors, null, 2));
  117 |   await page.screenshot({ path: path.join(SHOT_DIR, '05-after-save.png'), fullPage: true });
  118 | 
  119 |   // 4. Check Active count on My Listings AFTER posting
  120 |   await page.goto(`${BASE_URL}/owner/listings`, { waitUntil: 'networkidle' });
  121 |   await page.waitForTimeout(1000);
  122 |   const afterActiveTab = await page.getByRole('button', { name: /Active\s*\(/i }).first().textContent().catch(() => '');
  123 |   const afterReviewTab = await page.getByRole('button', { name: /Unpaid|Review/i }).first().textContent().catch(() => '');
  124 |   console.log('AFTER_POST_ACTIVE_TAB:', afterActiveTab?.trim());
  125 |   console.log('AFTER_POST_REVIEW_TAB:', afterReviewTab?.trim());
  126 |   await page.screenshot({ path: path.join(SHOT_DIR, '06-my-listings-after.png'), fullPage: true });
  127 | 
  128 |   await context.close();
  129 | });
  130 | 
```