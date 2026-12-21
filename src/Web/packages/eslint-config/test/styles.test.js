import { globSync, readFileSync } from 'node:fs';
import path from 'node:path';
import stylelint from 'stylelint';
import { describe, expect, it } from 'vitest';

const workspace = path.resolve(import.meta.dirname, '../../..');

async function brokenRules(declaration, file = 'apps/App/src/app/app.css') {
  const { results } = await stylelint.lint({
    code: `p { ${declaration} }`,
    codeFilename: path.join(workspace, file),
    configFile: path.join(workspace, 'stylelint.config.js'),
    cwd: workspace,
  });
  return results.flatMap((result) => result.warnings).map((warning) => warning.rule);
}

describe('a style outside tokens', () => {
  it.each([
    'color: #2b2620',
    'color: brown',
    'background: rgb(43 38 32)',
    'border: 1px solid #2b2620',
    'background: color-mix(in srgb, var(--color-fill-accent) 50%, white)',
    'color: var(--palette-sand-800)',
    'color: var(--space-m)',
    'font-size: 1rem',
    'font: 1rem serif',
    'padding: 8px',
    'border-radius: 8px',
    'border-radius: var(--space-m)',
    'border-top-left-radius: 0.5rem',
    'margin-block: var(--space-m) 1rem',
    'gap: 0.5rem',
    '--ui-button-radius: 8px',
    '--ui-button-background: #2b2620',
    '--ui-button-background: var(--palette-clay-600)',
  ])('may not say "%s"', async (declaration) => {
    expect(await brokenRules(declaration)).not.toEqual([]);
  });

  it.each([
    'color: var(--color-text-default)',
    'background-color: transparent',
    'border: 1px solid var(--color-separator-default)',
    'border: none',
    'border-radius: var(--radius-panel)',
    'border-radius: 0',
    'border-radius: 50%',
    'font: inherit',
    'font-size: var(--text-size-body)',
    'margin: 0 auto',
    'margin-block: 0 var(--space-m)',
    'gap: var(--space-s)',
    '--ui-button-radius: 0',
    '--ui-button-background: var(--color-fill-danger)',
    '--ui-card-padding: var(--space-s) var(--space-l)',
  ])('may say "%s"', async (declaration) => {
    expect(await brokenRules(declaration)).toEqual([]);
  });

  it('is held to it in ui and in Landing too', async () => {
    expect(await brokenRules('color: #2b2620', 'packages/ui/src/button/button.css')).toEqual(['color-no-hex', 'declaration-property-value-allowed-list']);
    expect(await brokenRules('color: #2b2620', 'apps/Landing/src/styles.css')).toEqual(['color-no-hex', 'declaration-property-value-allowed-list']);
  });
});

describe('a variable', () => {
  it.each([['apps/App/src/app/app.css'], ['packages/ui/src/card/card.css']])(
    'that nothing defines may not be read without a fallback in %s',
    async (file) => {
      expect(await brokenRules('width: var(--sise-tick)', file)).toEqual(['no-unknown-custom-properties']);
    },
  );

  it.each([['apps/App/src/app/app.css'], ['packages/ui/src/card/card.css']])(
    "may be a token, an input with a fallback, or the style's own in %s",
    async (file) => {
      expect(await brokenRules('width: var(--size-tick)', file)).toEqual([]);
      expect(await brokenRules('width: var(--ui-card-width, 10rem)', file)).toEqual([]);
      expect(await brokenRules('--_width: var(--space-s); width: var(--_width)', file)).toEqual([]);
    },
  );
});

describe('a component of ui', () => {
  const file = 'packages/ui/src/card/card.css';

  it.each(['background-color: var(--color-surface-raised)', 'padding: var(--space-m)', 'border-radius: var(--radius-panel)'])(
    'may not keep "%s" to itself',
    async (declaration) => {
      expect(await brokenRules(declaration, file)).toEqual(['declaration-property-value-allowed-list']);
    },
  );

  it('offers it as a variable of its own', async () => {
    expect(await brokenRules('background-color: var(--ui-card-background, var(--color-surface-raised))', file)).toEqual([]);
  });

  const stylesheets = globSync('packages/ui/src/**/*.css', { cwd: workspace });

  it('has stylesheets to check', () => {
    expect(stylesheets.length).toBeGreaterThan(0);
  });

  it.each(stylesheets)('leaves the last word to a class of the app: %s is in the layer', (stylesheet) => {
    expect(readFileSync(path.join(workspace, stylesheet), 'utf8')).toMatch(/^@layer ui \{/);
  });
});

it('tokens may hold a value', async () => {
  expect(await brokenRules('color: #2b2620', 'packages/tokens/src/tokens.css')).toEqual([]);
});
