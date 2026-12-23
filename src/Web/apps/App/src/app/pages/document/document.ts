import { afterRenderEffect, Component, computed, effect, ElementRef, inject, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { NewDocument } from '../../features/library/components/new-document/new-document';
import type { CreatedDocument } from '../../features/library/models/document.model';
import { documentAddress } from '../../features/library/rules/document.rules';
import { folderAddress } from '../../features/library/rules/folder.rules';
import { pageParams } from '../../features/library/rules/page.rules';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { TitleSearch } from '../../features/search/components/title-search/title-search';
import { SearchStore } from '../../features/search/stores/search.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

const titleBeforeReading = $localize`Haversack`;

@Component({
  imports: [Button, Frame, Loading, Message, NewDocument, RouterLink, TitleSearch],
  providers: [FoldersStore, NewDocumentStore, OpenDocumentStore, SearchStore],
  selector: 'app-document-view',
  styleUrl: './document.css',
  templateUrl: './document.html',
})
export class DocumentView {
  protected readonly store = inject(OpenDocumentStore);
  protected readonly unavailableMessage = unavailableMessage;
  protected readonly documentLink = documentAddress;
  protected readonly newDocument = inject(NewDocumentStore);
  private readonly search = inject(SearchStore);
  private readonly folders = inject(FoldersStore);
  private readonly titleSearch = viewChild.required(TitleSearch);
  private readonly router = inject(Router);
  private readonly params = toSignal(inject(ActivatedRoute).params, { requireSync: true });
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  protected readonly spaceId = computed(() => this.params()['spaceId'] as string);
  private readonly documentId = computed(() => this.params()['documentId'] as string);
  protected readonly searchedSpaceId = computed(() => (this.store.document() === null ? null : this.spaceId()));
  /** Null until the folders are read, which the first search asks for. */
  protected readonly folder = computed(() => {
    const folderId = this.store.document()?.folderId;
    return this.folders.entities().find(({ id }) => id === folderId) ?? null;
  });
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

    // Not with the document: most readings search nothing.
    effect(() => {
      const spaceId = this.spaceId();
      // The count and not the text: a failed search sent again keeps its text, and gives a failed reading another try too.
      const sentCount = this.search.sentCount();

      untracked(() => {
        const status = this.folders.status();
        const hasFailed = status === 'unavailable' || status === 'notReady';

        if (sentCount > 0 && (this.folders.spaceId() !== spaceId || hasFailed)) {
          void this.folders.load(spaceId);
        }
      });
    });

    // Once rendered, so that a screen reader reads the title of the document with the focus it takes.
    afterRenderEffect(() => {
      if (this.store.document() !== null) {
        this.focusTitle();
      }
    });
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    void this.store.open(this.spaceId(), this.documentId());
  }

  protected focusIfOpen(documentId: string): void {
    // Its address does not change, and the result chosen leaves with the zone: nothing else would move the focus.
    if (documentId === this.documentId()) {
      this.focusTitle();
    }
  }

  protected showCreated({ documentId, isAwaited }: CreatedDocument): void {
    if (isAwaited) {
      void this.router.navigate(documentAddress(this.spaceId(), documentId));
      return;
    }

    void this.titleSearch().searchAgain();
  }

  protected openFolders(): void {
    const folderId = this.store.document()?.folderId;

    if (folderId !== undefined) {
      void this.router.navigate(folderAddress(this.spaceId(), folderId), { state: { focusFolders: true } });
    }
  }

  private focusTitle(): void {
    this.title().nativeElement.focus();
  }
}
