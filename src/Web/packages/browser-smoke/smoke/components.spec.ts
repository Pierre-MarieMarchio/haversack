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
  const names = ['Liste numérotée', 'Italique', 'Gras', 'Annuler', 'Rétablir', 'Titre 1', 'Augmenter le retrait'];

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

  // A system colour has no value of its own to compare with: it is read from an element painted with it.
  async function selectedColours(page: Page) {
    return page.evaluate(() => {
      const witness = document.createElement('span');
      witness.style.cssText = 'forced-color-adjust: none; background-color: SelectedItem; color: SelectedItemText';
      document.body.append(witness);
      const { backgroundColor, color } = getComputedStyle(witness);
      const colours = { background: backgroundColor, color };
      witness.remove();
      return colours;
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
    const selected = await selectedColours(page);

    for (const moment of ['atRest', 'hovered'] as const) {
      expect(pressed[moment]).toMatchObject(selected);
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

  for (const forcedColors of ['none', 'active'] as const) {
    test(`draws its icon in the colour of its text, forced colours ${forcedColors}`, async ({ page }) => {
      await page.emulateMedia({ forcedColors });

      for (const name of names) {
        const button = quietButton(page, name);
        const box = await button.locator('ui-icon').boundingBox();
        expect(box?.width, name).toBeGreaterThan(0);
        expect(box?.height, name).toBeGreaterThan(0);
        const colour = await button.evaluate((element) => getComputedStyle(element).color);
        await expect(button.locator('ui-icon path').first(), name).toHaveCSS('stroke', colour);
      }
    });
  }

  test('answers a finger on 44 px', async ({ page }) => {
    for (const name of names) {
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

    // Twice each: a tooltip shown again starts from the nudge it was last given.
    for (const name of ['Liste numérotée', 'Liste numérotée', 'Augmenter le retrait', 'Augmenter le retrait']) {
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
      await page.mouse.move(0, 0);
      await expect(tooltip).toBeHidden();
    }
  });

  test('centres its tooltip under its button when the window has room', async ({ page }) => {
    const button = quietButton(page, 'Italique');
    const tooltip = button.locator('ui-tooltip');
    await button.hover();
    await expect(tooltip).toBeVisible();

    const above = await button.boundingBox();
    const box = await tooltip.boundingBox();
    const offCentre = (box?.x ?? 0) + (box?.width ?? 0) / 2 - (above?.x ?? 0) - (above?.width ?? 0) / 2;
    expect(Math.abs(offCentre)).toBeLessThanOrEqual(1);
  });

  test('wraps a long tooltip within a 360 px window', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 640 });
    const button = quietButton(page, 'Italique');
    const tooltip = button.locator('ui-tooltip');
    await tooltip.locator('.bubble').evaluate((bubble) => {
      bubble.prepend('Une infobulle très longue '.repeat(4));
    });

    await button.hover();
    await expect(tooltip).toBeVisible();

    const box = await tooltip.boundingBox();
    expect(box?.x).toBeGreaterThanOrEqual(0);
    expect((box?.x ?? 0) + (box?.width ?? 0)).toBeLessThanOrEqual(360);
  });

  test('keeps its tooltip while the pointer goes onto it, and no longer', async ({ page }) => {
    const button = quietButton(page, 'Italique');
    const tooltip = button.locator('ui-tooltip');
    await button.hover();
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

  test('leaves no tooltip behind a button clicked with the mouse, which keeps the focus', async ({ page }) => {
    const clicked = quietButton(page, 'Italique');
    const next = quietButton(page, 'Gras');
    await clicked.click();

    // Another tooltip takes its 500 ms to show: whatever the click left behind is drawn by then.
    await next.hover();
    await expect(next.locator('ui-tooltip')).toBeVisible();

    await expect(clicked).toBeFocused();
    await expect(clicked.locator('ui-tooltip')).toBeHidden();
  });

  test('lets a pointer on its way to the button below press it', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 640 });
    const undo = quietButton(page, 'Annuler');
    const bold = quietButton(page, 'Gras');
    // As the bar of a document wraps at this width: « Gras » right under « Annuler ».
    await undo.evaluate((element) => {
      element.parentElement?.style.setProperty('display', 'grid');
      element.style.order = '-2';
    });
    await bold.evaluate((element) => {
      element.style.order = '-1';
      element.addEventListener('click', () => {
        element.dataset['pressed'] = '';
      });
    });
    await bold.scrollIntoViewIfNeeded();
    const centreOf = async (button: Locator) => {
      const box = await button.boundingBox();
      return [(box?.x ?? 0) + (box?.width ?? 0) / 2, (box?.y ?? 0) + (box?.height ?? 0) / 2] as const;
    };
    const [fromX, fromY] = await centreOf(undo);
    const [toX, toY] = await centreOf(bold);

    // The mouse itself: a click of the locator would wait for the way to clear.
    await page.mouse.move(fromX, fromY);
    await page.mouse.move(toX, toY, { steps: 5 });
    await page.mouse.down();
    await page.mouse.up();

    await expect(bold).toHaveAttribute('data-pressed', '');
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

test.describe('a menu', () => {
  const styles = ['Texte', 'Titre 1 #', 'Titre 2 ##'];

  function menu(page: Page, label = 'Style du texte') {
    const host = page.locator('ui-menu').filter({ has: page.locator(`[role="menu"][aria-label="${label}"]`) });
    // Hidden ones included, to read a choice once the menu has closed.
    const list = host.getByRole('menu', { name: label, includeHidden: true });
    const item = (name: string) => list.getByRole('menuitemradio', { name, exact: true, includeHidden: true });
    return { host, trigger: host.locator('[uiMenuTrigger]'), list, item };
  }

  for (const key of ['Enter', 'Space', 'ArrowDown']) {
    test(`opens on ${key} with the focus on the current choice, which stays the current one`, async ({ page }) => {
      const { trigger, list, item } = menu(page);
      await trigger.focus();

      await page.keyboard.press(key);

      await expect(list).toBeVisible();
      await expect(item('Titre 1 #')).toBeFocused();
      await expect(item('Titre 1 #')).toHaveAttribute('aria-checked', 'true');
      await expect(trigger.locator('ui-tooltip')).toBeHidden();
    });
  }

  test('opens on its first choice when none is current', async ({ page }) => {
    const { trigger, list, item } = menu(page, "Style d'une sélection mêlée");
    await trigger.focus();

    await page.keyboard.press('ArrowDown');

    await expect(item('Texte')).toBeFocused();
    await expect(list.locator('[aria-checked="true"]')).toHaveCount(0);
  });

  test('is walked, chosen from and left with the keyboard alone', async ({ page }) => {
    const { trigger, list, item } = menu(page);
    await trigger.focus();
    await page.keyboard.press('Enter');

    for (const [key, name] of [
      ['ArrowDown', 'Titre 2 ##'],
      ['ArrowDown', 'Texte'],
      ['ArrowUp', 'Titre 2 ##'],
      ['Home', 'Texte'],
      ['End', 'Titre 2 ##'],
      ['ArrowLeft', 'Titre 2 ##'],
      ['ArrowRight', 'Titre 2 ##'],
    ] as const) {
      await page.keyboard.press(key);
      await expect(item(name), key).toBeFocused();
    }
    await page.keyboard.press('Escape');
    await expect(list).toBeHidden();
    await expect(trigger).toBeFocused();

    for (const [key, choice] of [
      ['Enter', 'Titre 2 ##'],
      ['Space', 'Texte'],
    ] as const) {
      await page.keyboard.press('Enter');
      await item(choice).focus();
      await page.keyboard.press(key);
      await expect(list, key).toBeHidden();
      await expect(trigger, key).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(item(choice), key).toHaveAttribute('aria-checked', 'true');
      await page.keyboard.press('Escape');
    }
  });

  test('is closed by Tab, which goes on as from its trigger', async ({ page }) => {
    const { trigger, list, item } = menu(page);
    await trigger.focus();
    await page.keyboard.press('Enter');
    await expect(item('Titre 1 #')).toBeFocused();

    await page.keyboard.press('Tab');

    await expect(list).toBeHidden();
    await expect(menu(page, "Style d'une sélection mêlée").trigger).toBeFocused();

    await trigger.focus();
    await page.keyboard.press('Enter');
    await expect(item('Titre 1 #')).toBeFocused();
    await page.keyboard.press('Shift+Tab');

    await expect(list).toBeHidden();
    await expect(trigger).toBeFocused();
  });

  test('opens on a click no pointer gives, as a screen reader sends it, with the focus on the current choice', async ({ page }) => {
    const { trigger, list, item } = menu(page);

    await trigger.dispatchEvent('click');

    await expect(list).toBeVisible();
    await expect(item('Titre 1 #')).toBeFocused();
    await trigger.dispatchEvent('click');
    await expect(list).toBeHidden();
  });

  test('works under the mouse with the focus kept in a field, which mousedown cancelled leaves there', async ({ page }) => {
    const { host, trigger, list, item } = menu(page);
    await host.evaluate((element) => {
      element.addEventListener('mousedown', (event) => {
        event.preventDefault();
      });
    });
    const input = field(page, 'Saisie').locator('input');
    await input.focus();

    await trigger.click();
    await expect(list).toBeVisible();
    await expect(input).toBeFocused();
    await trigger.click();
    await expect(list).toBeHidden();
    await expect(input).toBeFocused();

    await trigger.click();
    await item('Titre 2 ##').click();
    await expect(list).toBeHidden();
    await expect(input).toBeFocused();
    await expect(item('Titre 2 ##')).toHaveAttribute('aria-checked', 'true');
  });

  test('is closed by a press or a key outside it, Escape doing nothing else', async ({ page }) => {
    const { trigger, list } = menu(page);
    const input = field(page, 'Saisie').locator('input');

    await trigger.click();
    await page.getByRole('heading', { name: 'Menu', exact: true }).click();
    await expect(list).toBeHidden();

    await trigger.click();
    await expect(list).toBeVisible();
    await input.focus();
    await page.keyboard.press('a');
    await expect(list).toBeHidden();
    await expect(input).toHaveValue('a');

    await input.evaluate((element: HTMLInputElement) => {
      element.addEventListener('keydown', (event) => {
        element.setAttribute('data-reached', event.key);
      });
    });
    await trigger.click();
    await expect(list).toBeVisible();
    await input.focus();
    await page.keyboard.press('Escape');
    await expect(list).toBeHidden();
    await expect(input).toBeFocused();
    await expect(input).not.toHaveAttribute('data-reached');
  });

  test('answers a finger on 44 px', async ({ page }) => {
    const { trigger, list, item } = menu(page);
    await trigger.click();
    await expect(list).toBeVisible();

    for (const control of [trigger, ...styles.map(item)]) {
      const box = await control.boundingBox();
      expect(box?.height).toBeGreaterThanOrEqual(touchTarget);
      expect(box?.width).toBeGreaterThanOrEqual(touchTarget);
    }
  });

  test('passes over a button that wraps under its trigger', async ({ page }) => {
    const { trigger, list } = menu(page);
    const below = menu(page, "Style d'une sélection mêlée");
    await below.host.evaluate((element) => {
      element.setAttribute('style', 'margin: 0; flex-basis: 100%');
    });
    await trigger.click();
    await expect(list).toBeVisible();

    const covered = await below.trigger.evaluate((element) => {
      const { left, top, height } = element.getBoundingClientRect();
      return document.elementFromPoint(left + height / 2, top + height / 2)?.closest('[role="menu"]')?.getAttribute('aria-label');
    });

    expect(covered).toBe('Style du texte');
  });

  for (const width of [1280, 360]) {
    test(`opens under its trigger, over the page and within a ${String(width)} px window`, async ({ page }) => {
      await page.setViewportSize({ width, height: 640 });
      const sizes = () => page.evaluate(() => [document.documentElement.scrollWidth, document.documentElement.scrollHeight]);
      const [pageWidth] = await sizes();
      expect(pageWidth).toBeLessThanOrEqual(width);

      for (const label of ['Style du texte', "Style d'une sélection mêlée"]) {
        const { host, trigger, list } = menu(page, label);
        await host.evaluate((element) => {
          element.scrollIntoView();
        });
        const around = await sizes();
        const before = await host.boundingBox();
        await trigger.click();
        await expect(list, label).toBeVisible();

        const above = await trigger.boundingBox();
        const box = await list.boundingBox();
        expect(await host.boundingBox(), label).toEqual(before);
        expect(await sizes(), label).toEqual(around);
        expect(box?.y, label).toBeGreaterThanOrEqual((above?.y ?? 0) + (above?.height ?? 0));
        expect(box?.x, label).toBeGreaterThanOrEqual(0);
        expect((box?.x ?? 0) + (box?.width ?? 0), label).toBeLessThanOrEqual(width);
        const room = width - (above?.x ?? 0);
        if (room >= (box?.width ?? 0)) expect(Math.abs((box?.x ?? 0) - (above?.x ?? 0)), label).toBeLessThanOrEqual(1);
        expect(
          await list.evaluate((element) => {
            const { left, bottom, width: listWidth } = element.getBoundingClientRect();
            return element.contains(document.elementFromPoint(left + listWidth / 2, bottom - 8));
          }),
          label,
        ).toBe(true);
        await page.keyboard.press('Escape');

        await trigger.focus();
        await page.keyboard.press('Enter');
        await expect(list, label).toBeVisible();
        expect(await page.evaluate(() => window.scrollX), label).toBe(0);
        const reopened = await list.boundingBox();
        expect((reopened?.x ?? 0) + (reopened?.width ?? 0), label).toBeLessThanOrEqual(width);
        await page.keyboard.press('Escape');
      }
    });
  }

  test('keeps its border, the focused choice and the checked one visible in forced colours', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    const { trigger, list, item } = menu(page);
    await trigger.focus();
    await page.keyboard.press('Enter');
    await expect(item('Titre 1 #')).toBeFocused();

    const background = await page.evaluate(() => getComputedStyle(document.body).backgroundColor);
    const border = await list.evaluate((element) => {
      const style = getComputedStyle(element);
      return { line: style.borderTopStyle, width: parseFloat(style.borderTopWidth), color: style.borderTopColor };
    });
    expect(border.line).toBe('solid');
    expect(border.width).toBeGreaterThan(0);
    expect(border.color).not.toBe(background);

    const ring = await item('Titre 1 #').evaluate((element) => {
      const style = getComputedStyle(element);
      return { line: style.outlineStyle, width: parseFloat(style.outlineWidth), color: style.outlineColor };
    });
    expect(ring.line).toBe('solid');
    expect(ring.width).toBeGreaterThan(0);
    expect(ring.color).not.toBe(background);
    await expect(item('Texte')).toHaveCSS('outline-style', 'none');

    await expect(item('Titre 1 #').locator('ui-icon')).toBeVisible();
    await expect(item('Titre 1 #').locator('path')).not.toHaveCSS('stroke', background);
    await expect(item('Texte').locator('ui-icon')).toBeHidden();
  });
});
