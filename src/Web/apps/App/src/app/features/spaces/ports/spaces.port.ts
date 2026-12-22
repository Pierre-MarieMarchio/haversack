import { InjectionToken } from '@angular/core';
import type { Space, SpaceDraft } from '../models/space.model';

export type CreateSpaceOutcome =
  | { readonly status: 'created'; readonly spaceId: string }
  | { readonly status: 'unavailable' };

export type ReadSpaceOutcome =
  | { readonly status: 'found'; readonly space: Space }
  | { readonly status: 'notFound' }
  | { readonly status: 'unavailable' };

export interface SpacesPort {
  create(draft: SpaceDraft, idempotencyKey: string): Promise<CreateSpaceOutcome>;
  read(spaceId: string): Promise<ReadSpaceOutcome>;
}

export const SPACES_PORT = new InjectionToken<SpacesPort>('SpacesPort');
