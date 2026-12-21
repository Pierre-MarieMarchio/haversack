import { TestBed } from '@angular/core/testing';
import { Home } from './home';

describe('Home', () => {
  it('shows its title to a screen reader and nothing else', async () => {
    const fixture = TestBed.createComponent(Home);
    await fixture.whenStable();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('main h1')?.textContent).toBe('Haversack');
    expect(page.textContent.trim()).toBe('Haversack');
  });
});
