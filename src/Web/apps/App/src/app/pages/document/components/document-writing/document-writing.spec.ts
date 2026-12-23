import { inputBinding, signal } from '@angular/core';
import { DeferBlockBehavior, DeferBlockState, TestBed } from '@angular/core/testing';
import { fakeTheDelay, rendered } from '../../../../../testing/fake-delay';
import { found, editorIn, textContent, typeInto } from '../../../../../testing/written-page';
import { PageReload } from '../../../../core/browser/services/page-reload';
import type { ContentNode, DocumentContent } from '../../../../features/library/models/document.model';
import {
  LIBRARY_PORT,
  type LibraryPort,
  type ReadDocumentOutcome,
  type SaveContentOutcome,
} from '../../../../features/library/ports/library.port';
import { OpenDocumentStore } from '../../../../features/library/stores/open-document.store';
import { DocumentWriting } from './document-writing';

const paragraph = (text: string): ContentNode => ({
  type: 'paragraph',
  content: [{ type: 'text', text }],
});
const elf = textContent([paragraph('Elfe')]);
const empty: DocumentContent = { format: 1, blocks: [] };

const newer = "Ce document vient d'une version plus récente d'Haversack. Rechargez la page pour le modifier.";
const notLoaded = "L'éditeur n'a pas pu s'ouvrir. Vous pouvez lire le document, ou réessayer.";

function reading(content: DocumentContent): ReadDocumentOutcome {
  return {
    status: 'found',
    document: { id: 'aria', folderId: 'characters', title: 'Aria', content },
    version: '"1"',
  };
}

async function write(content: DocumentContent, deferBlockBehavior = DeferBlockBehavior.Playthrough) {
  const readDocument = vi.fn<LibraryPort['readDocument']>(() => Promise.resolve(reading(content)));
  const saveContent = vi.fn<LibraryPort['saveContent']>(() => Promise.resolve({ status: 'saved', version: '"2"' }));
  const reload = vi.fn<() => void>();
  const port: Pick<LibraryPort, 'readDocument' | 'saveContent'> = { readDocument, saveContent };
  TestBed.configureTestingModule({
    deferBlockBehavior,
    providers: [OpenDocumentStore, { provide: LIBRARY_PORT, useValue: port }, { provide: PageReload, useValue: { reload } }],
  });
  const opened = TestBed.inject(OpenDocumentStore);
  await opened.open('brumes', 'aria');
  const held = signal(opened.document());
  const fixture = TestBed.createComponent(DocumentWriting, {
    bindings: [inputBinding('document', held)],
  });
  await fixture.whenStable();
  fakeTheDelay();
  const element = fixture.nativeElement as HTMLElement;

  const settle = () => rendered(fixture);
  const button = (name: string) =>
    found(
      [...element.querySelectorAll('button')].find((candidate) => candidate.textContent.trim() === name),
      `button « ${name} »`,
    );

  return {
    fixture,
    element,
    readDocument,
    saveContent,
    reload,
    settle,
    button,
    click: async (name: string) => {
      button(name).click();
      await settle();
    },
    render: async (state: DeferBlockState) => {
      const [block] = await fixture.getDeferBlocks();
      await block.render(state);
      await settle();
    },
    type: async (text: string) => {
      typeInto(editorIn(element).editor, text);
      await settle();
    },
    elapse: async (milliseconds: number) => {
      await vi.advanceTimersByTimeAsync(milliseconds);
      await settle();
    },
    editor: () => element.querySelector('app-document-editor'),
    reader: () => element.querySelector('app-document-reader')?.textContent.trim(),
    message: () => element.querySelector('ui-message span')?.textContent,
    loading: () => element.querySelector('ui-loading')?.textContent,
    announced: () => element.querySelector('.writing-state [role="status"]')?.textContent.trim(),
    shown: () =>
      [...element.querySelectorAll('.writing-state > :not(.hidden-from-sight)')].map((part) => part.textContent.trim()),
  };
}

describe('DocumentWriting', () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  describe('with a content the App knows', () => {
    it('opens it in the editor, and sends what is typed two seconds later under the version read', async () => {
      const { element, saveContent, type, elapse, reader } = await write(elf);

      expect(editorIn(element).page.textContent).toBe('Elfe');
      expect(reader()).toBeUndefined();

      await type('s ');
      await elapse(1900);
      expect(saveContent).not.toHaveBeenCalled();
      await elapse(100);

      expect(saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textContent([paragraph('s Elfe')]), '"1"');
    });

    it('shows whether it is saved, and announces only that it is or is not, not each pause', async () => {
      const { element, saveContent, type, elapse, shown, announced } = await write(elf);
      const region = element.querySelector('.writing-state [role="status"]');
      const seen = () => [shown(), announced()];

      expect(seen()).toEqual([['Enregistré'], 'Enregistré']);
      await type('a');
      expect(seen()).toEqual([['Enregistrement…'], 'Enregistré']);
      await elapse(2000);
      expect(seen()).toEqual([['Enregistré'], 'Enregistré']);

      saveContent.mockResolvedValueOnce({ status: 'failed' });
      await type('b');
      await elapse(2000);
      expect(seen()).toEqual([['Non enregistré'], 'Non enregistré']);
      await type('c');
      expect(seen()).toEqual([['Enregistrement…'], 'Non enregistré']);
      await elapse(2000);
      expect(seen()).toEqual([['Enregistré'], 'Enregistré']);
      expect(element.querySelector('.writing-state [role="status"]')).toBe(region);
    });

    it.each(['tooLarge', 'conflict', 'refused'] as const)('says it is not saved after %s', async (status) => {
      const { saveContent, readDocument, type, elapse, shown } = await write(elf);
      const answer: SaveContentOutcome = { status };
      saveContent.mockResolvedValue(answer);
      readDocument.mockResolvedValue(reading(textContent([paragraph('changed elsewhere')])));

      await type('a');
      await elapse(2000);

      expect(shown()).toEqual(['Non enregistré']);
    });
  });

  describe('while the editor is on its way', () => {
    it('reads a document that has text', async () => {
      const { editor, reader, loading } = await write(elf, DeferBlockBehavior.Manual);

      expect(reader()).toBe('Elfe');
      expect(editor()).toBeNull();
      expect(loading()).toBeUndefined();
    });

    it('says that an empty document is loading', async () => {
      const { editor, reader, loading } = await write(empty, DeferBlockBehavior.Manual);

      expect(loading()).toBe('Chargement du document…');
      expect(editor()).toBeNull();
      expect(reader()).toBeUndefined();
    });
  });

  describe('with a content newer than the App', () => {
    it.each([
      ['a format', { ...elf, format: 2 }],
      ['a type of block', { format: 1, blocks: [...elf.blocks, { type: 'IMAGE', content: [] }] }],
      ['a node in a block of text', textContent([paragraph('Elfe'), { type: 'taskList', content: [paragraph(' et archère')] }])],
    ])('reads %s it does not know, loads no editor and sends nothing', async (_name, content) => {
      const { fixture, saveContent, reload, click, elapse, editor, reader, message, shown } = await write(content);

      expect(message()).toBe(newer);
      expect(reader()).toContain('Elfe');
      expect(editor()).toBeNull();
      expect(await fixture.getDeferBlocks()).toEqual([]);
      expect(shown()).toEqual([]);
      await elapse(2000);
      expect(saveContent).not.toHaveBeenCalled();

      expect(reload).not.toHaveBeenCalled();
      await click('Recharger');
      expect(reload).toHaveBeenCalledOnce();
    });
  });

  describe('when the editor cannot load', () => {
    it('keeps the document to read, under a message with a way to try again', async () => {
      const { element, render, editor, reader, message, shown } = await write(elf, DeferBlockBehavior.Manual);

      await render(DeferBlockState.Error);

      expect(element.querySelector('[role="alert"] span')?.textContent).toBe(notLoaded);
      expect(message()).toBe(notLoaded);
      expect(reader()).toBe('Elfe');
      expect(editor()).toBeNull();
      expect(shown()).toEqual([]);
    });

    it('loads the page again once the server answers', async () => {
      const { render, click, reload, readDocument } = await write(elf, DeferBlockBehavior.Manual);
      await render(DeferBlockState.Error);
      readDocument.mockClear();

      await click('Réessayer');

      expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria');
      expect(reload).toHaveBeenCalledOnce();
    });

    it('keeps the message and the reading while the server does not answer', async () => {
      const { render, click, reload, readDocument, message, reader } = await write(elf, DeferBlockBehavior.Manual);
      await render(DeferBlockState.Error);
      readDocument.mockResolvedValue({ status: 'unavailable' });

      await click('Réessayer');

      expect(reload).not.toHaveBeenCalled();
      expect(message()).toBe(notLoaded);
      expect(reader()).toBe('Elfe');
    });

    it('loads nothing again once the document is left', async () => {
      const { fixture, render, click, reload, readDocument } = await write(elf, DeferBlockBehavior.Manual);
      await render(DeferBlockState.Error);
      let answer: (outcome: ReadDocumentOutcome) => void = () => undefined;
      readDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      await click('Réessayer');

      fixture.destroy();
      answer(reading(elf));
      await vi.advanceTimersByTimeAsync(0);

      expect(reload).not.toHaveBeenCalled();
    });
  });
});
