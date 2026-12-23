import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Badge, Button, Card, EmptyState, Loading, Message } from '@haversack/ui';
import { LimitReachedMessage } from '../../features/spaces/components/limit-reached-message/limit-reached-message';
import { SpaceLimitStore } from '../../features/spaces/stores/space-limit.store';
import { SpaceListStore } from '../../features/spaces/stores/space-list.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Badge, Button, Card, EmptyState, Frame, LimitReachedMessage, Loading, Message, RouterLink],
  providers: [SpaceLimitStore, SpaceListStore],
  selector: 'app-home',
  styleUrl: './home.css',
  templateUrl: './home.html',
})
export class Home {
  protected readonly store = inject(SpaceListStore);
  protected readonly limitStore = inject(SpaceLimitStore);
  protected readonly creationAsked = signal(false);
  protected readonly unavailableMessage = unavailableMessage;

  constructor() {
    this.load();
  }

  protected load(): void {
    void this.store.load();
    void this.limitStore.load();
  }
}
