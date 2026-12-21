const role = String.raw`var\(--(color|space|radius|size|text-size)-[\w-]+\)`;
const keyword = 'transparent|currentcolor|inherit|none|auto|0';

/** One or more values, each a role, a keyword or a variable of the component itself. */
const list = (...values) => new RegExp(String.raw`^((${values.join('|')})(\s+|$))+$`, 'i');

const colour = list(String.raw`var\(--(color|_)[\w-]+\)`, 'transparent|currentcolor|inherit|none');
const space = list(String.raw`var\(--space-[\w-]+\)`, '0|auto');

/** What ui lets an app change: its own variable first, then the role or the variant it falls back to. */
const customisable = /^var\(--ui-[\w-]+, .+\)$/;
const fixed = /^(var\(--_[\w-]+\)|transparent|currentcolor|inherit|0)$/i;

const sharedValues = {
  '/^(fill|stroke|(outline|caret|text-decoration)-color)$/': [colour],
  'font-size': ['inherit', '/^var\\(--text-size-[\\w-]+\\)$/'],
  font: ['inherit'],
  '/^(margin|scroll-margin|scroll-padding)(-.+)?$/': [space],
  '/^((row|column)-)?gap$/': [space],
  '/^--ui-/': [list(role, keyword)],
};

// Stylelint accepts a value as soon as one matching pattern does, so no property may match two of them.
const appValues = {
  ...sharedValues,
  '/^((background|border(-.+)?|accent)-)?color$/': [colour],
  '/^border(-.+)?-radius$/': [list(String.raw`var\(--radius-[\w-]+\)`, '0|50%')],
  '/^padding(-.+)?$/': [space],
};

const uiValues = {
  ...sharedValues,
  '/^((background|accent)-)?color$/': [customisable, fixed],
  '/^border(-.+)?-color$/': [customisable, fixed, colour],
  '/^border(-.+)?-radius$/': [customisable, fixed, '50%', 'var(--size-tick)'],
  '/^padding(-.+)?$/': [customisable, fixed],
  '/^--_/': [customisable, fixed, list(role, keyword)],
};

/** Outside tokens, a style names a role, never a value: docs/architecture/systeme-de-design.md. */
export default {
  ignoreFiles: ['**/node_modules/**', '**/dist/**', 'packages/tokens/**'],
  reportNeedlessDisables: true,
  referenceFiles: ['packages/tokens/src/tokens.css'],
  rules: {
    'no-unknown-custom-properties': true,
    'color-no-hex': true,
    'color-named': 'never',
    'function-disallowed-list': ['/^(rgb|hsl)a?$/i', '/^(hwb|lab|lch|oklab|oklch|color|color-mix|light-dark)$/i'],
    'declaration-property-value-allowed-list': appValues,
    'declaration-property-value-disallowed-list': {
      '/.+/': ['/--palette-/'],
    },
  },
  overrides: [
    {
      files: ['packages/ui/src/**/*.css'],
      rules: {
        'declaration-property-value-allowed-list': uiValues,
      },
    },
  ],
};
