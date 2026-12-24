import { isiOS, isMacOS } from '@tiptap/core';

export type Modifier = 'mod' | 'alt' | 'shift';

export interface Shortcut {
  /** As the eye reads it on this keyboard. */
  readonly shown: string;
  /** As `aria-keyshortcuts` takes it. */
  readonly aria: string;
}

// Each system writes the keys held in an order of its own.
const pcOrder: readonly Modifier[] = ['mod', 'alt', 'shift'];
const appleOrder: readonly Modifier[] = ['alt', 'shift', 'mod'];
const pcNames: Readonly<Record<Modifier, string>> = { mod: $localize`Ctrl`, alt: $localize`Alt`, shift: $localize`Maj` };
const appleSymbols: Readonly<Record<Modifier, string>> = { mod: '⌘', alt: '⌥', shift: '⇧' };
const drawnKeys = new Map([
  ['ArrowLeft', '←'],
  ['ArrowRight', '→'],
]);

const isApple = () => isMacOS() || isiOS();

export function shortcutOf(key: string, ...held: readonly Modifier[]): Shortcut {
  const apple = isApple();
  const inOrder = (order: readonly Modifier[]) => order.filter((modifier) => held.includes(modifier));
  const ariaNames = { mod: apple ? 'Meta' : 'Control', alt: 'Alt', shift: 'Shift' };
  const drawn = drawnKeys.get(key) ?? key;

  return {
    shown: apple
      ? [...inOrder(appleOrder).map((modifier) => appleSymbols[modifier]), drawn].join('')
      : [...inOrder(pcOrder).map((modifier) => pcNames[modifier]), drawn].join('+'),
    aria: [...inOrder(pcOrder).map((modifier) => ariaNames[modifier]), key].join('+'),
  };
}

export const redoShortcut = (): Shortcut => (isApple() ? shortcutOf('Z', 'mod', 'shift') : shortcutOf('Y', 'mod'));
