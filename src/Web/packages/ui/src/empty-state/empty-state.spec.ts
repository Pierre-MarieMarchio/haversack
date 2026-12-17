import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button, EmptyState } from '../index.ts';

@Component({
  imports: [Button, EmptyState],
  template: `
    <ui-empty-state heading="Aucune campagne"
      ><button uiButton>Créer une campagne</button>Votre première campagne apparaîtra ici.</ui-empty-state
    >
  `,
})
class Host {}

describe('EmptyState', () => {
  it('reads as what is empty, then why, then what to do', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const parts = [...(fixture.nativeElement as HTMLElement).querySelectorAll('ui-empty-state > *')];

    expect(parts.map((part) => part.textContent.trim())).toEqual([
      'Aucune campagne',
      'Votre première campagne apparaîtra ici.',
      'Créer une campagne',
    ]);
  });
});
