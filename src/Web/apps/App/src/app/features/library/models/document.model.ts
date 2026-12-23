export interface DocumentSummary {
  readonly id: string;
  readonly title: string;
}

export interface ContentNode {
  readonly type: string;
  readonly attrs?: Readonly<Record<string, unknown>>;
  readonly content?: readonly ContentNode[];
  readonly marks?: readonly { readonly type: string }[];
  readonly text?: string;
}

export interface ContentBlock {
  readonly type: string;
  readonly content: readonly ContentNode[];
}

export interface DocumentContent {
  readonly format: number;
  readonly blocks: readonly ContentBlock[];
}

export interface LibraryDocument {
  readonly id: string;
  readonly folderId: string;
  readonly title: string;
  readonly content: DocumentContent;
}

export interface CreatedDocument {
  readonly documentId: string;
  readonly folderId: string;
  /** False once the window was closed or opened again: nobody waits for this document to open. */
  readonly isAwaited: boolean;
}
