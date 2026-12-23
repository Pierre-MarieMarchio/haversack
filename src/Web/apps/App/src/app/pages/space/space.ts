import { afterRenderEffect, Component, computed, effect, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink, RouterOutlet } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { FolderList } from '../../features/library/components/folder-list/folder-list';
import { NewDocument } from '../../features/library/components/new-document/new-document';
import type { CreatedDocument } from '../../features/library/models/document.model';
import { documentAddress } from '../../features/library/rules/document.rules';
import { folderAddress, visibleFolders } from '../../features/library/rules/folder.rules';
import { DocumentsStore } from '../../features/library/stores/documents.store';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';
import { TitleSearch } from '../../features/search/components/title-search/title-search';
import { SearchStore } from '../../features/search/stores/search.store';
import { OpenSpaceStore } from '../../features/spaces/stores/open-space.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Button, FolderList, Frame, Loading, Message, NewDocument, RouterLink, RouterOutlet, TitleSearch],
  providers: [DocumentsStore, FoldersStore, NewDocumentStore, SearchStore],
  selector: 'app-space-view',
  styleUrl: './space.css',
  templateUrl: './space.html',
})
export class SpaceView {
  protected readonly store = inject(OpenSpaceStore);
  protected readonly unavailableMessage = unavailableMessage;
  protected readonly folderLink = folderAddress;
  protected readonly documentLink = documentAddress;
  protected readonly newDocument = inject(NewDocumentStore);
  private readonly folderList = viewChild(FolderList);
  private readonly titleSearch = viewChild(TitleSearch);
  private readonly folders = inject(FoldersStore);
  private readonly documents = inject(DocumentsStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  /** The folder the address names, once the folders of its space are read. */
  protected readonly openFolder = computed(() => {
    // Neither snapshot read below is a signal: this one changes with each address reached.
    this.router.lastSuccessfulNavigation();
    const folderId = this.route.firstChild?.snapshot.params['folderId'] as string | undefined;

    return this.folders.spaceId() === this.spaceId()
      ? (this.folders.entities().find(({ id }) => id === folderId) ?? null)
      : null;
  });

  constructor() {
    this.focusFoldersIfAsked();

    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe(() => {
      this.open();
    });

    effect(() => {
      // A redirect would cancel the navigation under way. Once it has ended, this runs again.
      if (this.router.currentNavigation() === null && this.route.firstChild === null) {
        this.openFirstFolder();
      }
    });
  }

  protected open(): void {
    void this.store.open(this.spaceId());
  }

  protected focusFolders(): void {
    this.folderList()?.focusTitle();
  }

  protected showCreated(spaceId: string, { documentId, folderId, isAwaited }: CreatedDocument): void {
    const isFolderOpen = folderId === this.openFolder()?.id;

    if (isAwaited && isFolderOpen) {
      void this.router.navigate(['documents', documentId], { relativeTo: this.route });
      return;
    }

    if (isFolderOpen) {
      void this.documents.load(spaceId, folderId, this.documents.page());
    }

    void this.folders.refresh();
    void this.titleSearch()?.searchAgain();
  }

  /** The screen of a document asks for it through the state of the navigation that leads here. */
  private focusFoldersIfAsked(): void {
    const navigation = this.router.currentNavigation();
    // A step back or forward, or a reload, restores the state of an entry whose request was already answered. A reload
    // is the first navigation of the app, and passes for an imperative one.
    const isNewRequest = navigation?.trigger === 'imperative' && navigation.previousNavigation !== null;
    let isAsked = isNewRequest && navigation.extras.state?.['focusFolders'] === true;

    // The list of the folders is there only once the space is read.
    afterRenderEffect(() => {
      if (isAsked && this.folderList() !== undefined) {
        isAsked = false;
        this.focusFolders();
      }
    });
  }

  private openFirstFolder(): void {
    const spaceId = this.spaceId();
    const first = visibleFolders(this.folders.entities()).at(0);

    // The folders of the space just left stay in the store until those of this one are asked for.
    if (first !== undefined && this.folders.spaceId() === spaceId) {
      void this.router.navigate(folderAddress(spaceId, first.id), { replaceUrl: true });
    }
  }

  private spaceId(): string {
    return this.route.snapshot.params['spaceId'] as string;
  }
}
