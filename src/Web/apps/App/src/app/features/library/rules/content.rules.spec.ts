import examples from '../../../../testing/document-contents.json';
import type { ContentNode, DocumentContent } from '../models/document.model';
import { blocksOf, isKnownContent, isSameContent, pageOf } from './content.rules';

function textContent(content: unknown): DocumentContent {
  return { format: 1, blocks: [{ type: 'TEXT', content: content as readonly ContentNode[] }] };
}

const emptyPage: readonly ContentNode[] = [{ type: 'paragraph' }];

const written: readonly ContentNode[] = [
  { type: 'heading', attrs: { level: 1 }, content: [{ type: 'text', text: 'Aria' }] },
  { type: 'paragraph', content: [{ type: 'text', text: 'Elfe', marks: [{ type: 'bold' }] }] },
  { type: 'bulletList', content: [{ type: 'listItem', content: [{ type: 'paragraph' }] }] },
];

describe('blocksOf and pageOf', () => {
  it('keeps all the text of a page in one TEXT block, and gives the page back', () => {
    const blocks = blocksOf(written);

    expect(blocks).toEqual([{ type: 'TEXT', content: written }]);
    expect(pageOf(blocks)).toEqual(written);
  });

  it('gives no block for a page that holds nothing but an empty paragraph', () => {
    expect(blocksOf(emptyPage)).toEqual([]);
  });

  it('opens a document without blocks as a page ready to be written', () => {
    expect(pageOf([])).toEqual(emptyPage);
  });

  it('gives no block for a page emptied of what it held, its paragraph left with an empty content', () => {
    expect(blocksOf([{ type: 'paragraph', content: [] }])).toEqual([]);
  });

  it.each<[string, readonly ContentNode[]]>([
    ['two empty paragraphs', [{ type: 'paragraph' }, { type: 'paragraph' }]],
    ['an empty heading', [{ type: 'heading', attrs: { level: 1 } }]],
    ['a paragraph with text', [{ type: 'paragraph', content: [{ type: 'text', text: 'a' }] }]],
  ])('keeps a page that holds %s', (_name, page) => {
    expect(blocksOf(page)).toEqual([{ type: 'TEXT', content: page }]);
  });

  it('puts the text of several blocks on one page, in their order', () => {
    const first: readonly ContentNode[] = [{ type: 'paragraph', content: [{ type: 'text', text: 'a' }] }];
    const second: readonly ContentNode[] = [{ type: 'paragraph', content: [{ type: 'text', text: 'b' }] }];

    expect(pageOf([...blocksOf(first), ...blocksOf(second)])).toEqual([...first, ...second]);
  });
});

describe('isKnownContent', () => {
  it('reads examples of both kinds from the file the server reads too', () => {
    expect(examples.accepted.length).toBeGreaterThan(0);
    expect(examples.refused.length).toBeGreaterThan(0);
  });

  it.each(examples.accepted)('knows $name', ({ content }) => {
    expect(isKnownContent(textContent(content))).toBe(true);
  });

  it.each(examples.refused)('does not know $name', ({ content }) => {
    expect(isKnownContent(textContent(content))).toBe(false);
  });

  it('knows a document without blocks', () => {
    expect(isKnownContent({ format: 1, blocks: [] })).toBe(true);
  });

  it.each<[string, DocumentContent]>([
    ['another format', { format: 2, blocks: [] }],
    ['another type of block', { format: 1, blocks: [{ type: 'IMAGE', content: emptyPage }] }],
    [
      'an unknown node after a known block',
      { format: 1, blocks: [{ type: 'TEXT', content: emptyPage }, { type: 'TEXT', content: [{ type: 'taskList' }] }] },
    ],
    ['an unknown mark', textContent([{ type: 'paragraph', content: [{ type: 'text', text: 'a', marks: [{ type: 'link' }] }] }])],
    ['an unknown attribute', textContent([{ type: 'paragraph', attrs: { textAlign: 'left' } }])],
  ])('does not know %s', (_name, content) => {
    expect(isKnownContent(content)).toBe(false);
  });
});

describe('isSameContent', () => {
  const content = textContent([
    { type: 'heading', attrs: { level: 1 }, content: [{ type: 'text', text: 'a', marks: [{ type: 'bold' }] }] },
  ]);

  it('holds two contents equal whatever the order of their keys', () => {
    const reordered = JSON.parse(
      '{"blocks":[{"content":[{"content":[{"marks":[{"type":"bold"}],"text":"a","type":"text"}],' +
        '"attrs":{"level":1},"type":"heading"}],"type":"TEXT"}],"format":1}',
    ) as DocumentContent;

    expect(isSameContent(content, reordered)).toBe(true);
  });

  it.each<[string, DocumentContent, DocumentContent]>([
    ['another format', content, { ...content, format: 2 }],
    ['another text', textContent([{ type: 'text', text: 'a' }]), textContent([{ type: 'text', text: 'b' }])],
    ['one key more', textContent([{ type: 'paragraph' }]), textContent([{ type: 'paragraph', content: [] }])],
    ['one key less', textContent([{ type: 'paragraph', content: [] }]), textContent([{ type: 'paragraph' }])],
    [
      'the same nodes in another order',
      textContent([{ type: 'paragraph' }, { type: 'heading' }]),
      textContent([{ type: 'heading' }, { type: 'paragraph' }]),
    ],
    ['one node more', textContent([{ type: 'paragraph' }]), textContent([{ type: 'paragraph' }, { type: 'paragraph' }])],
    ['a list where the other holds an object', textContent([]), textContent({})],
  ])('tells apart two contents with %s', (_name, one, other) => {
    expect(isSameContent(one, other)).toBe(false);
  });
});
