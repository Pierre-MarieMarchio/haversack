import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button } from '../index.ts';

@Component({
  imports: [Button],
  template: `
    <button uiButton>{{ label }}</button>
    <button uiButton type="submit">Envoyer</button>
  `,
})
class Host {
  protected readonly label = 'Ouvrir';
}

describe('Button', () => {
  async function render(): Promise<HTMLButtonElement[]> {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')];
  }

  it('shows its content in the native button', async () => {
    const [button] = await render();

    expect(button?.textContent).toBe('Ouvrir');
  });

  it('sends a form only when asked to', async () => {
    const buttons = await render();

    expect(buttons.map((button) => button.type)).toEqual(['button', 'submit']);
  });
});
