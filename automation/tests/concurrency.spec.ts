import { expect, test } from '@playwright/test';
import { chooseStatus, login, openFirstNewRequest } from './helpers';

test('when two users change the same request, the second one sees a conflict', async ({ browser }) => {
  const danaContext = await browser.newContext();
  const yossiContext = await browser.newContext();
  const dana = await danaContext.newPage();
  const yossi = await yossiContext.newPage();

  await login(dana, 'dana');
  await login(yossi, 'yossi');

  // Both open the same request while it is still "New".
  const id = await openFirstNewRequest(dana);
  const yossiId = await openFirstNewRequest(yossi);
  expect(yossiId).toBe(id);

  const danaDialog = await chooseStatus(dana, id, 'בטיפול');
  const yossiDialog = await chooseStatus(yossi, id, 'הושלמה');

  // Dana saves first and wins.
  await danaDialog.getByRole('button', { name: 'שינוי סטטוס' }).click();
  await expect(dana.getByText(`פנייה ${id} הועברה לסטטוס בטיפול.`)).toBeVisible();

  // Yossi still holds the old version: the server answers 409 and the dialog explains what changed.
  await yossiDialog.getByRole('button', { name: 'שינוי סטטוס' }).click();
  await expect(yossiDialog.getByText(/משתמש אחר העביר את הפנייה/)).toBeVisible();

  await danaContext.close();
  await yossiContext.close();
});
