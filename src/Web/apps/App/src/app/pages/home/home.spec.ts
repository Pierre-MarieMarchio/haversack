import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import type { SpaceSummary } from '../../features/spaces/models/space.model';
import { SPACES_PORT, type ListSpacesOutcome, type SpacesPort } from '../../features/spaces/ports/spaces.port';
import { Home } from './home';

const cendres: SpaceSummary = { id: 'b', name: 'Les Cendres', type: 'ONE_SHOT' };
const brumes: SpaceSummary = { id: 'c', name: 'Les Brumes', type: 'CAMPAIGN' };
const ombres: SpaceSummary = { id: 'a', name: 'Les Ombres', type: 'CAMPAIGN' };
const listed: ListSpacesOutcome = { status: 'listed', spaces: [cendres, brumes, ombres] };
const none: ListSpacesOutcome = { status: 'listed', spaces: [] };
const unavailable: ListSpacesOutcome = { status: 'unavailable' };
const unanswered = new Promise<ListSpacesOutcome>(() => undefined);

const waiting = 'Chargement de vos espaces…';
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open(...answers: (ListSpacesOutcome | Promise<ListSpacesOutcome>)[]) {
  const list = vi.fn<SpacesPort['list']>();
  for (const answer of answers) {
    list.mockReturnValueOnce(Promise.resolve(answer));
  }
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  const spaces: Pick<SpacesPort, 'list'> = { list };
  TestBed.configureTestingModule({
    providers: [{ provide: SESSION_PORT, useValue: session }, { provide: SPACES_PORT, useValue: spaces }, provideRouter([])],
  });
  await TestBed.inject(SessionStore).restore();

  const fixture = TestBed.createComponent(Home);
  await fixture.whenStable();
  const page = fixture.nativeElement as HTMLElement;
  const all = (selector: string) => [...page.querySelectorAll(selector)];

  return {
    list,
    fixture,
    page,
    all,
    content: () => all('main > header > *, main > :not(header)').map((child) => child.textContent.trim()),
    links: () => all('a').map((link) => link.getAttribute('href')),
    cards: () =>
      all('main ul > li[uiCard]').map((card) =>
        [...card.children].map((child) => [child.textContent.trim(), child.getAttribute('href')]),
      ),
    announcement: () => present(page.querySelector('main > div[role="status"]'), 'announcement'),
  };
}

const states = [
  ['while it loads', unanswered],
  ['once loaded', listed],
  ['with no space', none],
  ['when the reading failed', unavailable],
] as const;

describe('Home', () => {
  it.each(states)('shows « Mes espaces » as its title, then « Nouvelle campagne », %s', async (_, answer) => {
    const { all, content } = await open(answer);

    expect(all('h1').map((title) => [title.textContent, title.classList.contains('hidden-from-sight')])).toEqual([
      ['Mes espaces', false],
    ]);
    expect(content().slice(0, 2)).toEqual(['Mes espaces', 'Nouvelle campagne']);
    expect(all('a[href="/spaces/new"]').map((link) => link.textContent)).toEqual(['Nouvelle campagne']);
  });

  it('says that the spaces are loading until the answer comes', async () => {
    const { list, content } = await open(unanswered);

    expect(list).toHaveBeenCalledOnce();
    expect(content()).toEqual(['Mes espaces', 'Nouvelle campagne', '', waiting]);
  });

  it('reads the list again each time it is opened', async () => {
    const { list, fixture } = await open(listed, listed);

    fixture.destroy();
    await TestBed.createComponent(Home).whenStable();

    expect(list).toHaveBeenCalledTimes(2);
  });

  it('shows a card for each space, in the order received, with its name that opens it, then its type', async () => {
    const { page, cards } = await open(listed);

    expect(cards()).toEqual([
      [
        ['Les Cendres', '/spaces/b'],
        ['One-shot', null],
      ],
      [
        ['Les Brumes', '/spaces/c'],
        ['Campagne', null],
      ],
      [
        ['Les Ombres', '/spaces/a'],
        ['Campagne', null],
      ],
    ]);
    expect(page.querySelector('ui-loading')).toBeNull();
  });

  it('says that the cards are a list, even to a screen reader that drops a list without bullets', async () => {
    const { all } = await open(listed);

    expect(all('main ul').map((list) => list.getAttribute('role'))).toEqual(['list']);
  });

  it('says that there is no campaign yet, with no second way to create one', async () => {
    const { page, all, links } = await open(none);

    expect(page.querySelector('ui-empty-state .heading')?.textContent).toBe("Aucune campagne pour l'instant");
    expect(page.querySelector('ui-empty-state .explanation')?.textContent).toBe('Un nom suffit pour en créer une.');
    expect(links()).toEqual(['/profile', '/spaces/new']);
    expect(all('button, ul, ui-loading')).toEqual([]);
  });

  it('says that the reading failed, and reads the list again on « Réessayer »', async () => {
    const { list, fixture, page, cards } = await open(unavailable, listed);

    expect(page.querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(page.querySelector('[role="alert"] button')?.textContent).toBe('Réessayer');

    page.querySelector('button')?.click();
    await fixture.whenStable();

    expect(list).toHaveBeenCalledTimes(2);
    expect(cards()).toHaveLength(3);
    expect(page.querySelector('[role="alert"]')).toBeNull();
  });

  it.each([
    ['the number of spaces, once loaded', listed, 'Espaces chargés : 3'],
    ['zero, with no space', none, 'Espaces chargés : 0'],
    ['nothing, when the reading failed', unavailable, ''],
  ])('announces %s, in an element hidden from sight and there from the start', async (_, outcome, text) => {
    let answer: (outcome: ListSpacesOutcome) => void = () => undefined;
    const held = new Promise<ListSpacesOutcome>((resolve) => (answer = resolve));
    const { fixture, page, announcement } = await open(held);
    const region = announcement();

    expect(region.textContent).toBe('');
    expect(region.classList.contains('hidden-from-sight')).toBe(true);

    answer(outcome);
    await held;
    await fixture.whenStable();

    expect(page.querySelector('ui-loading')).toBeNull();
    expect(announcement()).toBe(region);
    expect(region.textContent).toBe(text);
  });
});
