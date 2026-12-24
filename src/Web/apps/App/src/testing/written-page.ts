import { inputBinding, outputBinding, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Editor } from '@tiptap/core';
import { onTestFinished, vi } from 'vitest';
import { DocumentEditor } from '../app/features/library/components/document-editor/document-editor';
import type { ContentBlock, ContentNode, DocumentContent } from '../app/features/library/models/document.model';

export function found<T>(element: T | null | undefined, what: string): T {
  if (element === null || element === undefined) {
    throw new Error(`No ${what}`);
  }

  return element;
}

export const textContent = (content: readonly ContentNode[]): DocumentContent => ({
  format: 1,
  blocks: [{ type: 'TEXT', content }],
});

interface Modifiers {
  readonly altKey?: boolean;
  readonly ctrlKey?: boolean;
  readonly shiftKey?: boolean;
  readonly keyCode?: number;
}

export function editorIn(element: ParentNode) {
  const page = found(element.querySelector<HTMLElement & { readonly editor: Editor }>('.tiptap'), 'page of text');

  return { page, editor: page.editor };
}

export function typeInto(editor: Editor, text: string): void {
  for (const character of text) {
    const { from, to } = editor.state.selection;
    const insert = () => editor.state.tr.insertText(character, from, to);
    if (!editor.view.someProp('handleTextInput', (handle) => handle(editor.view, from, to, character, insert))) {
      editor.view.dispatch(insert());
    }
  }
}

// As much of the computation of a name as a button of this app needs.
function accessibleName(button: Element): string {
  const label = button.getAttribute('aria-label');
  if (label !== null) {
    return label;
  }

  const read = button.cloneNode(true) as Element;
  read.querySelectorAll('[aria-hidden="true"]').forEach((hidden) => {
    hidden.remove();
  });

  return read.textContent.trim();
}

// jsdom gives a range no box, which the editor asks for to scroll to its cursor once it has the focus.
function stubRangeBoxes(): void {
  Range.prototype.getClientRects = () => [] as unknown as DOMRectList;
  Range.prototype.getBoundingClientRect = () => ({ top: 0, right: 0, bottom: 0, left: 0 }) as DOMRect;
  onTestFinished(() => {
    Reflect.deleteProperty(Range.prototype, 'getClientRects');
    Reflect.deleteProperty(Range.prototype, 'getBoundingClientRect');
  });
}

/** The real editor on a page, with what a writer does to it. */
export async function openPage(blocks: readonly ContentBlock[] = []) {
  stubRangeBoxes();
  const written = vi.fn<(content: DocumentContent) => void>();
  const ready = vi.fn<() => void>();
  const content = signal<DocumentContent>({ format: 1, blocks });
  const fixture = TestBed.createComponent(DocumentEditor, {
    bindings: [inputBinding('content', content), outputBinding('written', written), outputBinding('ready', ready)],
  });
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const { page, editor } = editorIn(element);

  const type = (text: string) => {
    typeInto(editor, text);
  };

  /** False when the editor keeps the key for itself. */
  const press = (key: string, modifiers: Modifiers = {}) =>
    page.dispatchEvent(new KeyboardEvent('keydown', { key, ...modifiers, bubbles: true, cancelable: true }));

  const paste = (data: Readonly<Record<string, string>>) => {
    const event = new Event('paste', { bubbles: true, cancelable: true });
    Object.defineProperty(event, 'clipboardData', { value: { getData: (kind: string) => data[kind] ?? '' } });
    page.dispatchEvent(event);
  };

  const cursorAt = (text: string, offset = text.length) => {
    editor.state.doc.descendants((node, position) => {
      if (node.text === text) {
        editor.commands.setTextSelection(position + offset);
      }
    });
  };

  const button = (name: string) =>
    found(
      [...element.querySelectorAll('button')].find((candidate) => accessibleName(candidate) === name),
      `button « ${name} »`,
    );

  /** As a writer clicks: once the bar shows where the cursor is. */
  const click = async (name: string) => {
    await fixture.whenStable();
    button(name).click();
    await fixture.whenStable();
  };

  const chooseStyle = async (style: 'Texte' | 'Titre 1' | 'Titre 2') => {
    await fixture.whenStable();
    // With the count a mouse gives: without one, the menu takes the focus.
    found(element.querySelector<HTMLElement>('[role="toolbar"] [aria-haspopup="menu"]'), 'style menu').dispatchEvent(
      new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1 }),
    );
    await click(style);
  };

  return {
    fixture,
    element,
    page,
    editor,
    content,
    written,
    ready,
    type,
    press,
    cursorAt,
    pasteHtml: (html: string) => {
      paste({ 'text/html': html });
    },
    pasteText: (text: string) => {
      paste({ 'text/plain': text });
    },
    nodes: () => editor.getJSON().content as unknown as readonly ContentNode[],
    lastWritten: () => written.mock.lastCall?.[0],
    button,
    accessibleName,
    click,
    chooseStyle,
  };
}
