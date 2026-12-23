import { isProblemDetails, type ApiClient } from '@haversack/api-client';
import { retryWhileInProgress } from '../../../core/idempotency/online/retry-while-in-progress';
import type {
  CreateDocumentOutcome,
  LibraryPort,
  ListDocumentsOutcome,
  ListFoldersOutcome,
  ReadDocumentOutcome,
} from '../ports/library.port';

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

  async readDocument(spaceId: string, documentId: string): Promise<ReadDocumentOutcome> {
    const answer = await this.api
      .GET('/api/v1/spaces/{spaceId}/documents/{documentId}', { params: { path: { spaceId, documentId } } })
      .catch(() => undefined);
    const data = answer?.data;

    if (data?.id !== undefined) {
      return { status: 'found', document: { id: data.id, folderId: data.folderId, title: data.title } };
    }

    return answer !== undefined && namesNoDocument(answer.response.status, answer.error)
      ? { status: 'notFound' }
      : { status: 'unavailable' };
  }
}

// The API answers 400, and not 404, to the empty identifier.
function namesNoDocument(status: number, error: unknown): boolean {
  return status === 404 || (status === 400 && isProblemDetails(error) && error.code === 'request.validationFailed');
}
