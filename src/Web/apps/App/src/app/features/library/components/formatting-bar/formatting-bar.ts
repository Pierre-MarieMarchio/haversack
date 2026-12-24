import { Component, computed, input, signal } from '@angular/core';
import { Button, Icon, Menu, MenuItem, MenuTrigger, Tooltip } from '@haversack/ui';
import {
  boldIcon,
  chevronDownIcon,
  indentIcon,
  italicIcon,
  listIcon,
  numberedListIcon,
  outdentIcon,
  redoIcon,
  undoIcon,
  type IconPaths,
} from '@haversack/ui/icons';
import { isActive, type Editor } from '@tiptap/core';
import { redoDepth, undoDepth } from '@tiptap/pm/history';
import type { EditorState } from '@tiptap/pm/state';
import { indent, indented, nearestList, outdent } from '../document-editor/list-levels';
import { applyTextStyle, textStyleOf, type TextStyle } from '../document-editor/text-style';
import { redoShortcut, shortcutOf, type Shortcut } from './shortcuts';

interface Tool {
  readonly name: string;
  readonly icon: IconPaths;
  readonly shortcut: Shortcut;
  /** Absent for a button that is not on or off. */
  readonly isPressed?: boolean;
  readonly isDisabled?: boolean;
  readonly run: () => void;
}

const steps = new Map([
  ['ArrowRight', 1],
  ['ArrowLeft', -1],
]);

const undoName = $localize`Annuler`;
const styleNames: Readonly<Record<TextStyle | 'mixed', string>> = {
  text: $localize`Texte`,
  title1: $localize`Titre 1`,
  title2: $localize`Titre 2`,
  mixed: $localize`Plusieurs styles`,
};
/** A mark typed before a space, at the start of a line, gives the style. */
const choices: readonly { readonly style: TextStyle; readonly mark?: string }[] = [
  { style: 'text' },
  { style: 'title1', mark: '#' },
  { style: 'title2', mark: '##' },
];

function historyTools(editor: Editor, state: EditorState): readonly Tool[] {
  return [
    {
      name: undoName,
      icon: undoIcon,
      shortcut: shortcutOf('Z', 'mod'),
      isDisabled: undoDepth(state) === 0,
      run: () => editor.commands.undo(),
    },
    {
      name: $localize`Rétablir`,
      icon: redoIcon,
      shortcut: redoShortcut(),
      isDisabled: redoDepth(state) === 0,
      run: () => editor.commands.redo(),
    },
  ];
}

function markTools(editor: Editor, state: EditorState): readonly Tool[] {
  return [
    {
      name: $localize`Gras`,
      icon: boldIcon,
      shortcut: shortcutOf('B', 'mod'),
      isPressed: isActive(state, 'bold'),
      run: () => editor.commands.toggleBold(),
    },
    {
      name: $localize`Italique`,
      icon: italicIcon,
      shortcut: shortcutOf('I', 'mod'),
      isPressed: isActive(state, 'italic'),
      run: () => editor.commands.toggleItalic(),
    },
  ];
}

function listTools(editor: Editor, state: EditorState): readonly Tool[] {
  const list = nearestList(state)?.type.name;

  return [
    {
      name: $localize`Liste à puces`,
      icon: listIcon,
      shortcut: shortcutOf('8', 'mod', 'shift'),
      isPressed: list === 'bulletList',
      run: () => editor.commands.toggleBulletList(),
    },
    {
      name: $localize`Liste numérotée`,
      icon: numberedListIcon,
      shortcut: shortcutOf('7', 'mod', 'shift'),
      isPressed: list === 'orderedList',
      run: () => editor.commands.toggleOrderedList(),
    },
    {
      name: $localize`Diminuer le retrait`,
      icon: outdentIcon,
      shortcut: shortcutOf('ArrowLeft', 'alt', 'shift'),
      isDisabled: list === undefined,
      run: () => outdent(editor),
    },
    {
      name: $localize`Augmenter le retrait`,
      icon: indentIcon,
      shortcut: shortcutOf('ArrowRight', 'alt', 'shift'),
      isDisabled: indented(state) === undefined,
      run: () => indent(editor),
    },
  ];
}

@Component({
  imports: [Button, Icon, Menu, MenuItem, MenuTrigger, Tooltip],
  selector: 'app-formatting-bar',
  styleUrl: './formatting-bar.css',
  templateUrl: './formatting-bar.html',
  host: {
    role: 'toolbar',
    '[attr.aria-label]': 'name',
    '(keydown)': 'handleKey($event)',
    // A press that took the focus would hide the selection it is about to format.
    '(mousedown)': '$event.preventDefault()',
  },
})
export class FormattingBar {
  readonly editor = input.required<Editor>();
  readonly state = input.required<EditorState>();

  protected readonly name = $localize`Mise en forme`;
  protected readonly styleMenuName = $localize`Style du texte`;
  protected readonly styleNames = styleNames;
  protected readonly choices = choices;
  protected readonly chevronDownIcon = chevronDownIcon;

  protected readonly groups = computed((): readonly (readonly Tool[] | 'style')[] => [
    historyTools(this.editor(), this.state()),
    'style',
    markTools(this.editor(), this.state()),
    listTools(this.editor(), this.state()),
  ]);
  protected readonly textStyle = computed(() => textStyleOf(this.state()));
  protected readonly styleTriggerName = computed(
    () => $localize`Style du texte : ${styleNames[this.textStyle()]}:style:`,
  );
  /** The name of the one button the Tab key stops on, as the toolbar pattern of the APG asks. */
  protected readonly current = signal(undoName);

  protected choose(style: TextStyle): void {
    applyTextStyle(this.editor(), style);
    this.editor().view.focus();
  }

  protected handleKey(event: KeyboardEvent): void {
    if (event.altKey || event.ctrlKey || event.metaKey) {
      return;
    }

    if (event.key === 'Escape') {
      event.preventDefault();
      // The screens around the text listen to Escape too.
      event.stopPropagation();
      this.editor().view.focus();
      return;
    }

    const step = steps.get(event.key);
    if (step === undefined) {
      return;
    }

    event.preventDefault();
    const buttons = [...(event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>('button[uiButton]')];
    const from = buttons.indexOf(event.target as HTMLElement);
    buttons[(from + step + buttons.length) % buttons.length].focus();
  }
}
