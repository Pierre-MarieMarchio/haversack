import { TestBed } from '@angular/core/testing';
import { Loading } from '../index.ts';

describe('Loading', () => {
  it('says what is loading, and hides the spinner from a screen reader', async () => {
    const fixture = TestBed.createComponent(Loading);
    fixture.componentRef.setInput('label', 'Chargement des espaces…');
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.getAttribute('role')).toBe('status');
    expect(element.textContent).toBe('Chargement des espaces…');
    expect(element.querySelector('.spinner')?.getAttribute('aria-hidden')).toBe('true');
  });
});
