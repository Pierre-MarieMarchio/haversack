import type { Editor } from '@tiptap/core';
import type { Node as PageNode } from '@tiptap/pm/model';
import type { EditorState } from '@tiptap/pm/state';

export type TextStyle = 'text' | 'title1' | 'title2';

const levels = { title1: 1, title2: 2 } as const;

function styleOfBlock({ type, attrs }: PageNode): TextStyle {
  if (type.name !== 'heading') {
    return 'text';
  }

  return attrs['level'] === levels.title1 ? 'title1' : 'title2';
}

export function textStyleOf({ doc, selection }: EditorState): TextStyle | 'mixed' {
  const styles = new Set<TextStyle>();
  doc.nodesBetween(selection.from, selection.to, (node) => {
    if (node.isTextblock) {
      styles.add(styleOfBlock(node));
    }
  });
  const [style = 'text', ...others] = styles;

  return others.length === 0 ? style : 'mixed';
}

export function applyTextStyle(editor: Editor, style: TextStyle): void {
  // Applied again, a style would take a line out of its list, or put in the history a step that changes nothing.
  if (textStyleOf(editor.state) === style) {
    return;
  }

  if (style === 'text') {
    editor.commands.setParagraph();
  } else {
    // Without clearNodes, a list selected beside lines that can turn would be left as it is.
    editor.chain().clearNodes().setHeading({ level: levels[style] }).run();
  }
}
