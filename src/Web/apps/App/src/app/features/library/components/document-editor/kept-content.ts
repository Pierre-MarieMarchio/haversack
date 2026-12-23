import { Extension } from '@tiptap/core';
import { liftListItem } from '@tiptap/pm/schema-list';
import { EditorState, Plugin, TextSelection, type Transaction } from '@tiptap/pm/state';
import { maxListStart } from '../../rules/content.rules';
import { tooDeepItem } from './list-levels';

// U+2028 stands for a line break until the line is split there.
const lineBreak = '\u2028';
// U+0000 and half a surrogate pair: the server refuses the whole document for one of them.
const takenOut = /\0|\p{Cs}|\u2028/gu;

const blocks = 'body, p, div, h1, h2, h3, h4, h5, h6, ul, ol, li, table, td, th, pre, blockquote';

/** ProseMirror drops a line break it has no node for, and runs the cells of a table together. */
function withLines(html: string): string {
  const pasted = new DOMParser().parseFromString(html, 'text/html');
  for (const br of pasted.querySelectorAll('br')) {
    const endsItsBlock = br.nextSibling === null && br.parentElement?.matches(blocks) === true;
    const sitsBetweenBlocks =
      br.previousElementSibling?.matches(blocks) === true && br.nextElementSibling?.matches(blocks) === true;
    if (!endsItsBlock && !sitsBetweenBlocks) {
      br.replaceWith(lineBreak);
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
