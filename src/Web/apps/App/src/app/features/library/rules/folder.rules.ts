import type { Folder } from '../models/folder.model';

// R-LIB-22 hides the unsorted folder while it is empty. No document exists yet, so it always is (T104 adds the count).
export function visibleFolders(folders: readonly Folder[]): readonly Folder[] {
  const others = folders.filter((folder) => !folder.isUnsorted);

  return others.length === 0 ? folders : others;
}
