import { Extension } from '@tiptap/core';
import { liftListItem } from '@tiptap/pm/schema-list';
import { EditorState, Plugin, TextSelection, type Transaction } from '@tiptap/pm/state';
import { maxListStart } from '../../rules/content.rules';
import { tooDeepItem } from './list-levels';

// U+2028 stands for a line break until the line is split there.
const lineBreak = '\u2028';
// U+0000 and half a surrogate pair: the server refuses the whole document for one of them.
const takenOut = /\0|\p{Cs}|\u2028/gu;

const blocks =
  'body, p, div, h1, h2, h3, h4, h5, h6, ul, ol, li, table, thead, tbody, tfoot, tr, td, th, pre, blockquote';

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

// HTML's own blanks only: a hard space fills a line.
const blank = /^[ \t\n\f\r]*$/;

const isUnseen = (node: ChildNode) =>
  node.nodeType === Node.COMMENT_NODE || (node.nodeType === Node.TEXT_NODE && blank.test(node.textContent ?? ''));

function shownAfter(node: ChildNode): ChildNode | null {
  let next = node.nextSibling;
  while (next !== null && isUnseen(next)) {
    next = next.nextSibling;
  }
  const parent = node.parentElement;

  return next === null && parent !== null && !parent.matches(blocks) ? shownAfter(parent) : next;
}

function endsItsLine(br: Element): boolean {
  const next = shownAfter(br);

  return next === null || (next instanceof Element && next.matches(blocks));
}

// ProseMirror makes no paragraph of an empty div.
function isAloneInADiv(br: Element): boolean {
  const div = br.parentElement;

  return div?.tagName === 'DIV' && [...div.childNodes].every((node) => node === br || isUnseen(node));
}

/** ProseMirror drops a line break it has no node for, and runs the cells of a table together. */
function withLines(html: string): string {
  const pasted = new DOMParser().parseFromString(html, 'text/html');
  breakPreformattedLines(pasted);
  for (const br of pasted.querySelectorAll('br')) {
    if (!endsItsLine(br)) {
      br.replaceWith(lineBreak);
    } else if (isAloneInADiv(br)) {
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
