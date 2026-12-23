import { Extension } from '@tiptap/core';
import { liftListItem } from '@tiptap/pm/schema-list';
import { EditorState, Plugin, TextSelection, type Transaction } from '@tiptap/pm/state';
import { maxListStart } from '../../rules/content.rules';
import { tooDeepItem } from './list-levels';

// U+2028 stands for a line break until the line is split there.
const lineBreak = '\u2028';
// U+0000 and half a surrogate pair: the server refuses the whole document for one of them.
const takenOut = /\0|\p{Cs}|\u2028/gu;

// What a browser lays out as a block, of what a clipboard may hold.
const blocks =
  'address, article, aside, blockquote, body, caption, dd, div, dl, dt, fieldset, figcaption, figure, footer, ' +
  'form, h1, h2, h3, h4, h5, h6, header, hgroup, hr, li, main, nav, ol, p, pre, section, table, tbody, td, ' +
  'tfoot, th, thead, tr, ul';

// Between the tags of these, blanks only lay the source out.
const listsAndTables = 'ul, ol, table, colgroup, thead, tbody, tfoot, tr';

// HTML's own blanks only: a hard space fills a line.
const blank = /^[ \t\n\f\r]*$/;

/** The nearest `white-space` written on the way up decides, as on the page the text comes from. */
function keepsLineBreaks(element: Element | null): boolean {
  if (element === null) {
    return false;
  }

  const written = element instanceof HTMLElement ? element.style.whiteSpace : '';
  if (written !== '' && written !== 'inherit') {
    return /^(pre|break-spaces)/.test(written);
  }

  return element.tagName === 'PRE' || keepsLineBreaks(element.parentElement);
}

function breakPreformattedLines(pasted: Document): void {
  const walker = pasted.createTreeWalker(pasted.body, NodeFilter.SHOW_TEXT);
  const texts: Text[] = [];
  while (walker.nextNode() !== null) {
    texts.push(walker.currentNode as Text);
  }

  for (const text of texts.filter((candidate) => keepsLineBreaks(candidate.parentElement))) {
    // Not even left there: ProseMirror would make items and paragraphs of them.
    if (text.parentElement?.matches(listsAndTables) === true && blank.test(text.data)) {
      text.remove();
      continue;
    }
    // One line at a time: the lines of a long text, spread into one call, overflow the stack.
    for (const [index, line] of text.data.split('\n').entries()) {
      if (index > 0) {
        text.before(pasted.createElement('br'));
      }
      text.before(line);
    }
    text.remove();
  }
}

function isUnseen(node: ChildNode): boolean {
  if (node instanceof Element) {
    return !node.matches(`br, ${blocks}`) && [...node.childNodes].every(isUnseen);
  }

  return node.nodeType !== Node.TEXT_NODE || blank.test(node.textContent ?? '');
}

function shownBeside(node: ChildNode, side: 'previousSibling' | 'nextSibling'): ChildNode | null {
  let beside = node[side];
  while (beside !== null && isUnseen(beside)) {
    beside = beside[side];
  }
  const parent = node.parentElement;

  return beside === null && parent !== null && !parent.matches(blocks) ? shownBeside(parent, side) : beside;
}

const isOnTheSameLine = (node: ChildNode | null) =>
  node !== null && !(node instanceof Element && node.matches(`br, ${blocks}`));

// A style can give an inline element lines of its own, and ProseMirror would run its text into what is beside it.
function breakAroundStyledBlocks(pasted: Document): void {
  for (const element of pasted.body.querySelectorAll<HTMLElement>('[style]:not(br)')) {
    const isLaidOutAsABlock = /^(block|flex|grid|list-item|table)$/.test(element.style.display);
    if (isLaidOutAsABlock && !element.matches(blocks)) {
      if (isOnTheSameLine(shownBeside(element, 'previousSibling'))) {
        element.before(pasted.createElement('br'));
      }
      if (isOnTheSameLine(shownBeside(element, 'nextSibling'))) {
        element.after(pasted.createElement('br'));
      }
    }
  }
}

function endsItsLine(br: Element): boolean {
  const next = shownBeside(br, 'nextSibling');

  return next === null || (next instanceof Element && next.matches(blocks));
}

/**
 * For a break that ends its line: true when it has the line to itself and ProseMirror would not show it. It shows an
 * empty paragraph or title; a cell shares its line with its row; two paragraphs are spaced already.
 */
function isAnEmptyLine(br: Element): boolean {
  const beside = [shownBeside(br, 'previousSibling'), shownBeside(br, 'nextSibling')];

  return beside.every((side) => side === null)
    ? br.closest(blocks)?.matches('p, h1, h2, h3, h4, h5, h6, td, th') === false
    : beside.every((side) => side instanceof HTMLDivElement);
}

/** ProseMirror drops a line break it has no node for, and runs the cells of a table together. */
function withLines(html: string): string {
  const pasted = new DOMParser().parseFromString(html, 'text/html');
  breakPreformattedLines(pasted);
  breakAroundStyledBlocks(pasted);
  for (const br of pasted.querySelectorAll('br')) {
    if (!endsItsLine(br)) {
      br.replaceWith(lineBreak);
    } else if (isAnEmptyLine(br)) {
      br.replaceWith(pasted.createElement('p'));
    } else {
      // Left in place, ProseMirror would read a space after preformatted text, and an empty item between two items.
      br.remove();
    }
  }
  for (const cell of pasted.querySelectorAll('td, th')) {
    const line = pasted.createElement('div');
    line.append(...cell.childNodes);
    cell.append(line);
  }

  return pasted.body.innerHTML;
}

const isListStart = (start: unknown) =>
  typeof start === 'number' && Number.isInteger(start) && start >= 1 && start <= maxListStart;

function cleanText(tr: Transaction): void {
  const found: number[] = [];
  tr.doc.descendants((node, position) => {
    if (node.type.name === 'orderedList' && !isListStart(node.attrs['start'])) {
      tr.setNodeMarkup(position, null, { start: 1 });
    }
    for (const { index } of node.text?.matchAll(takenOut) ?? []) {
      found.push(position + index);
    }
  });
  // From the end, so that the positions still to do stay true.
  for (const position of found.reverse()) {
    const isLineBreak = tr.doc.textBetween(position, position + 1) === lineBreak;
    tr.delete(position, position + 1);
    if (isLineBreak) {
      tr.split(position);
    }
  }
}

function liftTooDeepItems(tr: Transaction): void {
  let item = tooDeepItem(tr.doc);
  while (item !== undefined) {
    // Two positions in: inside the paragraph the item starts with.
    const state = EditorState.create({ doc: tr.doc, selection: TextSelection.create(tr.doc, item + 2) });
    const isLifted = liftListItem(state.schema.nodes['listItem'])(state, (lifted) => {
      for (const step of lifted.steps) {
        tr.step(step);
      }
    });
    item = isLifted ? tooDeepItem(tr.doc) : undefined;
  }
}

/**
 * What no schema says, and the server asks of a page: typed, pasted or dropped, it is brought back within it before it
 * is written.
 */
export const KeptContent = Extension.create({
  name: 'keptContent',
  addProseMirrorPlugins() {
    return [
      new Plugin({
        props: { transformPastedHTML: withLines },
        appendTransaction: (transactions, _before, { tr }) => {
          if (!transactions.some((transaction) => transaction.docChanged)) {
            return null;
          }

          cleanText(tr);
          liftTooDeepItems(tr);

          return tr.docChanged ? tr : null;
        },
      }),
    ];
  },
});
