import { Component, computed, DestroyRef, inject, input, linkedSignal, output, signal } from '@angular/core';
import { Button, Loading, Message } from '@haversack/ui';
import { PageReload } from '../../../../core/browser/services/page-reload';
import { DocumentEditor } from '../../../../features/library/components/document-editor/document-editor';
import { DocumentReader } from '../../../../features/library/components/document-reader/document-reader';
import type { LibraryDocument } from '../../../../features/library/models/document.model';
import { isKnownContent } from '../../../../features/library/rules/content.rules';
import { DocumentWritingStore, type WritingStatus } from '../../../../features/library/stores/document-writing.store';
import { OpenDocumentStore } from '../../../../features/library/stores/open-document.store';

@Component({
  imports: [Button, DocumentEditor, DocumentReader, Loading, Message],
  providers: [DocumentWritingStore],
  selector: 'app-document-writing',
  styleUrl: './document-writing.css',
  templateUrl: './document-writing.html',
  host: { '(document:visibilitychange)': 'saveIfHidden()' },
})
export class DocumentWriting {
  /** The same document for the life of the component, since its store is made for it. */
  readonly document = input.required<LibraryDocument>();
  readonly emptyEditorReady = output<DocumentEditor>();

  protected readonly writing = inject(DocumentWritingStore);
  private readonly opened = inject(OpenDocumentStore);
  private readonly pageReload = inject(PageReload);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly isKnown = computed(() => isKnownContent(this.document().content));
  protected readonly isEmpty = computed(() => this.document().content.blocks.length === 0);
  /** Kept while the next send is on its way: neither the state nor the message comes and goes at each pause. */
  protected readonly lastAnswer = linkedSignal<WritingStatus, Exclude<WritingStatus, 'saving'>>({
    source: this.writing.status,
    computation: (status, previous) => (status === 'saving' ? (previous?.value ?? 'saved') : status),
  });

  readonly isAllSaved = this.writing.isAllSaved;
  // The title is corrected from outside this component, which holds its store.
  readonly title = this.writing.title;
  readonly titleProblem = this.writing.titleProblem;

  private readonly editor = signal<DocumentEditor | undefined>(undefined);
  readonly isEditorReady = computed(() => this.editor() !== undefined);

  protected announceEditor(editor: DocumentEditor): void {
    this.editor.set(editor);

    if (this.isEmpty()) {
      this.emptyEditorReady.emit(editor);
    }
  }

  writeTitle(title: string): void {
    this.writing.writeTitle(title);
  }

  leaveTitle(): void {
    this.writing.leaveTitle();
  }

  focusText(): void {
    this.editor()?.focus();
  }

  /** Sends what waits, and resolves to whether all that was written is saved. */
  saveNow(): Promise<boolean> {
    return this.writing.flush();
  }

  giveUp(): void {
    this.writing.giveUp();
  }

  // A hidden tab may be closed before the delay ends.
  protected saveIfHidden(): void {
    if (document.visibilityState === 'hidden') {
      void this.writing.flush();
    }
  }

  protected sendAgain(editor: DocumentEditor): void {
    // The button leaves the page with its message, and would take the focus with it.
    editor.focus();
    void this.writing.flush();
  }

  protected reload(): void {
    this.pageReload.reload();
  }

  // Only the page loaded again finds the editor: the failure is kept until then, and a new version of the App renames its file.
  protected async retry(): Promise<void> {
    const isAnswering = await this.opened.isServerAnswering();

    // Once this document is left, loading the page again would lose what is being written in the next one.
    if (isAnswering && !this.destroyRef.destroyed) {
      this.reload();
    }
  }
}
