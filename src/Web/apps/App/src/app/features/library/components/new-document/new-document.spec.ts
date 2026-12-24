import { inputBinding, outputBinding, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { addModalMethods } from '../../../../../testing/dialog';
import type { CreatedDocument } from '../../models/document.model';
import type { Folder } from '../../models/folder.model';
import { LIBRARY_PORT, type CreateDocumentOutcome, type LibraryPort } from '../../ports/library.port';
import { NewDocumentStore } from '../../stores/new-document.store';
import { NewDocument } from './new-document';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 2 };
const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 };

const created: CreateDocumentOutcome = { status: 'created', documentId: 'a-document' };
const limitReached: CreateDocumentOutcome = { status: 'limitReached' };
const failed: CreateDocumentOutcome = { status: 'failed' };

const titleMissing = 'Donnez un titre à votre document pour continuer.';
const titleTooLong = '500 caractères au plus.';
const limitMessage = "Cette campagne a atteint sa limite de 2 000 documents. Ce document n'a pas été créé.";
const failureMessage = "La création n'a pas abouti. Votre titre est conservé — vous pouvez réessayer.";

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function show(...answers: (CreateDocumentOutcome | Promise<CreateDocumentOutcome>)[]) {
  const createDocument = vi.fn<LibraryPort['createDocument']>(() => Promise.resolve(created));
  for (const answer of answers) {
    createDocument.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: Pick<LibraryPort, 'createDocument'> = { createDocument };
  TestBed.configureTestingModule({ providers: [NewDocumentStore, { provide: LIBRARY_PORT, useValue: library }] });
  const emitted = vi.fn<(document: CreatedDocument) => void>();
  const folder = signal(characters);
  const make = () =>
    TestBed.createComponent(NewDocument, {
      bindings: [inputBinding('spaceId', () => 'brumes'), inputBinding('folder', folder), outputBinding('created', emitted)],
    });
  const fixture = make();
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  const button = (text: string) =>
    present(
      [...element.querySelectorAll('button')].find((candidate) => candidate.textContent.trim() === text),
      `button « ${text} »`,
    );
  const dialog = () => present(element.querySelector('dialog'), 'dialog');
  const title = () => present(dialog().querySelector('input'), 'title field');
  const settle = () => fixture.whenStable();
  // jsdom moves no focus on a click.
  const press = async (text: string) => {
    button(text).focus();
    button(text).click();
    await settle();
  };

  return {
    fixture,
    make,
    element,
    createDocument,
    emitted,
    folder,
    button,
    dialog,
    title,
    settle,
    press,
    open: async (initialTitle?: string) => {
      TestBed.inject(NewDocumentStore).open(initialTitle);
      await settle();
    },
    cancel: () => press('Annuler'),
    submit: () => press('Créer'),
    enter: async (text: string) => {
      title().value = text;
      title().dispatchEvent(new Event('input'));
      await settle();
    },
    error: () => dialog().querySelector('.error')?.textContent,
    message: () => dialog().querySelector('ui-message')?.textContent.trim(),
    keys: () => createDocument.mock.calls.map(([, , , key]) => key),
    held: () => {
      let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
      createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      return async (outcome: CreateDocumentOutcome) => {
        answer(outcome);
        await settle();
      };
    },
  };
}

describe('NewDocument', () => {
  beforeAll(addModalMethods);

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows nothing but its window, closed', async () => {
    const { element, dialog } = await show();

    expect([...element.querySelectorAll('button')].filter((button) => button.closest('dialog') === null)).toHaveLength(0);
    expect(dialog().open).toBe(false);
  });

  it('opens a window that asks for a title, and says in which folder the document goes', async () => {
    const { open, dialog, title, folder, settle } = await show();

    await open();

    expect(dialog().open).toBe(true);
    expect(dialog().querySelector('h2')?.textContent).toBe('Nouveau document');
    expect(dialog().querySelector('p:not(.error)')?.textContent).toBe('Dans le dossier Personnages.');
    expect(dialog().querySelector('label')?.textContent).toBe('Titre');
    expect([...dialog().querySelectorAll('button')].map((button) => button.textContent.trim())).toEqual(['Annuler', 'Créer']);
    expect(title().value).toBe('');
    expect(title().required).toBe(true);
    expect(dialog().querySelector('[placeholder], [maxlength]')).toBeNull();

    folder.set(notes);
    await settle();
    expect(dialog().querySelector('p:not(.error)')?.textContent).toBe('Dans le dossier Notes.');
  });

  it('opens with the title asked for, and empty at the next opening without one', async () => {
    const { open, cancel, submit, dialog, title, createDocument } = await show(failed);

    await open('Aria');

    expect(dialog().open).toBe(true);
    expect(title().value).toBe('Aria');

    await submit();
    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 'Aria', expect.any(String));

    await cancel();
    await open();

    expect(title().value).toBe('');
  });

  it('stays closed when it is made after an opening', async () => {
    const { open, make } = await show();
    await open('Aria');

    const later = make();
    await later.whenStable();

    expect((later.nativeElement as HTMLElement).querySelector('dialog')?.open).toBe(false);
  });

  it('closes its window on « Annuler » by the native closing', async () => {
    const { open, cancel, dialog, createDocument } = await show();
    await open();
    const close = vi.spyOn(HTMLDialogElement.prototype, 'close');

    await cancel();

    expect(dialog().open).toBe(false);
    expect(close).toHaveBeenCalledOnce();
    expect(createDocument).not.toHaveBeenCalled();
  });

  it.each([
    ['no title', ''],
    ['a title of spaces', '   '],
  ])('refuses %s, says so under the field and puts the focus there', async (_case, text) => {
    const { open, enter, submit, error, title, createDocument } = await show();
    await open();
    await enter(text);

    await submit();

    expect(createDocument).not.toHaveBeenCalled();
    expect(error()).toBe(titleMissing);
    expect(document.activeElement).toBe(title());
  });

  it('refuses a title of 501 characters', async () => {
    const { open, enter, submit, error, title, createDocument } = await show();
    await open();
    await enter('a'.repeat(501));

    await submit();

    expect(createDocument).not.toHaveBeenCalled();
    expect(error()).toBe(titleTooLong);
    expect(document.activeElement).toBe(title());
  });

  it('sends a title of 500 characters, trimmed of the spaces around it', async () => {
    const { open, enter, submit, createDocument } = await show();
    await open();
    await enter(`  ${'a'.repeat(500)}  `);

    await submit();

    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 'a'.repeat(500), expect.any(String));
  });

  it('closes its window on success, and says which document is awaited', async () => {
    const { open, enter, submit, dialog, emitted } = await show();
    await open();
    await enter('Aria');

    await submit();

    expect(dialog().open).toBe(false);
    expect(emitted).toHaveBeenCalledExactlyOnceWith({ documentId: 'a-document', folderId: 'characters', isAwaited: true });
  });

  it.each([
    [limitReached, limitMessage],
    [failed, failureMessage],
  ])('keeps the title and says why on $status, then sends it again under the same key', async (refusal, text) => {
    const { open, enter, submit, dialog, title, message, emitted, keys } = await show(refusal);
    await open();
    await enter('Aria');

    await submit();

    expect(message()).toBe(text);
    expect(title().value).toBe('Aria');
    expect(dialog().open).toBe(true);
    expect(emitted).not.toHaveBeenCalled();

    await submit();

    expect(keys()).toHaveLength(2);
    expect(keys()[1]).toBe(keys()[0]);
    expect(emitted).toHaveBeenCalledOnce();
  });

  it('takes another key once the title or the folder changed', async () => {
    const { open, enter, submit, folder, settle, keys } = await show(failed, failed, failed);
    await open();
    await enter('Aria');
    await submit();

    await enter('Brom');
    await submit();
    folder.set(notes);
    await settle();
    await submit();

    expect(new Set(keys()).size).toBe(3);
  });

  it('starts over at each opening: an empty field, no message, another key', async () => {
    const { open, cancel, enter, submit, title, message, error, keys } = await show(failed);
    await open();
    await enter('Aria');
    await submit();

    await cancel();
    await open();

    expect(title().value).toBe('');
    expect(message()).toBeUndefined();
    expect(error()).toBe('');

    await enter('Aria');
    await submit();

    expect(keys()).toHaveLength(2);
    expect(keys()[1]).not.toBe(keys()[0]);
  });

  it('forgets at the next opening what was refused before sending', async () => {
    const { open, cancel, submit, error } = await show();
    await open();
    await submit();

    await cancel();
    await open();

    expect(error()).toBe('');
  });

  it('sends one document for two sends of the same form', async () => {
    const { open, enter, submit, held, createDocument } = await show();
    held();
    await open();
    await enter('Aria');

    await submit();
    await submit();

    expect(createDocument).toHaveBeenCalledOnce();
  });

  it('says that a document created after its window closed is not awaited', async () => {
    const { open, cancel, enter, submit, held, emitted } = await show();
    const answer = held();
    await open();
    await enter('Aria');
    await submit();
    await cancel();

    await answer(created);

    expect(emitted).toHaveBeenCalledExactlyOnceWith({ documentId: 'a-document', folderId: 'characters', isAwaited: false });
  });

  it('keeps the next opening untouched by the success of an earlier one', async () => {
    const { open, cancel, enter, submit, held, dialog, title, message, emitted } = await show();
    const answer = held();
    await open();
    await enter('Aria');
    await submit();
    await cancel();
    await open();
    await enter('Brom');

    await answer(created);

    expect(dialog().open).toBe(true);
    expect(title().value).toBe('Brom');
    expect(message()).toBeUndefined();
    expect(emitted).toHaveBeenCalledExactlyOnceWith({ documentId: 'a-document', folderId: 'characters', isAwaited: false });
  });

  it('sends from the next opening at once, and keeps a late refusal of the earlier one out of it', async () => {
    const { open, cancel, enter, submit, held, message, createDocument, emitted } = await show();
    const answer = held();
    held();
    await open();
    await enter('Aria');
    await submit();
    await cancel();
    await open();
    await enter('Brom');

    await submit();
    await answer(failed);

    expect(createDocument).toHaveBeenCalledTimes(2);
    expect(message()).toBeUndefined();
    expect(emitted).not.toHaveBeenCalled();
  });

  it('says nothing of an answer that comes once it has left the screen', async () => {
    const { fixture, open, enter, submit, held, emitted } = await show();
    const answer = held();
    await open();
    await enter('Aria');
    await submit();

    const warned = vi.spyOn(console, 'warn');

    fixture.destroy();
    await answer(created);

    expect(emitted).not.toHaveBeenCalled();
    // Angular drops an output sent once destroyed, and only warns of it.
    expect(warned).not.toHaveBeenCalled();
  });
});
