import type { Folder } from '../models/folder.model';
import { visibleFolders } from './folder.rules';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false };
const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false };
const unsorted: Folder = { id: 'unsorted', name: 'Non classés', isUnsorted: true };

describe('visibleFolders', () => {
  it('hides the unsorted folder as soon as another folder exists, keeping the others in order', () => {
    expect(visibleFolders([characters, notes, unsorted])).toEqual([characters, notes]);
  });

  it('shows the unsorted folder when it is the only one', () => {
    expect(visibleFolders([unsorted])).toEqual([unsorted]);
  });
});
