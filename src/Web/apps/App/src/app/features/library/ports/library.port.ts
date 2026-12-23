import { InjectionToken } from '@angular/core';
import type { DocumentSummary } from '../models/document.model';
import type { Folder } from '../models/folder.model';

export type ListFoldersOutcome =
  | { readonly status: 'found'; readonly folders: readonly Folder[] }
  | { readonly status: 'notReady' }
  | { readonly status: 'unavailable' };

export type ListDocumentsOutcome =
  | {
      readonly status: 'found';
      readonly documents: readonly DocumentSummary[];
      readonly page: number;
      readonly totalPages: number;
      readonly totalCount: number;
    }
  | { readonly status: 'notFound' }
  | { readonly status: 'unavailable' };

export interface LibraryPort {
  listFolders(spaceId: string): Promise<ListFoldersOutcome>;
  listDocuments(spaceId: string, folderId: string, page: number): Promise<ListDocumentsOutcome>;
}

export const LIBRARY_PORT = new InjectionToken<LibraryPort>('LibraryPort');
