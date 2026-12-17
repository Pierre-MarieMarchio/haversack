import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button } from '../index.ts';

@Component({
  imports: [Button],
  template: `
    <button uiButton>Ouvrir</button>
    <button uiButton type="submit" variant="danger">Supprimer</button>
    <a uiButton href="/aide">Aide</a>
  `,
})
class Host {}

describe('Button', () => {
  async function render(): Promise<HTMLElement[]> {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('[uiButton]')];
  }

  it('shows its content in the native element', async () => {
    const elements = await render();

    expect(elements.map((element) => element.textContent)).toEqual(['Ouvrir', 'Supprimer', 'Aide']);
  });

  it('sends a form only when asked to, and gives no type to a link', async () => {
    const elements = await render();

    expect(elements.map((element) => element.getAttribute('type'))).toEqual(['button', 'submit', null]);
  });

  it('is primary unless told otherwise', async () => {
    const elements = await render();

    expect(elements.map((element) => element.dataset['variant'])).toEqual(['primary', 'danger', 'primary']);
  });
});
