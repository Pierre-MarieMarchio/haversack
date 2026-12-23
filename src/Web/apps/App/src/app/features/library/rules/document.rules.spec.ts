import { documentAddress } from './document.rules';

describe('documentAddress', () => {
  it('names the document under its space', () => {
    expect(documentAddress('brumes', 'aria')).toEqual(['/spaces', 'brumes', 'documents', 'aria']);
  });
});
