import { afterNextRender, Component, DestroyRef, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { Editor, type JSONContent } from '@tiptap/core';
import { Placeholder } from '@tiptap/extensions';
import type { EditorState } from '@tiptap/pm/state';
import type { ContentNode, DocumentContent } from '../../models/document.model';
import { blocksOf, pageOf } from '../../rules/content.rules';
import { FormattingBar } from '../formatting-bar/formatting-bar';
import { textSchema } from './text-schema';

const textName = $localize`Texte du document`;
const emptyText = $localize`Écrivez ici. Votre texte s'enregistre tout seul.`;
const gap = 5;

@Component({
  imports: [FormattingBar],
  selector: 'app-document-editor',
  styleUrl: './document-editor.css',
  templateUrl: './document-editor.html',
})
export class DocumentEditor {
  /** Read once, as the editor opens: what is written since lives in the editor alone. */
  readonly content = input.required<DocumentContent>();
  readonly written = output<DocumentContent>();
  readonly ready = output();

  protected readonly page = signal<{ readonly editor: Editor; readonly state: EditorState } | null>(null);
  private readonly text = viewChild.required<ElementRef<HTMLElement>>('text');
  private readonly bar = viewChild<FormattingBar, ElementRef<HTMLElement>>(FormattingBar, { read: ElementRef });

  constructor() {
    afterNextRender(() => {
      this.open();
    });
    inject(DestroyRef).onDestroy(() => this.page()?.editor.destroy());
  }

  focus(): void {
    this.page()?.editor.view.focus();
  }

  private open(): void {
    const { format, blocks } = this.content();
    // The bar stays on screen and would hide the line scrolled to. Read as each scroll happens: it wraps with the width.
    const barHeight = () => this.bar()?.nativeElement.offsetHeight ?? 0;
    const clearOfTheBar = {
      get top() {
        return barHeight() + gap;
      },
      right: gap,
      bottom: gap,
      left: gap,
    };
    const editor = new Editor({
      element: this.text().nativeElement,
      extensions: [...textSchema, Placeholder.configure({ placeholder: emptyText })],
      content: { type: 'doc', content: pageOf(blocks) as JSONContent[] },
      // They would take the asterisks out of a pasted text.
      enablePasteRules: false,
      editorProps: {
        attributes: { 'aria-label': textName, 'aria-multiline': 'true' },
        scrollMargin: clearOfTheBar,
        scrollThreshold: clearOfTheBar,
      },
      onUpdate: () => {
        this.written.emit({ format, blocks: blocksOf(editor.getJSON().content as ContentNode[]) });
      },
      onTransaction: () => {
        this.page.set({ editor, state: editor.state });
      },
    });
    this.page.set({ editor, state: editor.state });
    this.ready.emit();
  }
}
