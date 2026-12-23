import type { Editor } from '@tiptap/core';
import type { Node as PageNode, ResolvedPos } from '@tiptap/pm/model';
import { sinkListItem } from '@tiptap/pm/schema-list';
import type { EditorState, Transaction } from '@tiptap/pm/state';
import { maxListLevels } from '../../rules/content.rules';

const isList = (node: PageNode) => node.type.name === 'bulletList' || node.type.name === 'orderedList';

function listsAround(position: ResolvedPos): readonly PageNode[] {
  return Array.from({ length: position.depth }, (_, depth) => position.node(position.depth - depth)).filter(isList);
}

export function nearestList(state: EditorState): PageNode | undefined {
  return listsAround(state.selection.$from)[0];
}

export function tooDeepItem(page: PageNode): number | undefined {
  let found: number | undefined;
  page.descendants((node, position) => {
    if (found === undefined && node.type.name === 'listItem' && listsAround(page.resolve(position)).length > maxListLevels) {
      found = position;
    }

    return found === undefined;
  });

  return found;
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
