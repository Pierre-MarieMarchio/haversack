import { afterRenderEffect, Component, computed, effect, ElementRef, inject, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import type { DocumentEditor } from '../../features/library/components/document-editor/document-editor';
import { pageParams } from '../../features/library/rules/page.rules';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';
import { DocumentWriting } from './components/document-writing/document-writing';

const titleBeforeReading = $localize`Haversack`;

@Component({
  imports: [Button, DocumentWriting, Frame, Loading, Message, RouterLink],
  providers: [OpenDocumentStore],
  selector: 'app-document-view',
  styleUrl: './document.css',
  templateUrl: './document.html',
})
export class DocumentView {
  protected readonly store = inject(OpenDocumentStore);
  protected readonly unavailableMessage = unavailableMessage;
  private readonly router = inject(Router);
  private readonly params = toSignal(inject(ActivatedRoute).params, { requireSync: true });
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  protected readonly spaceId = computed(() => this.params()['spaceId'] as string);
  private readonly documentId = computed(() => this.params()['documentId'] as string);
  private readonly openedId = computed(() => this.store.document()?.id);
  protected readonly heading = computed(() => this.store.document()?.title ?? titleBeforeReading);
  protected readonly folderPage = computed(() =>
    pageParams(Number(this.router.lastSuccessfulNavigation()?.extras.state?.['page'] ?? 1)),
  );

  constructor() {
    effect(() => {
      const spaceId = this.spaceId();
      const documentId = this.documentId();
      untracked(() => void this.store.open(spaceId, documentId));
    });

    // Once rendered, so that a screen reader reads the title of the document with the focus it takes.
    afterRenderEffect(() => {
      if (this.openedId() !== undefined) {
        this.focusTitle();
      }
    });
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    void this.store.open(this.spaceId(), this.documentId());
  }

  protected takeCursor(editor: DocumentEditor): void {
    const focused = document.activeElement;

    // Anywhere else than where the screen left it, the focus is the person's.
    if (focused === this.title().nativeElement || focused === document.body) {
      editor.focus();
    }
  }

  private focusTitle(): void {
    this.title().nativeElement.focus();
  }
}
