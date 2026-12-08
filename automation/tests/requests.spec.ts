import { expect, test } from '@playwright/test';
import { login, waitForTable } from './helpers';

test.beforeEach(async ({ page }) => {
  await login(page, 'dana');
});

test('search finds requests by a word in the title or organization', async ({ page }) => {
  await page.getByLabel('חיפוש בכותרת או בשם הארגון').fill('permit');

  // The search waits for the user to stop typing, then the address and the table update.
  await expect(page).toHaveURL(/search=permit/);
  await waitForTable(page);
  const rows = page.locator('tr.row');
  await expect(rows.first()).toBeVisible();
  for (const row of await rows.all()) {
    const text = (await row.locator('td.title, td.mat-column-organizationName').allInnerTexts()).join(' ');
    expect(text.toLowerCase()).toContain('permit');
  }
});

test('the status filter shows only requests in that status', async ({ page }) => {
  await page.getByRole('combobox', { name: 'סטטוס' }).click();
  await page.getByRole('option', { name: 'ממתינה' }).click();
  await page.keyboard.press('Escape');

  await expect(page).toHaveURL(/status=Waiting/);
  await waitForTable(page);
  const statuses = page.locator('tr.row td.mat-column-status');
  await expect(statuses.first()).toBeVisible();
  for (const status of await statuses.allInnerTexts()) {
    expect(status.trim()).toBe('ממתינה');
  }
});
