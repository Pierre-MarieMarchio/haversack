import { vi } from 'vitest';
import { redoShortcut, shortcutOf, type Modifier } from './shortcuts';

describe('shortcuts', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it.each<[string, readonly Modifier[], string, string]>([
    ['B', ['mod'], 'Ctrl+B', 'Control+B'],
    ['8', ['shift', 'mod'], 'Ctrl+Maj+8', 'Control+Shift+8'],
    ['ArrowLeft', ['shift', 'alt'], 'Alt+Maj+←', 'Alt+Shift+ArrowLeft'],
  ])('are written with the keys of a PC: %s', (key, held, shown, aria) => {
    expect(shortcutOf(key, ...held)).toEqual({ shown, aria });
  });

  it('write « Rétablir » as Ctrl+Y on a PC', () => {
    expect(redoShortcut()).toEqual({ shown: 'Ctrl+Y', aria: 'Control+Y' });
  });

  describe.each(['MacIntel', 'iPad'])('on %s', (platform) => {
    beforeEach(() => {
      vi.spyOn(navigator, 'platform', 'get').mockReturnValue(platform);
    });

    it.each<[string, readonly Modifier[], string, string]>([
      ['B', ['mod'], '⌘B', 'Meta+B'],
      ['8', ['mod', 'shift'], '⇧⌘8', 'Meta+Shift+8'],
      ['ArrowLeft', ['alt', 'shift'], '⌥⇧←', 'Alt+Shift+ArrowLeft'],
    ])('are written with its keys: %s', (key, held, shown, aria) => {
      expect(shortcutOf(key, ...held)).toEqual({ shown, aria });
    });

    it('write « Rétablir » as Shift and Command with Z', () => {
      expect(redoShortcut()).toEqual({ shown: '⇧⌘Z', aria: 'Meta+Shift+Z' });
    });
  });
});
