import { InjectionToken } from '@angular/core';
import type { Folder } from '../models/folder.model';

export type ListFoldersOutcome =
  | { readonly status: 'found'; readonly folders: readonly Folder[] }
  | { readonly status: 'notReady' }
  | { readonly status: 'unavailable' };

export interface LibraryPort {
  listFolders(spaceId: string): Promise<ListFoldersOutcome>;
}

export const LIBRARY_PORT = new InjectionToken<LibraryPort>('LibraryPort');
