import { expect, test, type Locator } from '@playwright/test';

const touchTarget = 44;

function field(page: { locator: (selector: string) => Locator }, label: string): Locator {
  return page.locator('ui-field').filter({ has: page.locator(`label:text-is("${label}")`) });
}

async function look(control: Locator): Promise<string[]> {
  return control.evaluate((element) => {
    const style = getComputedStyle(element);
    return [style.backgroundColor, style.borderColor];
  });
}

test.beforeEach(async ({ page }) => {
  await page.goto('/ui');
  await expect(page.locator('[data-development-page]')).toBeVisible();
});

for (const label of ['Case à cocher', 'Interrupteur']) {
  test(`"${label}" answers a finger over the whole height of its row`, async ({ page }) => {
    const row = field(page, label);
    const control = row.locator('input');
    const before = await control.isChecked();
    const box = await row.locator('label').boundingBox();

    expect(box?.height).toBeGreaterThanOrEqual(touchTarget);
    await row.locator('label').click({ position: { x: 10, y: 2 } });

    expect(await control.isChecked()).toBe(!before);
  });
}

for (const [enabled, disabled] of [
  ['Saisie', 'Saisie désactivée'],
  ['Interrupteur', 'Interrupteur désactivé'],
] as const) {
  test(`"${disabled}" does not look like an enabled control`, async ({ page }) => {
    const control = field(page, disabled).locator('input');

    await expect(control).toHaveCSS('cursor', 'not-allowed');
    const [background, border] = await look(control);
    const [enabledBackground, enabledBorder] = await look(field(page, enabled).locator('input'));
    expect(background).not.toBe(enabledBackground);
    expect(border).not.toBe(enabledBorder);
  });
}

test.describe('a failure inside the dialog', () => {
  const failure = "La campagne n'a pas pu être supprimée.";

  test('is read, then closed with the keyboard', async ({ page }) => {
    const opener = page.getByRole('button', { name: 'Ouvrir la fenêtre' });
    await opener.focus();
    await page.keyboard.press('Enter');
    const dialog = page.getByRole('dialog', { name: 'Supprimer la campagne ?' });
    await expect(dialog.getByRole('button', { name: 'Annuler' })).toBeFocused();

    await page.keyboard.press('Tab');
    await expect(dialog.getByRole('button', { name: 'Supprimer' })).toBeFocused();
    await page.keyboard.press('Enter');

    await expect(dialog.getByRole('alert')).toHaveText(failure);
    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(opener).toBeFocused();
  });

  test('is read, then closed with the mouse', async ({ page }) => {
    const opener = page.getByRole('button', { name: 'Ouvrir la fenêtre' });
    await opener.click();
    const dialog = page.getByRole('dialog', { name: 'Supprimer la campagne ?' });

    await dialog.getByRole('button', { name: 'Supprimer' }).click();
    await expect(dialog.getByRole('alert')).toHaveText(failure);
    await dialog.getByRole('button', { name: 'Annuler' }).click();
    await expect(dialog).toBeHidden();
    await expect(opener).toBeFocused();
  });

  test('is gone when the dialog opens again', async ({ page }) => {
    const opener = page.getByRole('button', { name: 'Ouvrir la fenêtre' });
    await opener.click();
    const dialog = page.getByRole('dialog', { name: 'Supprimer la campagne ?' });
    await dialog.getByRole('button', { name: 'Supprimer' }).click();
    await expect(dialog.getByRole('alert')).toHaveText(failure);
    await dialog.getByRole('button', { name: 'Annuler' }).click();

    await opener.click();
    await expect(dialog).toBeVisible();
    await expect(dialog.getByRole('alert')).toHaveCount(0);
  });
});
