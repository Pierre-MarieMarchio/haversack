import { InjectionToken } from '@angular/core';
import type { DocumentContent, DocumentSummary, LibraryDocument } from '../models/document.model';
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
  | { readonly status: 'found'; readonly document: LibraryDocument; readonly version: string }
  | { readonly status: 'notFound' }
  | { readonly status: 'unavailable' };

export type SaveContentOutcome =
  | { readonly status: 'saved'; readonly version: string }
  | { readonly status: 'conflict' }
  | { readonly status: 'tooLarge' }
  /** The server answered that it kept nothing. */
  | { readonly status: 'refused' }
  /** Whether the server kept it is unknown. */
  | { readonly status: 'failed' };

export type SaveTitleOutcome = Exclude<SaveContentOutcome, { readonly status: 'tooLarge' }>;

export interface LibraryPort {
  listFolders(spaceId: string): Promise<ListFoldersOutcome>;
  listDocuments(spaceId: string, folderId: string, page: number): Promise<ListDocumentsOutcome>;
  createDocument(spaceId: string, folderId: string, title: string, idempotencyKey: string): Promise<CreateDocumentOutcome>;
  /** With `givenUp`, a send waits for this reading: it has a time limit and is cut by the signal, like one. */
  readDocument(spaceId: string, documentId: string, givenUp?: AbortSignal): Promise<ReadDocumentOutcome>;
  /** `version` is the one the content was written from: another one stored means a conflict, and nothing changes. */
  saveContent(
    spaceId: string,
    documentId: string,
    content: DocumentContent,
    version: string,
    givenUp: AbortSignal,
  ): Promise<SaveContentOutcome>;
  /** Under the version the title was written from, and cut by the signal, like `saveContent`. */
  saveTitle(
    spaceId: string,
    documentId: string,
    title: string,
    version: string,
    givenUp: AbortSignal,
  ): Promise<SaveTitleOutcome>;
}

export const LIBRARY_PORT = new InjectionToken<LibraryPort>('LibraryPort');
