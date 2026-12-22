import type { ApiClient } from '@haversack/api-client';
import type { LibraryPort, ListFoldersOutcome } from '../ports/library.port';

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
      : { status: 'found', folders: folders.map(({ id, name, isUnsorted }) => ({ id, name, isUnsorted })) };
  }
}
