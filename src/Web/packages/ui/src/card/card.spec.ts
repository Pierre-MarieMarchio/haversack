import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Card } from '../index.ts';

@Component({
  imports: [Card],
  template: `<ul><li uiCard><h2>Les Cendres</h2></li></ul>`,
})
class Host {}

describe('Card', () => {
  it('leaves the native element and its content as they are', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('ul > li > h2')?.textContent).toBe('Les Cendres');
  });
});
