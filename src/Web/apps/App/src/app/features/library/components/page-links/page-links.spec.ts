import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PageLinks } from './page-links';

async function show(page: number, totalPages: number) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(PageLinks);
  fixture.componentRef.setInput('page', page);
  fixture.componentRef.setInput('totalPages', totalPages);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  return {
    element,
    items: () => [...element.querySelectorAll('li')].map((item) => item.textContent.trim()),
    links: () => [...element.querySelectorAll('a')].map((link) => [link.textContent.trim(), link.getAttribute('href')]),
    current: () => [...element.querySelectorAll('[aria-current]')].map((link) => [link.textContent.trim(), link.getAttribute('aria-current')]),
  };
}

describe('PageLinks', () => {
  it.each([0, 1])('shows nothing for a list of %i page', async (totalPages) => {
    const { element } = await show(1, totalPages);

    expect(element.querySelector('nav')).toBeNull();
    expect(element.textContent.trim()).toBe('');
  });

  it('links to the page before, to each page shown and to the page after, the first one without a page in its address', async () => {
    const { element, links, items } = await show(2, 7);

    expect(element.querySelector('nav')?.getAttribute('aria-label')).toBe('Pages de la liste');
    expect(items()).toEqual(['Précédente', '1', '2', '3', '…', '7', 'Suivante']);
    expect(links()).toEqual([
      ['Précédente', '/'],
      ['1', '/'],
      ['2', '/?page=2'],
      ['3', '/?page=3'],
      ['7', '/?page=7'],
      ['Suivante', '/?page=3'],
    ]);
  });

  it('marks the current page, and only it', async () => {
    const { current } = await show(2, 7);

    expect(current()).toEqual([['2', 'page']]);
  });

  it.each([
    ['no « Précédente » on the first page', 1, ['1', '2', 'Suivante']],
    ['no « Suivante » on the last', 2, ['Précédente', '1', '2']],
  ])('offers %s', async (_, page, shown) => {
    const { items } = await show(page, 2);

    expect(items()).toEqual(shown);
  });
});
