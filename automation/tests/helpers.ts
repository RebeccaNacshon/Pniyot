import { expect, type Page } from '@playwright/test';

// Demo users created by the seeder; see the README.
export const PASSWORD = 'Pniyot2026!';
export const USERS = {
  dana: 'Dana Levi',
  yossi: 'Yossi Cohen',
} as const;

export async function login(page: Page, userName: keyof typeof USERS): Promise<void> {
  await page.goto('/login');
  await page.getByLabel('שם משתמש').fill(userName);
  await page.getByLabel('סיסמה', { exact: true }).fill(PASSWORD);
  await page.getByRole('button', { name: 'כניסה' }).click();
  await expect(page.getByText(USERS[userName])).toBeVisible();
}

// The table marks itself busy while a request is in flight; wait until the rows on screen are the new ones.
export async function waitForTable(page: Page): Promise<void> {
  await expect(page.locator('.table-wrap')).toHaveAttribute('aria-busy', 'false');
}

// The newest request that is still "New", so a test always has something it is allowed to move.
export async function openFirstNewRequest(page: Page): Promise<number> {
  await page.goto('/requests?status=New');
  await waitForTable(page);
  const firstRow = page.locator('tr.row').first();
  await expect(firstRow).toBeVisible();
  const id = Number(await firstRow.locator('td.mat-column-id').innerText());
  await firstRow.locator('td.title button').click();
  await expect(page.getByRole('heading', { name: `פנייה ${id}` })).toBeVisible();
  return id;
}

// Opens the status change dialog from the details dialog and picks a status.
export async function chooseStatus(page: Page, id: number, statusLabel: string) {
  await page.getByRole('button', { name: 'שינוי סטטוס' }).click();
  const dialog = page.getByRole('dialog', { name: `שינוי סטטוס של פנייה ${id}` });
  await dialog.locator('mat-radio-button', { hasText: statusLabel }).locator('input').check();
  return dialog;
}
