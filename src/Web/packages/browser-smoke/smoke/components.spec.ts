import { expect, test, type Locator, type Page } from '@playwright/test';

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

test.describe('a quiet button', () => {
  const transparent = 'rgba(0, 0, 0, 0)';

  function quietButton(page: Page, name: string): Locator {
    return page
      .locator('section')
      .filter({ has: page.getByRole('heading', { name: 'Bouton discret et infobulle' }) })
      .getByRole('button', { name, exact: true });
  }

  async function quietLook(control: Locator) {
    return control.evaluate((element) => {
      const style = getComputedStyle(element);
      return { background: style.backgroundColor, border: style.borderTopColor, line: style.borderTopStyle, color: style.color };
    });
  }

  async function pressedWithoutEffect(page: Page) {
    const button = quietButton(page, 'Gras');
    await button.evaluate((element) => {
      element.setAttribute('aria-disabled', 'true');
    });
    await button.hover({ force: true });
    return quietLook(button);
  }

  async function restAndHover(page: Page, name: string) {
    const button = quietButton(page, name);
    await page.mouse.move(0, 0);
    const atRest = await quietLook(button);
    await button.hover({ force: true });
    return { atRest, hovered: await quietLook(button) };
  }

  async function looks(page: Page) {
    return {
      rest: await restAndHover(page, 'Italique'),
      pressed: await restAndHover(page, 'Gras'),
      inert: await restAndHover(page, 'Annuler'),
      disabled: await restAndHover(page, 'Rétablir'),
      expanded: await restAndHover(page, 'Titre 1'),
    };
  }

  test('has a frame only when pressed or open, and pales without effect, hover included', async ({ page }) => {
    const { rest, pressed, inert, disabled, expanded } = await looks(page);

    expect(rest.atRest).toMatchObject({ background: transparent, border: transparent });
    expect(rest.hovered.background).not.toBe(transparent);
    expect(rest.hovered.border).toBe(transparent);
    for (const look of [pressed.atRest, pressed.hovered]) {
      expect(look.background).toBe(rest.hovered.background);
      expect(look.border).not.toBe(transparent);
      expect(look.border).not.toBe(look.background);
    }
    expect(expanded).toEqual(pressed);
    for (const look of [inert.atRest, inert.hovered, disabled.atRest, disabled.hovered]) {
      expect(look).toMatchObject({ background: transparent, border: transparent });
      expect(look.color).not.toBe(rest.atRest.color);
    }
    await expect(quietButton(page, 'Gras')).toHaveCSS('box-shadow', 'none');
    await expect(quietButton(page, 'Gras')).toHaveCSS('text-decoration-line', 'none');
    expect(await pressedWithoutEffect(page)).toEqual(inert.hovered);
  });

  test('keeps three looks in forced colours, hover included', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });

    const { rest, pressed, inert, expanded } = await looks(page);

    for (const moment of ['atRest', 'hovered'] as const) {
      expect(pressed[moment].background).not.toBe(rest[moment].background);
      expect(pressed[moment].color).not.toBe(rest[moment].color);
      expect(inert[moment].line).toBe('dashed');
      expect(inert[moment].background).toBe(rest.atRest.background);
      expect(rest[moment].line).toBe('solid');
      expect(pressed[moment].line).toBe('solid');
      expect(expanded[moment]).toEqual(pressed[moment]);
    }
    expect(await pressedWithoutEffect(page)).toEqual(inert.hovered);
  });

  // Chromium paints a plate of the page's colour behind forced text, which hides the text of a filled button. No computed
  // colour shows it: opting out of the forced colours is what removes the plate.
  test('keeps the text of a filled button readable in forced colours, its tooltip and focus ring still forced', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    const open = quietButton(page, 'Titre 1');

    await expect(open).toHaveCSS('forced-color-adjust', 'none');
    await expect(open.locator('ui-tooltip')).toHaveCSS('forced-color-adjust', 'auto');
    await expect(quietButton(page, 'Italique')).toHaveCSS('forced-color-adjust', 'auto');
    await quietButton(page, 'Annuler').focus();
    await page.keyboard.press('Tab');
    await expect(open).toBeFocused();
    const ring = await open.evaluate((element) => getComputedStyle(element).outlineColor);
    expect(ring).toBe(await page.evaluate(() => getComputedStyle(document.body).color));
  });

  test('answers a finger on 44 px', async ({ page }) => {
    for (const name of ['Liste numérotée', 'Italique', 'Gras', 'Annuler', 'Rétablir', 'Titre 1', 'Augmenter le retrait']) {
      const box = await quietButton(page, name).boundingBox();
      expect(box?.width, name).toBeGreaterThanOrEqual(touchTarget);
      expect(box?.height, name).toBeGreaterThanOrEqual(touchTarget);
    }
  });

  test('shows its tooltip within a 360 px window, without scrolling it or moving what is around', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 640 });
    const pageSize = () => page.evaluate(() => [document.documentElement.scrollWidth, document.documentElement.scrollHeight]);
    const [width, height] = await pageSize();
    expect(width).toBeLessThanOrEqual(360);

    for (const name of ['Liste numérotée', 'Augmenter le retrait']) {
      const button = quietButton(page, name);
      await button.hover();
      const tooltip = button.locator('ui-tooltip');
      await expect(tooltip).toBeVisible();

      const above = await button.boundingBox();
      const box = await tooltip.boundingBox();
      expect(Math.abs((box?.y ?? 0) - ((above?.y ?? 0) + (above?.height ?? 0))), name).toBeLessThanOrEqual(1);
      expect(box?.x, name).toBeGreaterThanOrEqual(0);
      expect((box?.x ?? 0) + (box?.width ?? 0), name).toBeLessThanOrEqual(360);
      expect(await pageSize()).toEqual([width, height]);
    }
  });

  test('keeps its tooltip while the pointer goes onto it, and no longer', async ({ page }) => {
    const button = quietButton(page, 'Italique');
    const tooltip = button.locator('ui-tooltip');
    await button.click();
    await expect(tooltip).toBeVisible();
    const from = await button.boundingBox();
    const onto = await tooltip.locator('.bubble').boundingBox();
    const middle = (from?.x ?? 0) + (from?.width ?? 0) / 2;
    const low = (onto?.y ?? 0) + (onto?.height ?? 0) - 2;

    await page.mouse.move(middle, low, { steps: 20 });
    await page.mouse.move((onto?.x ?? 0) + 2, low, { steps: 20 });
    await expect(tooltip).toBeVisible();

    await page.mouse.move(0, 0);
    await expect(tooltip).toBeHidden();
  });

  test('shows its tooltip to the keyboard, which closes it with Escape', async ({ page }) => {
    await quietButton(page, 'Liste numérotée').focus();
    await page.keyboard.press('Tab');
    const tooltip = quietButton(page, 'Italique').locator('ui-tooltip');
    await expect(tooltip).toBeVisible();

    await page.keyboard.press('Escape');

    await expect(tooltip).toBeHidden();
  });
});
