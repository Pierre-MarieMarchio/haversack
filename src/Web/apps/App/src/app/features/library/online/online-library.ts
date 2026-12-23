import type { ApiClient } from '@haversack/api-client';
import type { LibraryPort, ListDocumentsOutcome, ListFoldersOutcome } from '../ports/library.port';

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
}
