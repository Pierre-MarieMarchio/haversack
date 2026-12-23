import { Component, DestroyRef, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Message } from '@haversack/ui';
import { SpaceForm } from '../../features/spaces/components/space-form/space-form';
import type { SpaceDraft } from '../../features/spaces/models/space.model';
import { NewSpaceStore } from '../../features/spaces/stores/new-space.store';
import { Frame } from '../../shared/frame/frame';
import { limitReachedMessage } from '../../shared/texts/limit-reached-message';

@Component({
  imports: [Frame, Message, RouterLink, SpaceForm],
  providers: [NewSpaceStore],
  selector: 'app-new-space',
  styleUrl: './new-space.css',
  templateUrl: './new-space.html',
})
export class NewSpace {
  protected readonly store = inject(NewSpaceStore);
  protected readonly limitReachedMessage = limitReachedMessage;
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly create = async (draft: SpaceDraft): Promise<void> => {
    const outcome = await this.store.create(draft);

    if (outcome.status === 'created' && !this.destroyRef.destroyed) {
      await this.router.navigateByUrl(`/spaces/${outcome.spaceId}`, { replaceUrl: true });
    }
  };
}
