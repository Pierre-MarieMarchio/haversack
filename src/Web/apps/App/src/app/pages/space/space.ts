import { Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { FolderList } from '../../features/library/components/folder-list/folder-list';
import { OpenSpaceStore } from '../../features/spaces/stores/open-space.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Button, FolderList, Frame, Loading, Message, RouterLink],
  selector: 'app-space-view',
  styleUrl: './space.css',
  templateUrl: './space.html',
})
export class SpaceView {
  protected readonly store = inject(OpenSpaceStore);
  protected readonly unavailableMessage = unavailableMessage;
  private readonly route = inject(ActivatedRoute);

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe(() => {
      this.open();
    });
  }

  protected open(): void {
    void this.store.open(this.route.snapshot.params['spaceId'] as string);
  }
}
