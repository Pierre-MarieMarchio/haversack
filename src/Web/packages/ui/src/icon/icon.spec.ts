import { TestBed } from '@angular/core/testing';
import { Icon } from '../index.ts';

async function draw(paths: readonly string[]): Promise<HTMLElement> {
  const fixture = TestBed.createComponent(Icon);
  fixture.componentRef.setInput('icon', paths);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('Icon', () => {
  it('draws one path for each entry, in a box of 24 by 24', async () => {
    const element = await draw(['M9 14 4 9l5-5', 'M4 9h10']);

    const svg = element.querySelector('svg');
    expect(svg?.getAttribute('viewBox')).toBe('0 0 24 24');
    expect([...element.querySelectorAll('svg > path')].map((path) => path.getAttribute('d'))).toEqual(['M9 14 4 9l5-5', 'M4 9h10']);
  });

  it('is hidden from a screen reader', async () => {
    const element = await draw(['M20 6 9 17l-5-5']);

    expect(element.getAttribute('aria-hidden')).toBe('true');
  });
});
