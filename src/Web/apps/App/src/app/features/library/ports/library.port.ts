import { InjectionToken } from '@angular/core';
import type { DocumentSummary, LibraryDocument } from '../models/document.model';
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

export type CreateDocumentOutcome =
  | { readonly status: 'created'; readonly documentId: string }
  | { readonly status: 'limitReached' }
  | { readonly status: 'failed' };

export type ReadDocumentOutcome =
  | { readonly status: 'found'; readonly document: LibraryDocument }
  | { readonly status: 'notFound' }
  | { readonly status: 'unavailable' };

export interface LibraryPort {
  listFolders(spaceId: string): Promise<ListFoldersOutcome>;
  listDocuments(spaceId: string, folderId: string, page: number): Promise<ListDocumentsOutcome>;
  createDocument(spaceId: string, folderId: string, title: string, idempotencyKey: string): Promise<CreateDocumentOutcome>;
  readDocument(spaceId: string, documentId: string): Promise<ReadDocumentOutcome>;
}

export const LIBRARY_PORT = new InjectionToken<LibraryPort>('LibraryPort');
