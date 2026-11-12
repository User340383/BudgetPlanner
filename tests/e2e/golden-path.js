// UI (end-to-end) test: a single "golden path" walkthrough of every page, driving a real
// Chromium browser against a real, running instance of the app over its actual interactive
// Blazor Server circuit - the one thing the unit test suite (BudgetPlanner.Tests) cannot
// exercise, since that only covers the Services layer in isolation.
//
// Usage (see tests/e2e/README.md for the full isolated-database setup this assumes):
//   BASE_URL=http://localhost:5267 node golden-path.js
//
// Each run registers a fresh, uniquely-named test account, so it's safe to run repeatedly
// without colliding with earlier runs - but it still WRITES DATA, so run it against a disposable
// test database, never against your own real budgetplanner.db (see the README).
const { chromium } = require('playwright');

const BASE = process.env.BASE_URL || 'http://localhost:5267';

function log(msg) { console.log(`[golden-path] ${msg}`); }

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  page.on('pageerror', (err) => console.log('[pageerror]', err.message));
  page.on('console', (msg) => { if (msg.type() === 'error') console.log('[console.error]', msg.text()); });
  page.on('response', async (res) => {
    if (res.status() >= 400) {
      let body = '';
      try { body = (await res.text()).slice(0, 300); } catch {}
      console.log(`[response ${res.status()}]`, res.url(), '|', body);
    }
  });

  const gotoNav = async (linkText) => {
    await page.click(`.sidebar a.nav-link:has-text("${linkText}")`);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(400);
  };

  try {
    // --- Anonymous access is blocked (NFR-05) ---
    const anonymousResponse = await page.goto(`${BASE}/`);
    if (!anonymousResponse.url().includes('/Account/Login')) {
      throw new Error(`expected an anonymous visit to "/" to redirect to login, landed on: ${anonymousResponse.url()}`);
    }
    log('anonymous access to the app redirects to login: OK');

    // --- Register ---
    await page.goto(`${BASE}/Account/Register`);
    const email = `e2e+${Date.now()}@example.com`;
    await page.fill('#Input\\.DisplayName', 'E2E Golden Path');
    await page.fill('#Input\\.Email', email);
    await page.fill('#Input\\.Password', 'Password123!');
    await page.fill('#Input\\.ConfirmPassword', 'Password123!');
    await page.click('button[type=submit]');
    await page.waitForURL(`${BASE}/`);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(400);
    log(`registered as ${email} and landed on the dashboard: OK`);

    // --- Categories: defaults are seeded at registration ---
    await gotoNav('Categories');
    await page.waitForSelector('table');
    const categoryCount = await page.locator('table tbody tr').count();
    if (categoryCount !== 7) throw new Error(`expected 7 default categories, got ${categoryCount}`);
    log('default categories seeded at registration: OK');

    // --- Income ---
    await gotoNav('Income');
    await page.waitForSelector('text=No income recorded yet.');
    await page.fill('input[type=number]', '3000');
    await page.locator('input[type=date]').nth(2).fill('2026-11-01');
    await page.fill('input[placeholder="Optional"]', 'Paycheck');
    await page.click('button:has-text("Add")');
    await page.waitForSelector('td:has-text("Paycheck")');
    log('add income: OK');

    // --- Expenses ---
    await gotoNav('Expenses');
    await page.waitForSelector('text=No expenses recorded yet.');
    await page.fill('input[type=number]', '1200');
    await page.locator('input[type=date]').nth(2).fill('2026-11-02');
    await page.selectOption('select', { label: 'Housing' });
    await page.check('#expenseIsEssential');
    await page.click('button:has-text("Add")');
    await page.waitForSelector('tbody tr:has-text("Housing")');
    log('add essential expense: OK');

    // --- Bills ---
    await gotoNav('Bills');
    await page.waitForSelector('text=No bills recorded yet.');
    await page.fill('input[placeholder="e.g. Rent"]', 'Internet');
    await page.locator('form input[type=number]').fill('60');
    await page.selectOption('form select', { label: 'Monthly' });
    await page.locator('form input[type=date]').fill('2026-11-15');
    await page.click('button:has-text("Add")');
    await page.waitForSelector('td:has-text("Internet")');
    log('add recurring bill: OK');

    // --- Budgets ---
    await gotoNav('Budgets');
    await page.waitForSelector('text=No budgets set up yet.');
    await page.selectOption('form select', { label: 'Housing' });
    await page.locator('form input[type=number]').fill('1500');
    const budgetDates = page.locator('form input[type=date]');
    await budgetDates.nth(0).fill('2026-11-01');
    await budgetDates.nth(1).fill('2026-11-30');
    await page.click('form button:has-text("Add")');
    await page.waitForSelector('tr:has-text("Housing")');
    log('add budget: OK');

    // --- Savings Goals + a contribution ---
    await gotoNav('Savings Goals');
    await page.waitForSelector('text=No savings goals yet.');
    await page.fill('input[placeholder="e.g. Emergency fund"]', 'Emergency Fund');
    await page.locator('form input[type=number]').nth(0).fill('2000');
    await page.locator('form input[type=date]').fill('2027-06-01');
    await page.click('button:has-text("Add")');
    await page.waitForSelector('td:has-text("Emergency Fund")');
    await page.locator('tbody tr', { hasText: 'Emergency Fund' }).locator('button:has-text("Contributions")').click();
    await page.waitForSelector('text=Contributions - Emergency Fund');
    const contributionForm = page.locator('form').nth(2);
    await contributionForm.locator('input[type=number]').fill('250');
    await contributionForm.locator('input[type=date]').fill('2026-11-01');
    await page.click('button:has-text("Add contribution")');
    await page.waitForSelector('td:has-text("$250.00")');
    log('add savings goal and a contribution: OK');

    // --- Dashboard reflects everything entered ---
    await gotoNav('Dashboard');
    await page.waitForSelector('text=Spending by Category');
    const dashboardText = await page.locator('body').textContent();
    if (!dashboardText.includes('$3,000.00')) throw new Error('dashboard missing the income KPI');
    if (!dashboardText.includes('Housing')) throw new Error('dashboard missing the Housing spending bar');
    if (!dashboardText.includes('Emergency Fund')) throw new Error('dashboard missing the savings goal meter');
    log('dashboard reflects income, spending, and goal progress: OK');

    // --- Financial Plan generates without error ---
    await gotoNav('Plan');
    const planDates = page.locator('input[type=date]');
    await planDates.nth(0).fill('2026-11-01');
    await planDates.nth(1).fill('2026-11-30');
    await page.click('button:has-text("Generate plan")');
    await page.waitForSelector('text=Required Obligations');
    const planText = await page.locator('body').textContent();
    if (!planText.includes('$3,000.00')) throw new Error('plan missing available income');
    log('financial plan generates: OK');

    // --- What-If scenario compares against the current plan ---
    await gotoNav('What-If');
    await page.waitForSelector('text=No what-if scenarios yet.');
    await page.fill('input[placeholder="e.g. If I get a raise"]', 'Raise');
    const scenarioAmounts = page.locator('form input[type=number]');
    await scenarioAmounts.nth(0).fill('500');
    await scenarioAmounts.nth(1).fill('0');
    await page.click('button:has-text("Add scenario")');
    await page.waitForSelector('td:has-text("Raise")');
    await page.locator('tbody tr', { hasText: 'Raise' }).locator('button:has-text("Compare")').click();
    await page.waitForTimeout(400);
    const comparisonText = await page.locator('body').textContent();
    if (!comparisonText.includes('Scenario: Raise')) throw new Error('what-if comparison did not render');
    if (!comparisonText.includes('$3,500.00')) throw new Error('what-if scenario income (+$500) not reflected');
    log('what-if scenario compares against the current plan: OK');

    // --- Log out re-blocks access ---
    await page.click('.sidebar button:has-text("Log out")');
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(400);
    const afterLogout = await page.goto(`${BASE}/`);
    if (!afterLogout.url().includes('/Account/Login')) {
      throw new Error('expected to be redirected to login after logging out');
    }
    log('log out correctly re-blocks access: OK');

    console.log('\nALL CHECKS PASSED');
    await browser.close();
    process.exit(0);
  } catch (err) {
    console.error('\nTEST FAILED:', err.message);
    await page.screenshot({ path: 'golden-path-failure.png', fullPage: true }).catch(() => {});
    await browser.close();
    process.exit(1);
  }
})();
