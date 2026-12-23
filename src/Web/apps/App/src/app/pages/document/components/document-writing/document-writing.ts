import { Component, computed, DestroyRef, inject, input, linkedSignal, output } from '@angular/core';
import { Button, Loading, Message } from '@haversack/ui';
import { PageReload } from '../../../../core/browser/services/page-reload';
import { DocumentEditor } from '../../../../features/library/components/document-editor/document-editor';
import { DocumentReader } from '../../../../features/library/components/document-reader/document-reader';
import type { LibraryDocument } from '../../../../features/library/models/document.model';
import { isKnownContent } from '../../../../features/library/rules/content.rules';
import { DocumentWritingStore } from '../../../../features/library/stores/document-writing.store';
import { OpenDocumentStore } from '../../../../features/library/stores/open-document.store';

@Component({
  imports: [Button, DocumentEditor, DocumentReader, Loading, Message],
  providers: [DocumentWritingStore],
  selector: 'app-document-writing',
  styleUrl: './document-writing.css',
  templateUrl: './document-writing.html',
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
  protected readonly wasKept = linkedSignal<string, boolean>({
    source: this.writing.status,
    computation: (status, previous) => (status === 'saving' ? (previous?.value ?? true) : status === 'saved'),
  });

  protected announceEditor(editor: DocumentEditor): void {
    if (this.isEmpty()) {
      this.emptyEditorReady.emit(editor);
    }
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
