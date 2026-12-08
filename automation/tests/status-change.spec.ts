import { expect, test } from '@playwright/test';
import { chooseStatus, login, openFirstNewRequest, USERS } from './helpers';

test('changing the status from the details adds a line to the history', async ({ page }) => {
  await login(page, 'dana');
  const id = await openFirstNewRequest(page);

  // A "New" request has no history yet.
  await expect(page.getByText('עדיין אין שינויי סטטוס')).toBeVisible();

  const dialog = await chooseStatus(page, id, 'בטיפול');
  await dialog.getByRole('button', { name: 'שינוי סטטוס' }).click();

  await expect(page.getByText(`פנייה ${id} הועברה לסטטוס בטיפול.`)).toBeVisible();
  const history = page.locator('ol.timeline li');
  await expect(history).toHaveCount(1);
  await expect(history.first()).toContainText(USERS.dana);
  await expect(history.first()).toContainText('בטיפול');
});
