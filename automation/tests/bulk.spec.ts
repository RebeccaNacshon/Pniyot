import { expect, test } from '@playwright/test';
import { login, waitForTable } from './helpers';

test('moving several requests to a final status asks first, and cancel changes nothing', async ({ page }) => {
  await login(page, 'dana');
  await page.goto('/requests?status=New');
  await waitForTable(page);

  const boxes = page.locator('tr.row td.mat-column-select input[type=checkbox]');
  await boxes.nth(0).check();
  await boxes.nth(1).check();
  await expect(page.getByText('2 נבחרו')).toBeVisible();

  await page.getByRole('button', { name: 'העברה לסטטוס…' }).click();
  await page.getByRole('menuitem', { name: /הושלמה/ }).click();

  const confirm = page.getByRole('dialog', { name: 'להעביר 2 פניות לסטטוס הושלמה?' });
  await expect(confirm).toContainText('סטטוס סופי');
  await confirm.getByRole('button', { name: 'ביטול' }).click();

  // Nothing was sent: the selection is still there and no success message appeared.
  await expect(confirm).toBeHidden();
  await expect(page.getByText('2 נבחרו')).toBeVisible();
  await expect(page.getByText(/פניות הועברו לסטטוס/)).toHaveCount(0);
});

test('changing the page clears the selection and says so', async ({ page }) => {
  await login(page, 'dana');
  await waitForTable(page);

  await page.locator('tr.row td.mat-column-select input[type=checkbox]').first().check();
  await expect(page.getByText('1 נבחרו')).toBeVisible();

  await page.getByRole('button', { name: 'העמוד הבא' }).click();

  await expect(page.getByText('הבחירה נוקתה כי הרשימה השתנתה.')).toBeVisible();
  await expect(page.getByText('1 נבחרו')).toHaveCount(0);
});
