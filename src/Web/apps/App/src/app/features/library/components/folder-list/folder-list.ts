import { Component, computed, effect, ElementRef, inject, input, untracked, viewChild } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { unavailableMessage } from '../../../../shared/texts/unavailable-message';
import { visibleFolders } from '../../rules/folder.rules';
import { FoldersStore } from '../../stores/folders.store';

@Component({
  imports: [Button, Loading, Message, RouterLink, RouterLinkActive],
  selector: 'app-folder-list',
  styleUrl: './folder-list.css',
  templateUrl: './folder-list.html',
})
export class FolderList {
  readonly spaceId = input.required<string>();
  readonly folderLink = input.required<(spaceId: string, folderId: string) => string[]>();

  protected readonly store = inject(FoldersStore);
  protected readonly folders = computed(() => visibleFolders(this.store.entities()));
  protected readonly unavailableMessage = unavailableMessage;
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  constructor() {
    effect(() => {
      const spaceId = this.spaceId();
      untracked(() => void this.store.load(spaceId));
    });
  }

  focusTitle(): void {
    this.title().nativeElement.focus();
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    void this.store.load(this.spaceId());
  }
}
