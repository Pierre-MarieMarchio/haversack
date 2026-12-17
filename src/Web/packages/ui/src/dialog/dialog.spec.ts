import { Component, signal } from '@angular/core';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { Button, Dialog } from '../index.ts';

@Component({
  imports: [Button, Dialog],
  template: `
    <ui-dialog heading="Supprimer la campagne ?" [(open)]="open">
      <p>Elle ira dans la corbeille.</p>
      <button uiButton variant="danger" (click)="open.set(false)">Supprimer</button>
    </ui-dialog>
  `,
})
class Host {
  readonly open = signal(false);
}

/** jsdom has the element without its modal methods: these do what the HTML standard says of "open" and "close". */
function addModalMethods(dialog: HTMLDialogElement): void {
  dialog.showModal = () => {
    dialog.open = true;
  };
  dialog.close = () => {
    dialog.open = false;
    dialog.dispatchEvent(new Event('close'));
  };
}

describe('Dialog', () => {
  let fixture: ComponentFixture<Host>;
  let dialog: HTMLDialogElement;

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const found = (fixture.nativeElement as HTMLElement).querySelector('dialog');
    if (found === null) throw new Error('The component renders no dialog.');
    dialog = found;
    addModalMethods(dialog);
  });

  it('opens and closes with its model', async () => {
    expect(dialog.open).toBe(false);

    fixture.componentInstance.open.set(true);
    await fixture.whenStable();
    expect(dialog.open).toBe(true);

    dialog.querySelector('button')?.click();
    await fixture.whenStable();
    expect(dialog.open).toBe(false);
  });

  it('tells its model when the browser closes it, as Escape does', async () => {
    fixture.componentInstance.open.set(true);
    await fixture.whenStable();

    dialog.close();

    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('is named by its heading', () => {
    const heading = dialog.querySelector('h2');

    expect(heading?.textContent).toBe('Supprimer la campagne ?');
    expect(dialog.getAttribute('aria-labelledby')).toBe(heading?.id);
  });
});
