import { Component, computed, input, signal } from '@angular/core';
import { Button } from '@haversack/ui';
import { isActive, type Editor } from '@tiptap/core';
import type { EditorState } from '@tiptap/pm/state';
import { indent, indented, nearestList, outdent } from '../document-editor/list-levels';

interface Tool {
  readonly name: string;
  readonly shortcut?: string;
  /** Absent for a button that is not on or off. */
  readonly isPressed?: boolean;
  readonly isDisabled?: boolean;
  readonly run: () => void;
}

const steps = new Map([
  ['ArrowRight', 1],
  ['ArrowLeft', -1],
]);

function toolsOf(editor: Editor, state: EditorState): readonly Tool[] {
  const list = nearestList(state)?.type.name;

  return [
    {
      name: $localize`Titre 1`,
      isPressed: isActive(state, 'heading', { level: 1 }),
      run: () => editor.commands.toggleHeading({ level: 1 }),
    },
    {
      name: $localize`Titre 2`,
      isPressed: isActive(state, 'heading', { level: 2 }),
      run: () => editor.commands.toggleHeading({ level: 2 }),
    },
    { name: $localize`Liste à puces`, isPressed: list === 'bulletList', run: () => editor.commands.toggleBulletList() },
    { name: $localize`Liste numérotée`, isPressed: list === 'orderedList', run: () => editor.commands.toggleOrderedList() },
    { name: $localize`Gras`, isPressed: isActive(state, 'bold'), run: () => editor.commands.toggleBold() },
    { name: $localize`Italique`, isPressed: isActive(state, 'italic'), run: () => editor.commands.toggleItalic() },
    {
      name: $localize`Augmenter le retrait`,
      shortcut: $localize`Alt+Maj+→`,
      isDisabled: indented(state) === undefined,
      run: () => indent(editor),
    },
    {
      name: $localize`Diminuer le retrait`,
      shortcut: $localize`Alt+Maj+←`,
      isDisabled: list === undefined,
      run: () => outdent(editor),
    },
  ];
}

@Component({
  imports: [Button],
  selector: 'app-formatting-bar',
  styleUrl: './formatting-bar.css',
  templateUrl: './formatting-bar.html',
  host: { role: 'toolbar', '[attr.aria-label]': 'name', '(keydown)': 'move($event)' },
})
export class FormattingBar {
  readonly editor = input.required<Editor>();
  readonly state = input.required<EditorState>();

  protected readonly name = $localize`Mise en forme`;

  protected readonly tools = computed(() => toolsOf(this.editor(), this.state()));
  /** The one button the Tab key stops on, as the toolbar pattern of the APG asks. */
  protected readonly current = signal(0);

  protected move(event: KeyboardEvent): void {
    const step = steps.get(event.key);
    if (step === undefined || event.altKey || event.ctrlKey || event.metaKey) {
      return;
    }

    event.preventDefault();
    const buttons = (event.currentTarget as HTMLElement).querySelectorAll('button');
    buttons[(this.current() + step + buttons.length) % buttons.length].focus();
  }
}
