import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { LIBRARY_PORT, type LibraryPort, type ReadDocumentOutcome } from '../../features/library/ports/library.port';
import { DocumentView } from './document';

@Component({ template: '' })
class Elsewhere {}

const waiting = 'Chargement du document…';
const empty = "Ce document est vide pour l'instant.";
const notFound = "Ce document est introuvable. Il n'existe pas, ou vous n'y avez pas accès.";
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";
const toSpace = ['Retour à la campagne', '/spaces/brumes'];
const toFolder = ['Retour au dossier', '/spaces/brumes/folders/characters'];

function found(id: string, title: string): ReadDocumentOutcome {
  return { status: 'found', document: { id, folderId: 'characters', title, content: { format: 1, blocks: [] } }, version: '"1"' };
}

const aria = found('aria', 'Aria');
const unanswered = new Promise<ReadDocumentOutcome>(() => undefined);

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open(...answers: (ReadDocumentOutcome | Promise<ReadDocumentOutcome>)[]) {
  return openFrom(undefined, ...answers);
}

async function openFrom(state: object | undefined, ...answers: (ReadDocumentOutcome | Promise<ReadDocumentOutcome>)[]) {
  const readDocument = vi.fn<LibraryPort['readDocument']>(() => unanswered);
  for (const answer of answers) {
    readDocument.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: Pick<LibraryPort, 'readDocument'> = { readDocument };
  const session: Pick<SessionPort, 'onSignedOut'> = { onSignedOut: () => () => undefined };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: LIBRARY_PORT, useValue: library },
      provideRouter([
        { path: 'spaces/:spaceId/documents/:documentId', component: DocumentView },
        { path: '**', component: Elsewhere },
      ]),
    ],
  });
  const harness = await RouterTestingHarness.create();
  const settle = () => harness.fixture.whenStable();
  const router = TestBed.inject(Router);
  await router.navigateByUrl('/spaces/brumes/documents/aria', { state: { ...state } });
  await settle();
  const page = () => present(harness.routeNativeElement, 'page');
  const title = () => present(page().querySelector<HTMLElement>('main h1'), 'title');

  return {
    harness,
    readDocument,
    settle,
    page,
    title,
    titles: () =>
      [...page().querySelectorAll('h1')].map((heading) => [
        heading.textContent,
        heading.classList.contains('hidden-from-sight'),
      ]),
    back: () => [...page().querySelectorAll('main a')].map((link) => [link.textContent, link.getAttribute('href')]),
    content: () => [...page().querySelectorAll('main > h1 ~ *')].map((child) => child.textContent.trim()),
    retry: async () => {
      const button = present(page().querySelector('button'), 'button « Réessayer »');
      button.focus();
      button.click();
      await settle();
    },
  };
}

describe('DocumentView', () => {
  it('says that the document is loading, under a title of its own, with a way back to the space', async () => {
    const { readDocument, titles, content, back } = await open(unanswered);

    expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria');
    expect(titles()).toEqual([['Haversack', true]]);
    expect(content()).toEqual([waiting]);
    expect(back()).toEqual([toSpace]);
  });

  it('shows the title of the document, takes the focus there and says that it is empty', async () => {
    const { titles, title, content, back } = await open(aria);

    expect(titles()).toEqual([['Aria', false]]);
    expect(document.activeElement).toBe(title());
    expect(content()).toEqual([empty]);
    expect(back()).toEqual([toFolder]);
  });

  it.each([
    [{ page: 3 }, '/spaces/brumes/folders/characters?page=3'],
    [{ page: 1 }, '/spaces/brumes/folders/characters'],
  ])('goes back to the folder at the page left, here %o', async (state, address) => {
    const { back } = await openFrom(state, aria);

    expect(back()).toEqual([['Retour au dossier', address]]);
  });

  it('says that the document is not found, with nothing to try again', async () => {
    const { page, titles, content, back } = await open({ status: 'notFound' });

    expect(titles()).toEqual([['Haversack', true]]);
    expect(content()).toEqual([notFound]);
    expect(back()).toEqual([toSpace]);
    expect(page().querySelector('button')).toBeNull();
  });

  it('says that the reading failed, and reads the same document on the next try, the focus on the title', async () => {
    const { readDocument, page, title, retry, back, titles } = await open({ status: 'unavailable' }, aria);
    expect(page().querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(page().querySelector('[role="alert"] button')?.textContent).toBe('Réessayer');
    expect(back()).toEqual([toSpace]);
    expect(document.activeElement).not.toBe(title());

    await retry();

    expect(readDocument.mock.calls).toEqual([
      ['brumes', 'aria'],
      ['brumes', 'aria'],
    ]);
    expect(titles()).toEqual([['Aria', false]]);
    expect(document.activeElement).toBe(title());
  });

  it('leaves the focus on the title while the next try is under way, the button gone', async () => {
    const { title, retry } = await open({ status: 'unavailable' }, unanswered);

    await retry();

    expect(document.activeElement).toBe(title());
  });

  it('follows the address from one document to another, without being made again', async () => {
    const { harness, readDocument, title, titles, settle } = await open(aria, found('brom', 'Brom'));
    const first = harness.routeDebugElement?.componentInstance as unknown;
    title().blur();

    await harness.navigateByUrl('/spaces/brumes/documents/brom');
    await settle();

    expect(harness.routeDebugElement?.componentInstance).toBe(first);
    expect(readDocument).toHaveBeenLastCalledWith('brumes', 'brom');
    expect(titles()).toEqual([['Brom', false]]);
    expect(document.activeElement).toBe(title());
  });
});
