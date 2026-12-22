import { InjectionToken } from '@angular/core';
import type { Space, SpaceDraft, SpaceSummary } from '../models/space.model';

export type CreateSpaceOutcome =
  | { readonly status: 'created'; readonly spaceId: string }
  | { readonly status: 'unavailable' };

export type ReadSpaceOutcome =
  | { readonly status: 'found'; readonly space: Space }
  | { readonly status: 'notFound' }
  | { readonly status: 'unavailable' };

export type ListSpacesOutcome =
  | { readonly status: 'listed'; readonly spaces: SpaceSummary[] }
  | { readonly status: 'unavailable' };

export interface SpacesPort {
  create(draft: SpaceDraft, idempotencyKey: string): Promise<CreateSpaceOutcome>;
  read(spaceId: string): Promise<ReadSpaceOutcome>;
  list(): Promise<ListSpacesOutcome>;
}

export const SPACES_PORT = new InjectionToken<SpacesPort>('SpacesPort');
