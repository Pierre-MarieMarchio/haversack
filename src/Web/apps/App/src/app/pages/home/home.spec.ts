import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import type { SpaceSummary } from '../../features/spaces/models/space.model';
import {
  SPACES_PORT,
  type ListSpacesOutcome,
  type ReadSpaceLimitOutcome,
  type SpacesPort,
} from '../../features/spaces/ports/spaces.port';
import { Home } from './home';

const cendres: SpaceSummary = { id: 'b', name: 'Les Cendres', type: 'ONE_SHOT' };
const brumes: SpaceSummary = { id: 'c', name: 'Les Brumes', type: 'CAMPAIGN' };
const ombres: SpaceSummary = { id: 'a', name: 'Les Ombres', type: 'CAMPAIGN' };
const listed: ListSpacesOutcome = { status: 'listed', spaces: [cendres, brumes, ombres] };
const none: ListSpacesOutcome = { status: 'listed', spaces: [] };
const unavailable: ListSpacesOutcome = { status: 'unavailable' };
const unanswered = new Promise<ListSpacesOutcome>(() => undefined);
const limitUnavailable: ReadSpaceLimitOutcome = { status: 'unavailable' };

function read(active: number, limit = 3): ReadSpaceLimitOutcome {
  return { status: 'read', spaceLimit: { active, limit } };
}

function held<T>(): { readonly answer: Promise<T>; give: (outcome: T) => void } {
  let give: (outcome: T) => void = () => undefined;
  const answer = new Promise<T>((resolve) => (give = resolve));
  return { answer, give };
}

@Component({ template: '' })
class NewSpaceScreen {}

const waiting = 'Chargement de vos espaces…';
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function openWithLimits(
  limits: (ReadSpaceLimitOutcome | Promise<ReadSpaceLimitOutcome>)[],
  ...answers: (ListSpacesOutcome | Promise<ListSpacesOutcome>)[]
) {
  const list = vi.fn<SpacesPort['list']>();
  for (const answer of answers) {
    list.mockReturnValueOnce(Promise.resolve(answer));
  }
  const readLimit = vi.fn<SpacesPort['readLimit']>().mockResolvedValue(limitUnavailable);
  for (const limit of limits) {
    readLimit.mockReturnValueOnce(Promise.resolve(limit));
  }
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  const spaces: Pick<SpacesPort, 'list' | 'readLimit'> = { list, readLimit };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      provideRouter([{ path: 'spaces/new', component: NewSpaceScreen }]),
    ],
  });
  await TestBed.inject(SessionStore).restore();

  const fixture = TestBed.createComponent(Home);
  await fixture.whenStable();
  const page = fixture.nativeElement as HTMLElement;
  const all = (selector: string) => [...page.querySelectorAll(selector)];

  return {
    list,
    readLimit,
    fixture,
    page,
    all,
    content: () => all('main > header > *, main > :not(header)').map((child) => child.textContent.trim()),
    links: () => all('a').map((link) => link.getAttribute('href')),
    cards: () =>
      all('main ul > li[uiCard]').map((card) =>
        [...card.children].map((child) => [child.textContent.trim(), child.getAttribute('href')]),
      ),
    announcement: () => present(page.querySelector('main > div.hidden-from-sight[role="status"]'), 'announcement'),
    newSpace: () =>
      present(
        [...page.querySelectorAll<HTMLAnchorElement>('header a')].find((link) => link.textContent === 'Nouvelle campagne'),
        'link to a new space',
      ),
    counter: () =>
      all('main > header > p > span').map((part) => ({
        text: part.textContent.trim(),
        hiddenFromScreenReader: part.getAttribute('aria-hidden') === 'true',
        hiddenFromSight: part.classList.contains('hidden-from-sight'),
      })),
    limitRegion: () => present(page.querySelector('main > header + div[role="status"]'), 'limit region'),
    follow: async (link: HTMLAnchorElement): Promise<void> => {
      link.focus();
      link.click();
      await fixture.whenStable();
    },
  };
}

function open(...answers: (ListSpacesOutcome | Promise<ListSpacesOutcome>)[]) {
  return openWithLimits([], ...answers);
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
    expect(content()).toEqual(['Mes espaces', 'Nouvelle campagne', '', '', waiting]);
  });

  it('reads the list and the limit again each time it is opened', async () => {
    const { list, readLimit, fixture } = await open(listed, listed);

    fixture.destroy();
    await TestBed.createComponent(Home).whenStable();

    expect(list).toHaveBeenCalledTimes(2);
    expect(readLimit).toHaveBeenCalledTimes(2);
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

  it.each([
    [0, 3, '0 / 3', '0 campagne ou one-shot actif sur 3'],
    [1, 3, '1 / 3', '1 campagne ou one-shot actif sur 3'],
    [2, 3, '2 / 3', '2 campagnes ou one-shots actifs sur 3'],
    [3, 3, '3 / 3', '3 campagnes ou one-shots actifs sur 3'],
    [4, 3, '4 / 3', '4 campagnes ou one-shots actifs sur 3'],
    [1, 5, '1 / 5', '1 campagne ou one-shot actif sur 5'],
    [2, 5, '2 / 5', '2 campagnes ou one-shots actifs sur 5'],
  ])('shows %i active spaces out of %i as « %s », read « %s », between the title and the link', async (
    active,
    limit,
    shown,
    spoken,
  ) => {
    const { all, counter } = await openWithLimits([read(active, limit)], listed);

    expect(all('main > header > *').map((child) => child.tagName)).toEqual(['H1', 'P', 'A']);
    expect(counter()).toEqual([
      { text: shown, hiddenFromScreenReader: true, hiddenFromSight: false },
      { text: spoken, hiddenFromScreenReader: false, hiddenFromSight: true },
    ]);
  });

  it('opens the form under the limit, with no message', async () => {
    const { page, newSpace, follow } = await openWithLimits([read(2)], listed);

    await follow(newSpace());

    expect(TestBed.inject(Router).url).toBe('/spaces/new');
    expect(page.querySelector('ui-message')).toBeNull();
  });

  it.each([
    [3, 3],
    [4, 3],
    [5, 5],
  ])('at %i out of %i, says the limit is reached on a click, opens nothing and keeps the focus', async (active, limit) => {
    const { page, newSpace, follow, limitRegion } = await openWithLimits([read(active, limit)], listed);
    const link = newSpace();
    const region = limitRegion();
    expect(region.textContent).toBe('');

    await follow(link);

    expect(TestBed.inject(Router).url).toBe('/');
    expect(link.getAttribute('href')).toBe('/');
    expect(link.hasAttribute('aria-disabled')).toBe(false);
    expect(newSpace()).toBe(link);
    expect(document.activeElement).toBe(link);
    expect(limitRegion()).toBe(region);
    expect([...page.querySelectorAll('ui-message')].map((message) => [message.getAttribute('data-tone'), message.textContent.trim()]))
      .toEqual([
        [
          'info',
          `La limite de ${String(limit)} campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour l'instant.`,
        ],
      ]);
    expect(region.querySelector('ui-message')).not.toBeNull();
  });

  it.each([
    ['under the limit', read(2), '/spaces/new'],
    ['at the limit', read(3), '/'],
    ['unread', limitUnavailable, '/spaces/new'],
  ])('keeps one and the same link, with the focus, once the limit is %s', async (_, outcome, target) => {
    const limit = held<ReadSpaceLimitOutcome>();
    const { fixture, newSpace } = await openWithLimits([limit.answer], listed);
    const link = newSpace();
    link.focus();

    limit.give(outcome);
    await limit.answer;
    await fixture.whenStable();

    expect(newSpace()).toBe(link);
    expect(link.getAttribute('href')).toBe(target);
    expect(document.activeElement).toBe(link);
  });

  it('shows no counter when the limit cannot be read, keeps the list and opens the form', async () => {
    const { page, cards, counter, newSpace, follow } = await openWithLimits([limitUnavailable], listed);

    expect(counter()).toEqual([]);
    expect(page.querySelector('header p')).toBeNull();
    expect(cards()).toHaveLength(3);

    await follow(newSpace());

    expect(TestBed.inject(Router).url).toBe('/spaces/new');
    expect(page.querySelector('ui-message')).toBeNull();
  });

  it('shows the counter when the list cannot be read', async () => {
    const { page, counter } = await openWithLimits([read(2)], unavailable);

    expect(page.querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(counter()[0]?.text).toBe('2 / 3');
  });

  it('shows the counter while the list has not answered', async () => {
    const { counter } = await openWithLimits([read(2)], unanswered);

    expect(counter()[0]?.text).toBe('2 / 3');
  });

  it('reads both the list and the limit again on « Réessayer »', async () => {
    const { list, readLimit, fixture, page, counter, cards } = await openWithLimits(
      [limitUnavailable, read(3)],
      unavailable,
      listed,
    );

    page.querySelector('button')?.click();
    await fixture.whenStable();

    expect(list).toHaveBeenCalledTimes(2);
    expect(readLimit).toHaveBeenCalledTimes(2);
    expect(cards()).toHaveLength(3);
    expect(counter()[0]?.text).toBe('3 / 3');
  });
});
