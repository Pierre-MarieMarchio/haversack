import type { Folder } from '../models/folder.model';
import { folderAddress, visibleFolders } from './folder.rules';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 3 };
const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 0 };
const unsorted: Folder = { id: 'unsorted', name: 'Non classés', isUnsorted: true, documentCount: 0 };
const filledUnsorted: Folder = { ...unsorted, documentCount: 1 };

describe('visibleFolders', () => {
  it('hides the empty unsorted folder as soon as another folder exists, keeping the others in order, empty or not', () => {
    expect(visibleFolders([characters, notes, unsorted])).toEqual([characters, notes]);
  });

  it('shows the unsorted folder as soon as it holds a document', () => {
    expect(visibleFolders([characters, notes, filledUnsorted])).toEqual([characters, notes, filledUnsorted]);
  });

  it('shows the unsorted folder when it is the only one, even empty', () => {
    expect(visibleFolders([unsorted])).toEqual([unsorted]);
  });
});

describe('folderAddress', () => {
  it('names the folder under its space', () => {
    expect(folderAddress('brumes', 'notes')).toEqual(['/spaces', 'brumes', 'folders', 'notes']);
  });
});
