import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Message } from '../index.ts';

@Component({
  imports: [Message],
  template: `
    <ui-message>Pas de réseau.</ui-message>
    <ui-message tone="danger">Le chargement a échoué.</ui-message>
  `,
})
class Host {}

describe('Message', () => {
  it('interrupts a screen reader only for a failure', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const messages = [...(fixture.nativeElement as HTMLElement).querySelectorAll('ui-message')];

    expect(messages.map((message) => [message.getAttribute('role'), message.textContent])).toEqual([
      ['status', 'Pas de réseau.'],
      ['alert', 'Le chargement a échoué.'],
    ]);
  });
});
