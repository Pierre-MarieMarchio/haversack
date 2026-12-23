import { inputBinding } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { ContentBlock, ContentNode } from '../../models/document.model';
import { DocumentReader } from './document-reader';

const text = (value: string, ...marks: string[]): ContentNode =>
  marks.length === 0 ? { type: 'text', text: value } : { type: 'text', text: value, marks: marks.map((type) => ({ type })) };
const paragraph = (...content: ContentNode[]): ContentNode => ({ type: 'paragraph', content });
const title = (level: number, value: string): ContentNode => ({
  type: 'heading',
  attrs: { level },
  content: [text(value)],
});
const list = (type: string, items: readonly string[], attrs?: Readonly<Record<string, unknown>>): ContentNode => ({
  type,
  ...(attrs && { attrs }),
  content: items.map((value) => ({ type: 'listItem', content: [paragraph(text(value))] })),
});

async function read(...blocks: readonly ContentBlock[]): Promise<HTMLElement> {
  const fixture = TestBed.createComponent(DocumentReader, { bindings: [inputBinding('blocks', () => blocks)] });
  await fixture.whenStable();

  return fixture.nativeElement as HTMLElement;
}

const readText = (...content: ContentNode[]) => read({ type: 'TEXT', content });

/** The elements and their text, without what Angular leaves between them. */
function shown(element: Element): string {
  return [...element.childNodes]
    .map((node) => {
      if (node.nodeType === Node.TEXT_NODE) {
        return node.textContent;
      }

      if (!(node instanceof Element)) {
        return '';
      }

      const tag = node.tagName.toLowerCase();
      const start = node.getAttribute('start');

      return `<${tag}${start === null ? '' : ` start=${start}`}>${shown(node)}</${tag}>`;
    })
    .join('');
}

describe('DocumentReader', () => {
  it('shows paragraphs, and titles under the title of the document, as h2 and h3', async () => {
    const element = await readText(title(1, 'Aria'), title(2, 'Elfe'), paragraph(text('Forêt')), { type: 'paragraph' });

    expect(shown(element)).toBe('<h2>Aria</h2><h3>Elfe</h3><p>Forêt</p><p></p>');
  });

  it('marks its titles as the editor does, so that a copy pasted there keeps their level', async () => {
    const element = await readText(title(1, 'Aria'), title(2, 'Elfe'));

    expect([...element.querySelectorAll('h2, h3')].map((heading) => heading.getAttribute('data-level'))).toEqual(['1', '2']);
  });

  it('shows bulleted and numbered lists, a numbered one from its start', async () => {
    const element = await readText(list('bulletList', ['a', 'b']), list('orderedList', ['c'], { start: 3 }));

    expect(shown(element)).toBe('<ul><li><p>a</p></li><li><p>b</p></li></ul><ol start=3><li><p>c</p></li></ol>');
  });

  it('shows a list in an item', async () => {
    const element = await readText({
      type: 'bulletList',
      content: [{ type: 'listItem', content: [paragraph(text('a')), list('bulletList', ['b'])] }],
    });

    expect(shown(element)).toBe('<ul><li><p>a</p><ul><li><p>b</p></li></ul></li></ul>');
  });

  it('shows bold, italic and both, with no space of its own between two runs', async () => {
    const element = await readText(
      paragraph(text('Al'), text('ph', 'bold'), text('a ', 'italic'), text(' Beta', 'bold', 'italic')),
    );

    expect(shown(element)).toBe('<p>Al<strong>ph</strong><em>a </em><strong><em> Beta</em></strong></p>');
  });

  it('shows the text of all its blocks in their order', async () => {
    const element = await read(
      { type: 'TEXT', content: [paragraph(text('a'))] },
      { type: 'TEXT', content: [paragraph(text('b'))] },
    );

    expect(shown(element)).toBe('<p>a</p><p>b</p>');
  });

  it('shows nothing for a document without blocks', async () => {
    expect(shown(await read())).toBe('');
  });

  it('shows a script written as text, and builds no element from it', async () => {
    const element = await readText(paragraph(text('<script>alert(1)</script><img src=x onerror=alert(1)>')));

    expect(element.textContent).toBe('<script>alert(1)</script><img src=x onerror=alert(1)>');
    expect(element.querySelector('script, img')).toBeNull();
  });

  it.each<[string, ContentNode, string]>([
    ['a node', { type: 'taskList', content: [{ type: 'taskItem', content: [paragraph(text('a'))] }] }, '<div><div><p>a</p></div></div>'],
    ['a node with a text of its own', { type: 'mention', text: 'Aria' }, 'Aria'],
    ['an inline node in a paragraph', paragraph(text('a'), { type: 'mention', content: [text('b')] }), '<p>ab</p>'],
    ['a title of a level it does not have', title(3, 'Aria'), '<div>Aria</div>'],
    ['a mark', paragraph(text('Aria', 'link')), '<p>Aria</p>'],
    ['a mark beside a known one', paragraph(text('Aria', 'link', 'bold')), '<p><strong>Aria</strong></p>'],
  ])('shows the text of %s it does not know', async (_name, node, expected) => {
    expect(shown(await readText(node))).toBe(expected);
  });

  it.each<[string, unknown]>([
    ['a tree of its own', [{ type: 'table', content: [{ type: 'row', content: [paragraph(text('Aria'))] }] }]],
    ['one node, not a list', { type: 'image', text: 'Aria' }],
  ])('shows the text of a block it does not know, with %s', async (_name, content) => {
    const element = await read({ type: 'TABLE', content: content as readonly ContentNode[] });

    expect(element.textContent).toBe('Aria');
  });

  it.each<[string, unknown]>([
    ['nothing', null],
    ['a string', '<p>Aria</p>'],
    ['a list that holds no node', [null, 'Aria']],
  ])('shows nothing of a block whose content is %s', async (_name, content) => {
    const element = await read({ type: 'DIVIDER', content: content as readonly ContentNode[] });

    expect(element.textContent).toBe('');
  });
});
