import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Badge } from '../index.ts';

@Component({
  imports: [Badge],
  template: `<ui-badge>Brouillon</ui-badge><ui-badge tone="danger">Supprimé</ui-badge>`,
})
class Host {}

describe('Badge', () => {
  it('shows its text, and is neutral unless told otherwise', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const badges = [...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('ui-badge')];

    expect(badges.map((badge) => [badge.textContent, badge.dataset['tone']])).toEqual([
      ['Brouillon', 'neutral'],
      ['Supprimé', 'danger'],
    ]);
  });
});
