import { Component, effect, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink, RouterOutlet } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { FolderList } from '../../features/library/components/folder-list/folder-list';
import { visibleFolders } from '../../features/library/rules/folder.rules';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { OpenSpaceStore } from '../../features/spaces/stores/open-space.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Button, FolderList, Frame, Loading, Message, RouterLink, RouterOutlet],
  providers: [FoldersStore],
  selector: 'app-space-view',
  styleUrl: './space.css',
  templateUrl: './space.html',
})
export class SpaceView {
  protected readonly store = inject(OpenSpaceStore);
  protected readonly unavailableMessage = unavailableMessage;
  protected readonly folderLink = folderAddress;
  private readonly folders = inject(FoldersStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  constructor() {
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

function folderAddress(spaceId: string, folderId: string): string[] {
  return ['/spaces', spaceId, 'folders', folderId];
}
