import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Badge, Button, Card, EmptyState, Loading, Message } from '@haversack/ui';
import { SpaceListStore } from '../../features/spaces/stores/space-list.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Badge, Button, Card, EmptyState, Frame, Loading, Message, RouterLink],
  providers: [SpaceListStore],
  selector: 'app-home',
  styleUrl: './home.css',
  templateUrl: './home.html',
})
export class Home {
  protected readonly store = inject(SpaceListStore);
  protected readonly unavailableMessage = unavailableMessage;

  constructor() {
    this.load();
  }

  protected load(): void {
    void this.store.load();
  }
}
