export interface DocumentSummary {
  readonly id: string;
  readonly title: string;
}

export interface LibraryDocument {
  readonly id: string;
  readonly folderId: string;
  readonly title: string;
}

export interface CreatedDocument {
  readonly documentId: string;
  readonly folderId: string;
  /** False once the window was closed or opened again: nobody waits for this document to open. */
  readonly isAwaited: boolean;
}
