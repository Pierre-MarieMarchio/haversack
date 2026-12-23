import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { DocumentList } from '../../features/library/components/document-list/document-list';
import { NewDocument } from '../../features/library/components/new-document/new-document';
import type { CreatedDocument } from '../../features/library/models/document.model';
import { pageOfAddress, pageParams } from '../../features/library/rules/page.rules';
import { DocumentsStore } from '../../features/library/stores/documents.store';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';

@Component({
  imports: [DocumentList, NewDocument],
  providers: [DocumentsStore, NewDocumentStore],
  selector: 'app-folder-view',
  template: `
    @if (areFoldersRead()) {
      <app-document-list [spaceId]="spaceId()" [folder]="folder()" [page]="page()" [documentLink]="documentLink">
        @if (folder(); as folder) {
          <app-new-document [spaceId]="spaceId()" [folder]="folder" (created)="showCreated($event)" />
        }
      </app-document-list>
    }
  `,
})
export class FolderView {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly folders = inject(FoldersStore);
  private readonly documents = inject(DocumentsStore);
  private readonly params = toSignal(this.route.params, { requireSync: true });
  private readonly queryParams = toSignal(this.route.queryParamMap, { requireSync: true });

  protected readonly documentLink = documentAddress;
  protected readonly spaceId = computed(() => this.params()['spaceId'] as string);
  private readonly folderId = computed(() => this.params()['folderId'] as string);
  protected readonly page = computed(() => pageOfAddress(this.queryParams().get('page')));
  protected readonly areFoldersRead = computed(
    () => this.folders.status() === 'found' && this.folders.spaceId() === this.spaceId(),
  );
  protected readonly folder = computed(() => this.folders.entities().find(({ id }) => id === this.folderId()) ?? null);

  constructor() {
    effect(() => {
      const isTooFar =
        this.documents.status() === 'beyondLast' &&
        this.documents.folderId() === this.folderId() &&
        this.documents.page() === this.page();

      if (isTooFar) {
        const lastPage = Math.max(this.documents.totalPages(), 1);
        void this.router.navigate([], { relativeTo: this.route, queryParams: pageParams(lastPage), replaceUrl: true });
      }
    });
  }

  protected showCreated({ documentId, folderId, isAwaited }: CreatedDocument): void {
    const isFolderOpen = folderId === this.folderId();

    if (isAwaited && isFolderOpen) {
      void this.router.navigate(documentAddress(this.spaceId(), documentId));
      return;
    }

    if (isFolderOpen) {
      void this.documents.load(this.spaceId(), folderId, this.page());
    }

    void this.folders.refresh();
  }
}

function documentAddress(spaceId: string, documentId: string): string[] {
  return ['/spaces', spaceId, 'documents', documentId];
}
