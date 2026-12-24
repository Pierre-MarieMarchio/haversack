import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { Component, LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { SearchResult } from '../../models/search-result.model';
import { SEARCH_PORT, type SearchOutcome, type SearchPort } from '../../ports/search.port';
import { SearchStore } from '../../stores/search.store';
import { TitleSearch } from './title-search';

@Component({ template: '' })
class Screen {}

@Component({
  imports: [TitleSearch],
  template: `
    <app-title-search
      [spaceId]="spaceId()"
      [canCreate]="canCreate()"
      [documentLink]="documentLink"
      (createAsked)="created.push($event)"
      (foldersAsked)="foldersAsks = foldersAsks + 1"
      (resultChosen)="chosen.push($event)"
    >
      <article>The content of the screen<textarea></textarea></article>
    </app-title-search>
  `,
})
class Host {
  readonly spaceId = signal<string | null>('brumes');
  readonly canCreate = signal(true);
  readonly documentLink = (spaceId: string, documentId: string) => ['/spaces', spaceId, 'documents', documentId];
  readonly created: string[] = [];
  readonly chosen: string[] = [];
  foldersAsks = 0;
}

const aria: SearchResult = { id: 'aria', title: 'Aria', lastChangedAt: '2026-12-23T12:00:00Z' };
const brom: SearchResult = { id: 'brom', title: 'Brom', lastChangedAt: '2026-01-02T12:00:00Z' };
const failure = 'La recherche ne répond pas. Vous pouvez retrouver vos documents par les dossiers.';

function found(results: SearchResult[], totalCount = results.length): SearchOutcome {
  return { status: 'found', results, totalCount };
}

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

function textOf(element: Element | null | undefined): string | undefined {
  return element?.textContent.replace(/\s+/g, ' ').trim();
}

describe('TitleSearch', () => {
  const searchTitles = vi.fn<SearchPort['searchTitles']>();

  beforeAll(() => {
    registerLocaleData(localeFr);
  });

  beforeEach(() => {
    vi.useFakeTimers();
    searchTitles.mockReset().mockResolvedValue(found([aria]));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function show() {
    TestBed.configureTestingModule({
      providers: [
        SearchStore,
        { provide: SEARCH_PORT, useValue: { searchTitles } },
        { provide: LOCALE_ID, useValue: 'fr' },
        provideRouter([{ path: '**', component: Screen }]),
      ],
    });
    const fixture = TestBed.createComponent(Host);
    const page = fixture.nativeElement as HTMLElement;
    document.body.append(page);
    const wait = async (milliseconds = 0) => {
      await vi.advanceTimersByTimeAsync(milliseconds);
      fixture.detectChanges();
    };
    await wait();

    const bar = () => present(page.querySelector<HTMLInputElement>('input'), 'bar');
    const zone = () => page.querySelector('section');
    const button = (text: string) => [...page.querySelectorAll('button')].find((found) => textOf(found) === text);
    const type = async (text: string, pause = 0) => {
      bar().value = text;
      bar().dispatchEvent(new Event('input'));
      await wait(pause);
    };
    const key = async (name: 'Enter' | 'Escape', target: Element = bar()) => {
      const event = new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true });
      target.dispatchEvent(event);
      await wait();
      return event;
    };

    return {
      component: fixture.debugElement.query(By.directive(TitleSearch)).componentInstance as TitleSearch,
      host: fixture.componentInstance,
      page,
      wait,
      bar,
      zone,
      button,
      type,
      key,
      search: async (text: string) => {
        await type(text);
        await key('Enter');
      },
      press: async (text: string) => {
        present(button(text), `button « ${text} »`).click();
        await wait();
      },
      announced: () => textOf(page.querySelector('div[role="status"]')),
      titles: () => [...page.querySelectorAll('li a')].map((link) => textOf(link)),
    };
  }

  it('shows the content alone until there is a space to search', async () => {
    const { host, page, wait } = await show();

    host.spaceId.set(null);
    await wait();

    expect(page.querySelector('input, [role="status"]')).toBeNull();
    expect(textOf(page)).toBe('The content of the screen');
  });

  it('puts a named bar first, then the zone once open, then the content', async () => {
    const { page, bar, zone, search } = await show();
    expect(textOf(bar().labels?.[0])).toBe('Rechercher un titre');
    expect(zone()).toBeNull();

    await search('ar');

    const order = [...page.querySelectorAll('input, section, article')].map((element) => element.tagName);
    expect(order).toEqual(['INPUT', 'SECTION', 'ARTICLE']);
    expect(textOf(zone()?.querySelector('h2'))).toBe('Résultats de la recherche');
    expect(zone()?.getAttribute('aria-labelledby')).toBe(zone()?.querySelector('h2')?.id);
  });

  it('never takes the content of the screen out of the page during a search, nor loses what was typed in it', async () => {
    let answer: (outcome: SearchOutcome) => void = () => undefined;
    searchTitles.mockReturnValueOnce(new Promise((resolve) => (answer = resolve))).mockResolvedValue({ status: 'failed' });
    const { page, zone, wait, search, key, press, titles, announced } = await show();
    const field = present(page.querySelector('textarea'), 'field in the content');
    field.value = 'Not sent yet';
    // The focus tells a node taken out and put back from one that stayed.
    field.focus();
    const expectSameField = () => {
      expect(page.querySelector('textarea')).toBe(field);
      expect(field.value).toBe('Not sent yet');
    };

    await search('ar');
    expect(zone()).not.toBeNull();
    expectSameField();
    expect(document.activeElement).toBe(field);

    answer(found([aria]));
    await wait();
    expect(titles()).toEqual(['Aria']);
    expectSameField();
    expect(document.activeElement).toBe(field);

    await search('arr');
    expect(announced()).toBe(failure);
    expectSameField();
    expect(document.activeElement).toBe(field);

    await press('Fermer');
    expect(zone()).toBeNull();
    expectSameField();

    await key('Enter');
    await press('Effacer la recherche');
    expect(zone()).toBeNull();
    expectSameField();
  });

  it('searches 250 ms after the last key', async () => {
    const { type } = await show();

    await type('a', 200);
    await type('ar', 249);
    expect(searchTitles).not.toHaveBeenCalled();
    await type('ar ', 250);

    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'ar');
  });

  it('searches at once on Enter, and not again at the end of the pause', async () => {
    const { type, key, wait } = await show();
    await type('ar');

    await key('Enter');
    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'ar');
    await wait(250);

    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('does not try a failed search again at the end of the pause that Enter cut short', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    const { search, wait } = await show();
    await search('ar');

    await wait(250);

    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('neither searches nor opens a zone on Enter in an empty bar', async () => {
    const { zone, key } = await show();

    await key('Enter');

    expect(searchTitles).not.toHaveBeenCalled();
    expect(zone()).toBeNull();
  });

  it('opens a closed zone again on Enter, without asking', async () => {
    const { zone, search, key, press, titles } = await show();
    await search('ar');
    await press('Fermer');

    await key('Enter');

    expect(zone()).not.toBeNull();
    expect(titles()).toEqual(['Aria']);
    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it.each(['', '   '])('closes the zone and searches nothing once the text is %j', async (text) => {
    const { zone, search, type } = await show();
    await search('ar');

    await type(text, 250);

    expect(zone()).toBeNull();
    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('drops a search under way once the text is erased, whose late answer opens nothing', async () => {
    let answer: (outcome: SearchOutcome) => void = () => undefined;
    searchTitles.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    const { zone, search, type, wait, announced } = await show();
    await search('ar');

    await type('');
    answer(found([aria]));
    await wait();

    expect(zone()).toBeNull();
    expect(announced()).toBe('');
  });

  it('asks again for a text typed anew after it was erased', async () => {
    const { search, type } = await show();
    await search('ar');

    await type('');
    await search('ar');

    expect(searchTitles.mock.calls).toEqual([['brumes', 'ar'], ['brumes', 'ar']]);
  });

  it('erases the text by its button, which gives the focus to the bar and leaves', async () => {
    const { bar, zone, button, type, search, press } = await show();
    expect(button('Effacer la recherche')).toBeUndefined();
    await search('ar');
    await type('arr');

    await press('Effacer la recherche');

    expect(bar().value).toBe('');
    expect(document.activeElement).toBe(bar());
    expect(zone()).toBeNull();
    expect(button('Effacer la recherche')).toBeUndefined();
  });

  it.each([
    ['101 characters', 'a'.repeat(101)],
    ['51 characters of two UTF-16 units each', '🐉'.repeat(51)],
  ])('says under the bar that %s are too many, and sends nothing', async (_, text) => {
    const { page, bar, type, key, wait } = await show();

    await type(text, 250);
    await key('Enter');
    await wait(250);

    const described = bar().getAttribute('aria-describedby') ?? '';
    expect(textOf(page.querySelector(`[id="${described}"]`))).toBe('100 caractères au plus.');
    expect(bar().getAttribute('aria-invalid')).toBe('true');
    expect(searchTitles).not.toHaveBeenCalled();
  });

  it('counts the 100 characters without the spaces at the edges, and cuts nothing', async () => {
    const { bar, search } = await show();

    await search(`  ${'a'.repeat(100)}  `);

    expect(bar().hasAttribute('aria-invalid')).toBe(false);
    expect(bar().hasAttribute('maxlength')).toBe(false);
    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'a'.repeat(100));
  });

  it('says that a search is under way', async () => {
    searchTitles.mockReturnValueOnce(new Promise(() => undefined));
    const { zone, search, announced } = await show();

    await search('ar');

    expect(textOf(zone()?.querySelector('ui-loading'))).toBe('Recherche en cours…');
    expect(announced()).toBe('');
  });

  it('keeps the results shown while the next ones are awaited, and announces nothing', async () => {
    const { zone, search, announced, titles } = await show();
    await search('ar');
    searchTitles.mockReturnValueOnce(new Promise(() => undefined));

    await search('br');

    expect(titles()).toEqual(['Aria']);
    expect(zone()?.querySelector('ui-loading')).not.toBeNull();
    expect(announced()).toBe('');
  });

  it('shows each result by its title, which leads to the document, then the day of its last change', async () => {
    searchTitles.mockResolvedValueOnce(found([aria, brom]));
    const { zone, search, titles } = await show();

    await search('r');

    expect(titles()).toEqual(['Aria', 'Brom']);
    expect([...(zone()?.querySelectorAll('li a') ?? [])].map((link) => link.getAttribute('href'))).toEqual([
      '/spaces/brumes/documents/aria',
      '/spaces/brumes/documents/brom',
    ]);
    expect([...(zone()?.querySelectorAll('li p') ?? [])].map(textOf)).toEqual([
      'Modifié le 23 décembre 2026',
      'Modifié le 2 janvier 2026',
    ]);
  });

  it.each([
    ['1 résultat', 1, 1],
    ['2 résultats', 2, 2],
    ['23 résultats, les 2 premiers sont affichés. Précisez votre recherche.', 2, 23],
  ])('says « %s », to the eye and to a screen reader', async (sentence, shown, total) => {
    searchTitles.mockResolvedValueOnce(found([aria, brom].slice(0, shown), total));
    const { zone, search, announced } = await show();

    await search('r');

    expect(textOf(zone()?.querySelector(':scope > p'))).toBe(sentence);
    expect(announced()).toBe(sentence);
  });

  it('has its live region before anything is searched', async () => {
    const { announced } = await show();

    expect(announced()).toBe('');
  });

  it('offers to create a document of the text searched when no title matches', async () => {
    searchTitles.mockResolvedValueOnce(found([]));
    const { host, zone, search, type, press, announced } = await show();
    await search(' drakon ');

    const empty = zone()?.querySelector('ui-empty-state');
    expect(textOf(empty?.querySelector('.heading'))).toBe('Aucun titre ne correspond');
    expect(textOf(empty?.querySelector('.explanation'))).toBe('Modifiez votre saisie, ou créez un document « drakon ».');
    expect(announced()).toBe('Aucun titre ne correspond');
    await type('drakons');
    await press('Créer « drakon »');

    expect(host.created).toEqual(['drakon']);
  });

  it.each<[string, SearchOutcome, boolean]>([
    ['there is nowhere to create it', found([]), false],
    ['nothing is left of the text to search', { status: 'nothingToSearch' }, true],
  ])('only asks to change the text when %s', async (_, outcome, canCreate) => {
    searchTitles.mockResolvedValueOnce(outcome);
    const { host, zone, search, wait, announced } = await show();
    host.canCreate.set(canCreate);
    await wait();

    await search('¨');

    const empty = zone()?.querySelector('ui-empty-state');
    expect(textOf(empty?.querySelector('.heading'))).toBe('Aucun titre ne correspond');
    expect(textOf(empty?.querySelector('.explanation'))).toBe('Modifiez votre saisie.');
    expect(empty?.querySelector('button')).toBeNull();
    expect(announced()).toBe('Aucun titre ne correspond');
  });

  it('says that the search failed, and offers to try again or to go through the folders', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    const { zone, button, search, announced } = await show();

    await search('ar');

    expect(textOf(zone()?.querySelector('p.failure'))).toBe(failure);
    expect(announced()).toBe(failure);
    expect(button('Réessayer')).toBeDefined();
    expect(button('Ouvrir les dossiers')).toBeDefined();
  });

  it('tries the same search again, and leaves the focus on the title of the zone', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    const { zone, search, press, titles } = await show();
    await search('ar');

    await press('Réessayer');

    expect(searchTitles.mock.calls).toEqual([['brumes', 'ar'], ['brumes', 'ar']]);
    expect(titles()).toEqual(['Aria']);
    expect(document.activeElement).toBe(zone()?.querySelector('h2'));
  });

  it('tries again the text that failed, whatever the bar holds since', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    const { search, type, press } = await show();
    await search('ar');
    await type('a'.repeat(101));

    await press('Réessayer');

    expect(searchTitles.mock.calls).toEqual([['brumes', 'ar'], ['brumes', 'ar']]);
  });

  it('closes the zone and asks for the folders', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    const { host, zone, search, press } = await show();
    await search('ar');

    await press('Ouvrir les dossiers');

    expect(zone()).toBeNull();
    expect(host.foldersAsks).toBe(1);
  });

  it.each(['the bar', 'the zone'])('closes on Escape in %s, keeps the text and gives the focus to the bar', async (where) => {
    const { bar, zone, search, key, announced } = await show();
    await search('ar');

    const event = await key('Escape', where === 'the bar' ? bar() : present(zone()?.querySelector('a'), 'result'));

    expect(zone()).toBeNull();
    expect(bar().value).toBe('ar');
    expect(document.activeElement).toBe(bar());
    // A browser empties a search field on Escape.
    expect(event.defaultPrevented).toBe(true);
    expect(announced()).toBe('');
  });

  it('closes by its button, keeps the text and gives the focus to the bar', async () => {
    const { bar, zone, search, press } = await show();
    await search('ar');

    await press('Fermer');

    expect(zone()).toBeNull();
    expect(bar().value).toBe('ar');
    expect(document.activeElement).toBe(bar());
  });

  it('drops the pause under way once closed, so that nothing opens the zone again', async () => {
    const { zone, search, type, key, wait } = await show();
    await search('ar');
    await type('arr', 100);

    await key('Escape');
    await wait(250);

    expect(zone()).toBeNull();
    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('closes on the choice of a result, and says which one', async () => {
    const { host, zone, search, page, wait } = await show();
    await search('ar');

    page.querySelector<HTMLElement>('li a')?.click();
    await wait();

    expect(zone()).toBeNull();
    expect(host.chosen).toEqual(['aria']);
  });

  it.each(['ctrlKey', 'metaKey', 'shiftKey', 'altKey'])('stays open when a result is opened aside, with %s', async (modifier) => {
    const { host, zone, search, page, wait } = await show();
    await search('ar');

    page.querySelector('li a')?.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, [modifier]: true }));
    await wait();

    expect(zone()).not.toBeNull();
    expect(host.chosen).toEqual([]);
  });

  it('keeps neither the text, nor the results, nor the pause of the space left', async () => {
    const { host, bar, zone, search, type, wait } = await show();
    await search('ar');
    await type('arr', 100);

    host.spaceId.set('cendres');
    await wait(250);

    expect(bar().value).toBe('');
    expect(zone()).toBeNull();
    expect(searchTitles).toHaveBeenCalledOnce();
    await search('ar');
    expect(searchTitles).toHaveBeenLastCalledWith('cendres', 'ar');
  });

  it('sends nothing once it has left the screen', async () => {
    const { type } = await show();
    await type('ar', 100);

    TestBed.resetTestingModule();
    await vi.advanceTimersByTimeAsync(250);

    expect(searchTitles).not.toHaveBeenCalled();
  });

  // The search shown is asked again, as once a document is created or renamed.
  async function searchAgainAfter(first: SearchOutcome) {
    searchTitles.mockResolvedValueOnce(first);
    const view = await show();
    await view.search('drakon');
    let answer: (outcome: SearchOutcome) => void = () => undefined;
    searchTitles.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));

    return {
      ...view,
      askAgain: async () => {
        void view.component.searchAgain();
        await view.wait();
      },
      create: () => present(view.button('Créer « drakon »'), 'button « Créer »'),
      title: () => present(view.zone()?.querySelector('h2'), 'title of the zone'),
      link: (name: string) =>
        present(
          [...view.page.querySelectorAll('li a')].find((link) => textOf(link) === name) as HTMLElement | undefined,
          `result « ${name} »`,
        ),
      answer: async (outcome: SearchOutcome) => {
        answer(outcome);
        await view.wait();
      },
    };
  }

  it('keeps the focus on what held it in the zone while it searches again, and after', async () => {
    const { link, askAgain, answer } = await searchAgainAfter(found([aria]));
    const result = link('Aria');
    result.focus();

    await askAgain();
    expect(document.activeElement).toBe(result);
    await answer(found([{ ...aria, title: 'Aria la Grise' }]));

    expect(document.activeElement).toBe(result);
  });

  it('keeps the focus on a result that the new answer only moves', async () => {
    const { link, askAgain, answer, titles } = await searchAgainAfter(found([aria, brom]));
    const result = link('Brom');
    result.focus();

    await askAgain();
    await answer(found([brom, aria]));

    expect(titles()).toEqual(['Brom', 'Aria']);
    expect(document.activeElement).toBe(result);
  });

  it('gives the focus to the title of the zone once what held it has left with the old answer', async () => {
    const { create, title, askAgain, answer, titles } = await searchAgainAfter(found([]));
    create().focus();

    await askAgain();
    expect(document.activeElement).toBe(create());
    await answer(found([aria]));

    expect(titles()).toEqual(['Aria']);
    expect(document.activeElement).toBe(title());
  });

  it('gives the focus to the title of the zone when it comes back there before the new answer, and leaves with the old', async () => {
    const { create, title, askAgain, answer } = await searchAgainAfter(found([]));
    await askAgain();
    create().focus();

    await answer(found([aria]));

    expect(document.activeElement).toBe(title());
  });

  it('gives the focus to the title of the zone when what held it leaves as the search is sent again', async () => {
    const { button, title, askAgain } = await searchAgainAfter({ status: 'failed' });
    present(button('Réessayer'), 'button « Réessayer »').focus();

    await askAgain();

    expect(document.activeElement).toBe(title());
  });

  it('leaves the focus where it has gone out of the zone before what was asked is rendered', async () => {
    const view = await searchAgainAfter(found([aria]));
    view.link('Aria').focus();

    void view.component.searchAgain();
    view.bar().focus();
    await view.wait();

    expect(document.activeElement).toBe(view.bar());
  });

  it('gives the zone no focus lost outside it, by what left as the search was sent again', async () => {
    const view = await searchAgainAfter(found([aria]));
    const outside = document.createElement('button');
    document.body.append(outside);
    outside.focus();

    void view.component.searchAgain();
    outside.remove();
    await view.wait();

    expect(document.activeElement).toBe(document.body);
  });

  it('leaves the focus where it is outside the zone while it searches again', async () => {
    const { bar, askAgain, answer } = await searchAgainAfter(found([]));
    bar().focus();

    await askAgain();
    await answer(found([aria]));

    expect(document.activeElement).toBe(bar());
  });
});
