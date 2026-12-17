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
    'margin-block: var(--space-m) 1rem',
    'gap: 0.5rem',
  ])('may not say "%s"', async (declaration) => {
    expect(await brokenRules(declaration)).not.toEqual([]);
  });

  it.each([
    'color: var(--color-text-default)',
    'background-color: transparent',
    'border: 1px solid var(--color-separator-default)',
    'border: none',
    'font: inherit',
    'font-size: var(--text-size-body)',
    'margin: 0 auto',
    'margin-block: 0 var(--space-m)',
    'gap: var(--space-s)',
  ])('may say "%s"', async (declaration) => {
    expect(await brokenRules(declaration)).toEqual([]);
  });

  it('is held to it in ui and in Landing too', async () => {
    expect(await brokenRules('color: #2b2620', 'packages/ui/src/button/button.css')).toEqual(['color-no-hex', 'declaration-property-value-allowed-list']);
    expect(await brokenRules('color: #2b2620', 'apps/Landing/src/styles.css')).toEqual(['color-no-hex', 'declaration-property-value-allowed-list']);
  });
});

it('tokens may hold a value', async () => {
  expect(await brokenRules('color: #2b2620', 'packages/tokens/src/tokens.css')).toEqual([]);
});
