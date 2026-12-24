import { Extension, isiOS, isMacOS, type Attributes, type Editor, type Extensions } from '@tiptap/core';
import { Bold } from '@tiptap/extension-bold';
import { Document } from '@tiptap/extension-document';
import { Heading } from '@tiptap/extension-heading';
import { Italic } from '@tiptap/extension-italic';
import { BulletList, ListItem, OrderedList } from '@tiptap/extension-list';
import { Paragraph } from '@tiptap/extension-paragraph';
import { Text } from '@tiptap/extension-text';
import { UndoRedo } from '@tiptap/extensions';
import { KeptContent } from './kept-content';
import { indent, outdent } from './list-levels';
import { applyTextStyle, textStyleOf, type TextStyle } from './text-style';

// True even when nothing changes: the shortcut stays the editor's.
function styleByKey(editor: Editor, style: TextStyle): boolean {
  applyTextStyle(editor, style);

  return true;
}

// Tiptap's own Backspace makes text of a title only if it is empty, on the first line: elsewhere it joins it to the
// line before, or does nothing.
function leaveTitle(editor: Editor): boolean {
  const { empty, $from } = editor.state.selection;
  if (!empty || $from.parent.type.name !== 'heading' || $from.parentOffset > 0) {
    return false;
  }

  // Right after « # » and a space, Backspace gives the « # » back.
  return editor.commands.undoInputRule() || editor.commands.setParagraph();
}

const PlainLine = Paragraph.extend({
  addKeyboardShortcuts() {
    return { 'Mod-Alt-0': () => styleByKey(this.editor, 'text') };
  },
});

// Titles 1 and 2 show one level down, under the h1 of the document: data-level tells a copy of ours from a foreign h2.
const Title = Heading.extend({
  parseHTML() {
    return [
      { tag: 'h2[data-level="1"]', attrs: { level: 1 }, priority: 60 },
      { tag: 'h3[data-level="2"]', attrs: { level: 2 }, priority: 60 },
      { tag: 'h1', attrs: { level: 1 } },
      { tag: 'h2', attrs: { level: 2 } },
    ];
  },
  renderHTML({ node }) {
    const level = node.attrs['level'] as 1 | 2;

    return [level === 1 ? 'h2' : 'h3', { 'data-level': level }, 0];
  },
  addKeyboardShortcuts() {
    const toggle = (style: 'title1' | 'title2') =>
      styleByKey(this.editor, textStyleOf(this.editor.state) === style ? 'text' : style);
    // Every key Tiptap deletes backwards with: one left out would still join the title to the line before.
    const backspaces = [
      'Backspace',
      'Mod-Backspace',
      'Shift-Backspace',
      ...(isMacOS() || isiOS() ? ['Alt-Backspace', 'Ctrl-h'] : []),
    ];

    return {
      'Mod-Alt-1': () => toggle('title1'),
      'Mod-Alt-2': () => toggle('title2'),
      ...Object.fromEntries(backspaces.map((key) => [key, () => leaveTitle(this.editor)])),
    };
  },
});

// The server takes `start` alone: the extension's `type` is left out. Without it, its paste of a plain text would lose the
// marker of « M. Dupont », which it takes for a numbered item: that paste stays text.
const NumberedList = OrderedList.extend({
  addProseMirrorPlugins: () => [],
  addAttributes() {
    const { start } = this.parent?.() as Attributes;

    return { start };
  },
});

const Item = ListItem.extend({
  content: 'paragraph (paragraph | bulletList | orderedList)*',
  // Without Tab, which leaves the editor as it leaves any field.
  addKeyboardShortcuts() {
    return {
      Enter: () => this.editor.commands.splitListItem(this.name),
      'Alt-Shift-ArrowRight': () => indent(this.editor),
      'Alt-Shift-ArrowLeft': () => outdent(this.editor),
    };
  },
});

// No line break is among the nodes: Shift+Enter is Enter.
const ShiftEnter = Extension.create({
  name: 'shiftEnter',
  addKeyboardShortcuts() {
    return { 'Shift-Enter': () => this.editor.commands.keyboardShortcut('Enter') };
  },
});

/** Exactly what TextBlockPolicy accepts on the server, and the keys that write it. */
export const textSchema: Extensions = [
  Document,
  Text,
  PlainLine,
  Title.configure({ levels: [1, 2] }),
  Bold,
  Italic,
  BulletList,
  NumberedList,
  Item,
  ShiftEnter,
  UndoRedo,
  KeptContent,
];
