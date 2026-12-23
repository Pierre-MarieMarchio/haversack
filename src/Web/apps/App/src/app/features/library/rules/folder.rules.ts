import type { Folder } from '../models/folder.model';

export function visibleFolders(folders: readonly Folder[]): readonly Folder[] {
  const shown = folders.filter((folder) => !folder.isUnsorted || folder.documentCount > 0);

  return shown.length === 0 ? folders : shown;
}

export function folderAddress(spaceId: string, folderId: string): string[] {
  return ['/spaces', spaceId, 'folders', folderId];
}
