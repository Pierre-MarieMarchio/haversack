import { Component, signal } from '@angular/core';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { Field, FieldControl } from '../index.ts';

@Component({
  imports: [Field, FieldControl],
  template: `
    <ui-field label="Nom" [hint]="hint()" [error]="error()"><input uiControl /></ui-field>
    <ui-field label="Notes"><textarea uiControl></textarea></ui-field>
    <ui-field label="Partager" layout="inline"><input uiControl type="checkbox" role="switch" /></ui-field>
    <ui-field label="Titre" isLabelHidden><input uiControl /></ui-field>
  `,
})
class Host {
  readonly hint = signal<string | undefined>(undefined);
  readonly error = signal<string | undefined>(undefined);
}

function pageOf(fixture: ComponentFixture<Host>): HTMLElement {
  return fixture.nativeElement as HTMLElement;
}

function descriptionOf(page: HTMLElement, control: Element | null): string[] {
  const ids = control?.getAttribute('aria-describedby')?.split(' ') ?? [];
  return ids.map((id) => page.querySelector(`[id="${id}"]`)?.textContent ?? `nothing has the id ${id}`);
}

describe('Field', () => {
  let fixture: ComponentFixture<Host>;

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
  });

  it('names each control by its own label', () => {
    const controls = [...pageOf(fixture).querySelectorAll<HTMLInputElement | HTMLTextAreaElement>('[uiControl]')];

    expect(controls.map((control) => control.labels?.[0]?.textContent)).toEqual(['Nom', 'Notes', 'Partager', 'Titre']);
  });

  it('keeps a hidden label for a screen reader alone, and shows the others', () => {
    const labels = [...pageOf(fixture).querySelectorAll('label')];

    expect(labels.map((label) => label.classList.contains('hidden-from-sight'))).toEqual([false, false, false, true]);
    // By the style of `ui` itself: an app may declare no class of that name.
    expect(labels.map((label) => getComputedStyle(label).position === 'absolute')).toEqual([false, false, false, true]);
  });

  it('turns a switch on by its label', () => {
    const control = pageOf(fixture).querySelector<HTMLInputElement>('[role="switch"]');

    control?.labels?.[0]?.click();

    expect(control?.checked).toBe(true);
  });

  it('describes nothing and is valid at first', () => {
    const control = pageOf(fixture).querySelector('input');

    expect(control?.hasAttribute('aria-describedby')).toBe(false);
    expect(control?.hasAttribute('aria-invalid')).toBe(false);
  });

  it('links the hint and the error to the control', async () => {
    fixture.componentInstance.hint.set('120 caractères au plus');
    fixture.componentInstance.error.set('Donnez un nom.');
    await fixture.whenStable();
    const control = pageOf(fixture).querySelector('input');

    expect(descriptionOf(pageOf(fixture), control)).toEqual(['120 caractères au plus', 'Donnez un nom.']);
    expect(control?.getAttribute('aria-invalid')).toBe('true');
  });

  it('announces an error in a region that was there before it', async () => {
    const region = pageOf(fixture).querySelector('[aria-live="polite"]');
    expect(region?.textContent).toBe('');

    fixture.componentInstance.error.set('Donnez un nom.');
    await fixture.whenStable();

    expect(region?.isConnected).toBe(true);
    expect(region?.textContent).toBe('Donnez un nom.');
  });
});
