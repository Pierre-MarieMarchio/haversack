const spaces = /^((0|auto|var\(--space-[\w-]+\))(\s+|$))+$/;
const colour = /^(var\(--color-[\w-]+\)|transparent|currentcolor|inherit|none)$/i;

/** Outside tokens, a style names a role, never a value: docs/architecture/systeme-de-design.md. */
export default {
  ignoreFiles: ['**/node_modules/**', '**/dist/**', 'packages/tokens/**'],
  reportNeedlessDisables: true,
  rules: {
    'color-no-hex': true,
    'color-named': 'never',
    'function-disallowed-list': ['/^(rgb|hsl)a?$/i', '/^(hwb|lab|lch|oklab|oklch|color|color-mix|light-dark)$/i'],
    'declaration-property-value-allowed-list': {
      '/^(color|background-color|fill|stroke|(border|outline|caret|accent|text-decoration)(-.+)?-color)$/': [colour],
      'font-size': ['inherit', '/^var\\(--text-size-[\\w-]+\\)$/'],
      font: ['inherit'],
      '/^(margin|padding|scroll-margin|scroll-padding)(-.+)?$/': [spaces],
      '/^((row|column)-)?gap$/': [spaces],
    },
    'declaration-property-value-disallowed-list': {
      '/.+/': ['/--palette-/'],
    },
  },
};
