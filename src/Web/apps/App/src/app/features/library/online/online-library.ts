import { entityTag, isProblemDetails, type ApiClient } from '@haversack/api-client';
import { retryWhileInProgress } from '../../../core/idempotency/online/retry-while-in-progress';
import type { ContentNode, DocumentContent } from '../models/document.model';
import type {
  CreateDocumentOutcome,
  LibraryPort,
  ListDocumentsOutcome,
  ListFoldersOutcome,
  ReadDocumentOutcome,
  SaveContentOutcome,
} from '../ports/library.port';

// The server allows itself five minutes to answer, which a departure would wait out.
const answerLimit = 30_000;

/**
 * Answers `undefined` for a call that failed or that is over the limit, whatever it still waits for: the renewal of the
 * token, before a call is sent again, hears no signal. What is sent after the limit is cut by the signal.
 */
function answeredInTime<T>(call: (signal: AbortSignal) => Promise<T>): Promise<T | undefined> {
  const signal = AbortSignal.timeout(answerLimit);
  const overTheLimit = new Promise<undefined>((resolve) => {
    signal.addEventListener('abort', () => {
      resolve(undefined);
    });
  });

  return Promise.race([call(signal).catch(() => undefined), overTheLimit]);
}

export class OnlineLibrary implements LibraryPort {
  constructor(private readonly api: ApiClient) {}

  async listFolders(spaceId: string): Promise<ListFoldersOutcome> {
    const answer = await this.api
      .GET('/api/v1/spaces/{spaceId}/folders', { params: { path: { spaceId } } })
      .catch(() => undefined);
    const folders = answer?.data?.folders;

    if (folders === undefined) {
      return { status: 'unavailable' };
    }

    return folders.length === 0
      ? { status: 'notReady' }
      : {
          status: 'found',
          folders: folders.map(({ id, name, isUnsorted, documentCount }) => ({
            id,
            name,
            isUnsorted,
            documentCount: Number(documentCount),
          })),
        };
  }

  async listDocuments(spaceId: string, folderId: string, page: number): Promise<ListDocumentsOutcome> {
    const answer = await this.api
      .GET('/api/v1/spaces/{spaceId}/folders/{folderId}/documents', {
        params: { path: { spaceId, folderId }, query: { Page: page } },
      })
      .catch(() => undefined);

    if (answer?.response.status === 404) {
      return { status: 'notFound' };
    }

    const data = answer?.data;

    return data?.items === undefined
      ? { status: 'unavailable' }
      : {
          status: 'found',
          documents: data.items.map(({ id, title }) => ({ id, title })),
          page: Number(data.page),
          totalPages: Number(data.totalPages),
          totalCount: Number(data.totalCount),
        };
  }

  async createDocument(
    spaceId: string,
    folderId: string,
    title: string,
    idempotencyKey: string,
  ): Promise<CreateDocumentOutcome> {
    const answer = await retryWhileInProgress(() =>
      this.api
        .POST('/api/v1/spaces/{spaceId}/documents', {
          params: { path: { spaceId } },
          body: { folderId, title },
          headers: { 'Idempotency-Key': idempotencyKey },
        })
        .catch(() => undefined),
    );
    const documentId = answer?.data?.id;

    if (documentId !== undefined) {
      return { status: 'created', documentId };
    }

    const error = answer?.error;

    return isProblemDetails(error) && error.code === 'document.limitReached'
      ? { status: 'limitReached' }
      : { status: 'failed' };
  }

  async readDocument(
    spaceId: string,
    documentId: string,
    options?: { readonly isAwaited: boolean },
  ): Promise<ReadDocumentOutcome> {
    const read = (signal: AbortSignal | null) =>
      this.api.GET('/api/v1/spaces/{spaceId}/documents/{documentId}', {
        params: { path: { spaceId, documentId } },
        signal,
      });
    const answer = options?.isAwaited ? await answeredInTime(read) : await read(null).catch(() => undefined);
    const data = answer?.data;
    const version = answer === undefined ? undefined : entityTag(answer.response);

    if (data?.id !== undefined && version !== undefined) {
      const content = {
        format: Number(data.contentFormat),
        // The API's schema leaves a content open: isKnownContent says whether it has this shape.
        blocks: data.blocks.map((block) => ({ type: block.type, content: block.content as readonly ContentNode[] })),
      };

      return {
        status: 'found',
        document: { id: data.id, folderId: data.folderId, title: data.title, content },
        version,
      };
    }

    return answer !== undefined && namesNoDocument(answer.response.status, answer.error)
      ? { status: 'notFound' }
      : { status: 'unavailable' };
  }

  async saveContent(
    spaceId: string,
    documentId: string,
    { format, blocks }: DocumentContent,
    version: string,
  ): Promise<SaveContentOutcome> {
    const answer = await answeredInTime((signal) =>
      this.api.PUT('/api/v1/spaces/{spaceId}/documents/{documentId}/content', {
        params: { path: { spaceId, documentId } },
        body: { contentFormat: format, blocks: [...blocks] },
        headers: { 'If-Match': version },
        signal,
      }),
    );
    const newVersion = answer?.response.status === 204 ? entityTag(answer.response) : undefined;

    if (newVersion !== undefined) {
      return { status: 'saved', version: newVersion };
    }

    const status = answer?.response.status;

    switch (status) {
      case 409:
      case 412:
        return { status: 'conflict' };
      case 413:
        return { status: 'tooLarge' };
      case undefined:
        return { status: 'failed' };
      default:
        return { status: status >= 400 && status < 500 ? 'refused' : 'failed' };
    }
  }
}

// The API answers 400, and not 404, to the empty identifier.
function namesNoDocument(status: number, error: unknown): boolean {
  return status === 404 || (status === 400 && isProblemDetails(error) && error.code === 'request.validationFailed');
}
