import { Component, computed, effect, ElementRef, inject, input, untracked, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Card, EmptyState, Loading, Message } from '@haversack/ui';
import { unavailableMessage } from '../../../../shared/texts/unavailable-message';
import type { Folder } from '../../models/folder.model';
import { DocumentsStore } from '../../stores/documents.store';
import { PageLinks } from '../page-links/page-links';

@Component({
  imports: [Button, Card, EmptyState, Loading, Message, PageLinks, RouterLink],
  selector: 'app-document-list',
  styleUrl: './document-list.css',
  templateUrl: './document-list.html',
})
export class DocumentList {
  readonly spaceId = input.required<string>();
  /** Null when the space has no such folder. */
  readonly folder = input.required<Folder | null>();
  readonly page = input.required<number>();
  readonly documentLink = input.required<(spaceId: string, documentId: string) => string[]>();

  protected readonly store = inject(DocumentsStore);
  protected readonly status = computed(() => (this.folder() === null ? 'notFound' : this.store.status()));
  protected readonly unavailableMessage = unavailableMessage;
  private readonly folderId = computed(() => this.folder()?.id);
  private readonly title = viewChild<ElementRef<HTMLElement>>('title');

  constructor() {
    let shown: { readonly folderId: string | undefined; readonly page: number } | undefined;

    effect(() => {
      const spaceId = this.spaceId();
      const folderId = this.folderId();
      const page = this.page();

      untracked(() => {
        if (shown?.folderId === folderId && shown?.page !== page) {
          this.focusTitle();
        }
        shown = { folderId, page };
        this.load(spaceId, folderId, page);
      });
    });
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    this.load(this.spaceId(), this.folderId(), this.page());
  }

  private load(spaceId: string, folderId: string | undefined, page: number): void {
    if (folderId !== undefined) {
      void this.store.load(spaceId, folderId, page);
    }
  }

  private focusTitle(): void {
    this.title()?.nativeElement.focus();
  }
}
