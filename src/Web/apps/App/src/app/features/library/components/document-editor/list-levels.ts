import type { Editor } from '@tiptap/core';
import type { Node as PageNode } from '@tiptap/pm/model';
import { sinkListItem } from '@tiptap/pm/schema-list';
import type { EditorState, Transaction } from '@tiptap/pm/state';
import { maxListLevels } from '../../rules/content.rules';

const isList = (node: PageNode) => node.type.name === 'bulletList' || node.type.name === 'orderedList';

export function nearestList({ selection: { $from } }: EditorState): PageNode | undefined {
  return Array.from({ length: $from.depth }, (_, up) => $from.node($from.depth - up)).find(isList);
}

// Counting the levels on the way down: it runs at each keystroke, and resolving each item would cost too much.
export function tooDeepItem(page: PageNode): number | undefined {
  function firstIn(node: PageNode, start: number, levels: number): number | undefined {
    let position = start;

    for (const child of node.children) {
      if (child.type.name === 'listItem' && levels > maxListLevels) {
        return position;
      }

      const found = child.isTextblock ? undefined : firstIn(child, position + 1, isList(child) ? levels + 1 : levels);

      if (found !== undefined) {
        return found;
      }

      position += child.nodeSize;
    }

    return undefined;
  }

  return firstIn(page, 0, 0);
}

export function indented(state: EditorState): Transaction | undefined {
  let change: Transaction | undefined;
  const item = state.schema.nodes['listItem'];
  sinkListItem(item)(state, (tr) => {
    change = tr;
  });

  return change !== undefined && tooDeepItem(change.doc) === undefined ? change : undefined;
}

/** True in a list, where the shortcut is the editor's even when there is nothing to do. */
export function indent(editor: Editor): boolean {
  const change = indented(editor.state);
  if (change !== undefined) {
    editor.view.dispatch(change.scrollIntoView());
  }

  return nearestList(editor.state) !== undefined;
}

export function outdent(editor: Editor): boolean {
  return nearestList(editor.state) !== undefined && editor.commands.liftListItem('listItem');
}
