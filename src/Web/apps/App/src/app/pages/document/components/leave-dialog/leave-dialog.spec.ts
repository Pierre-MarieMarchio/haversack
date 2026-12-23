import { TestBed } from '@angular/core/testing';
import { addModalMethods } from '../../../../../testing/dialog';
import { found } from '../../../../../testing/written-page';
import { LeaveDialog } from './leave-dialog';

async function create() {
  const fixture = TestBed.createComponent(LeaveDialog);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const dialog = found(element.querySelector('dialog'), 'window');

  return {
    dialog,
    closeAsTheBrowserDoes: async () => {
      dialog.close();
      await fixture.whenStable();
    },
    ask: async () => {
      const answers: boolean[] = [];
      void fixture.componentInstance.ask().then((isLeaving) => answers.push(isLeaving));
      await fixture.whenStable();
      return answers;
    },
    click: async (name: string) => {
      found(
        [...element.querySelectorAll('button')].find((button) => button.textContent.trim() === name),
        `button « ${name} »`,
      ).click();
      await fixture.whenStable();
    },
  };
}

describe('LeaveDialog', () => {
  beforeAll(addModalMethods);

  it('is closed until it is asked', async () => {
    const { dialog } = await create();

    expect(dialog.open).toBe(false);
  });

  it.each([
    ['Rester', false],
    ['Partir et perdre la saisie', true],
  ])('answers to « %s » with %s, and closes', async (choice, isLeaving) => {
    const { dialog, ask, click } = await create();
    const answers = await ask();
    expect(dialog.open).toBe(true);

    await click(choice);

    expect(answers).toEqual([isLeaving]);
    expect(dialog.open).toBe(false);
  });

  it('answers to stay when the browser closes it, as on Escape, and can be asked again', async () => {
    const { dialog, ask, click, closeAsTheBrowserDoes } = await create();
    const first = await ask();

    await closeAsTheBrowserDoes();
    const second = await ask();

    expect(first).toEqual([false]);
    expect(dialog.open).toBe(true);
    await click('Rester');
    expect(second).toEqual([false]);
  });

  it('gives its answer to the last question alone, when asked again while open', async () => {
    const { ask, click } = await create();
    const first = await ask();
    const second = await ask();

    await click('Partir et perdre la saisie');

    expect(first).toEqual([]);
    expect(second).toEqual([true]);
  });
});
