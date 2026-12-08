import { expect, test } from '@playwright/test';
import { login, PASSWORD } from './helpers';

test('a signed-out user is sent to the login page', async ({ page }) => {
  await page.goto('/requests');

  await expect(page).toHaveURL(/\/login\?returnUrl=%2Frequests/);
  await expect(page.getByRole('heading', { name: 'כניסה ל-Pniyot' })).toBeVisible();
});

test('a wrong password shows an error and stays on the login page', async ({ page }) => {
  await page.goto('/login');
  await page.getByLabel('שם משתמש').fill('dana');
  await page.getByLabel('סיסמה', { exact: true }).fill(PASSWORD + 'x');
  await page.getByRole('button', { name: 'כניסה' }).click();

  await expect(page.getByRole('alert')).toHaveText('שם המשתמש או הסיסמה שגויים.');
  await expect(page).toHaveURL(/\/login/);
});

test('the right password opens the requests, and logout ends the session', async ({ page }) => {
  await login(page, 'dana');
  await expect(page).toHaveURL(/\/requests/);
  await expect(page.getByRole('heading', { name: 'פניות', exact: true })).toBeVisible();

  await page.getByRole('button', { name: 'יציאה' }).click();
  await expect(page).toHaveURL(/\/login/);

  await page.goto('/requests');
  await expect(page).toHaveURL(/\/login/);
});
