# Addis Housing Playwright E2E Tests

Runs in its own headless Chromium browser (does **not** connect to your Chrome).

## Setup
```powershell
cd e2e
npm install
npm run install:browsers
```

## Run (with backend on `:5050` and frontend on `:4200`)
```powershell
$env:QA_OWNER_EMAIL="owner@example.com"
$env:QA_OWNER_PASSWORD="..."
$env:QA_ADMIN_EMAIL="admin@example.com"
$env:QA_ADMIN_PASSWORD="..."
$env:QA_CHECKER_EMAIL="checker@example.com"
$env:QA_CHECKER_PASSWORD="..."
$env:QA_SEEKER_EMAIL="seeker@example.com"
$env:QA_SEEKER_PASSWORD="..."

npm test
```

Failure screenshots and traces are saved to `e2e/test-results/`.
