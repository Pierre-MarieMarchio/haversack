import type { ContentBlock, ContentNode, DocumentContent } from '../models/document.model';

// As the server has them: Document.CurrentContentFormat, and the limits of TextBlockPolicy.
const knownFormat = 1;
export const maxListLevels = 5;
export const maxListStart = 2_147_483_647;

type Members = Readonly<Record<string, unknown>>;

export function blocksOf(page: readonly ContentNode[]): readonly ContentBlock[] {
  return isEmptyPage(page) ? [] : [{ type: 'TEXT', content: page }];
}

export function pageOf(blocks: readonly ContentBlock[]): readonly ContentNode[] {
  return blocks.length === 0 ? [{ type: 'paragraph' }] : blocks.flatMap((block) => block.content);
}

export function isKnownContent({ format, blocks }: DocumentContent): boolean {
  return (
    format === knownFormat &&
    blocks.every(({ type, content }) => type === 'TEXT' && isFilledArrayOf(content, (node) => isBlockNode(node, 0)))
  );
}

/** By value: the database gives the keys of a content back in an order of its own. */
export function isSameContent(one: DocumentContent, other: DocumentContent): boolean {
  return isSameValue(one, other);
}

function isEmptyPage(page: readonly ContentNode[]): boolean {
  const [first] = page;

  return page.length === 1 && first.type === 'paragraph' && (first.content?.length ?? 0) === 0;
}

function isSameValue(one: unknown, other: unknown): boolean {
  if (one === other) {
    return true;
  }

  if (!isObject(one) || !isObject(other) || Array.isArray(one) !== Array.isArray(other)) {
    return false;
  }

  const keys = Object.keys(one);

  return (
    keys.length === Object.keys(other).length &&
    keys.every((key) => Object.hasOwn(other, key) && isSameValue(one[key], other[key]))
  );
}

function isBlockNode(value: unknown, listLevel: number): boolean {
  const node = membersOf(value);

  switch (node['type']) {
    case 'paragraph':
      return hasOnly(node, 'type', 'content') && holdsText(node);
    case 'heading':
      return hasOnly(node, 'type', 'attrs', 'content') && hasAttribute(node, 'level', 1, 2) && holdsText(node);
    case 'bulletList':
      return hasOnly(node, 'type', 'content') && holdsItems(node, listLevel + 1);
    case 'orderedList':
      return (
        hasOnly(node, 'type', 'attrs', 'content') &&
        hasAttribute(node, 'start', 1, maxListStart) &&
        holdsItems(node, listLevel + 1)
      );
    default:
      return false;
  }
}

function holdsItems(list: Members, listLevel: number): boolean {
  return listLevel <= maxListLevels && isFilledArrayOf(list['content'], (item) => isListItem(item, listLevel));
}

function isListItem(value: unknown, listLevel: number): boolean {
  const node = membersOf(value);
  const content = node['content'];

  return (
    node['type'] === 'listItem' &&
    hasOnly(node, 'type', 'content') &&
    isFilledArrayOf(content, (child) => membersOf(child)['type'] !== 'heading' && isBlockNode(child, listLevel)) &&
    membersOf(content[0])['type'] === 'paragraph'
  );
}

// An empty line has no content at all.
function holdsText(node: Members): boolean {
  return node['content'] === undefined || isArrayOf(node['content'], isText);
}

function isText(value: unknown): boolean {
  const node = membersOf(value);
  const text = node['text'];

  return (
    node['type'] === 'text' &&
    hasOnly(node, 'type', 'text', 'marks') &&
    typeof text === 'string' &&
    text !== '' &&
    (node['marks'] === undefined || areMarks(node['marks']))
  );
}

function areMarks(marks: unknown): boolean {
  const found = new Set<unknown>();

  return isArrayOf(marks, (value) => {
    const mark = membersOf(value);
    const type = mark['type'];
    const isFirst = !found.has(type);
    found.add(type);

    return hasOnly(mark, 'type') && (type === 'bold' || type === 'italic') && isFirst;
  });
}

function hasAttribute(node: Members, name: string, minimum: number, maximum: number): boolean {
  const attributes = membersOf(node['attrs']);
  const value = attributes[name];

  return (
    hasOnly(attributes, name) &&
    typeof value === 'number' &&
    Number.isInteger(value) &&
    value >= minimum &&
    value <= maximum
  );
}

function isArrayOf(value: unknown, isExpected: (item: unknown) => boolean): value is readonly unknown[] {
  return Array.isArray(value) && value.every(isExpected);
}

function isFilledArrayOf(value: unknown, isExpected: (item: unknown) => boolean): value is readonly unknown[] {
  return isArrayOf(value, isExpected) && value.length > 0;
}

function hasOnly(node: Members, ...keys: readonly string[]): boolean {
  return Object.keys(node).every((key) => keys.includes(key));
}

function isObject(value: unknown): value is Members {
  return typeof value === 'object' && value !== null;
}

// Empty, which no rule accepts, for what is not an object.
function membersOf(value: unknown): Members {
  return isObject(value) && !Array.isArray(value) ? value : {};
}
