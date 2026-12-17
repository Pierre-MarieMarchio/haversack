import { readFileSync } from 'node:fs';

const LIGHT = ':root';
const DARK = ":root[data-theme='dark']";
const ROLE = '--color-';
const PALETTE_REFERENCE = /^var\((--palette-[\w-]+)\)$/;

export type Variables = ReadonlyMap<string, string>;

export function readTokens(): string {
  return readFileSync(new URL('../src/tokens.css', import.meta.url), 'utf8');
}

function variablesOf(css: string, selector: string): Map<string, string> {
  const rules = css.replaceAll(/\/\*[\s\S]*?\*\//g, '').matchAll(/([^{}]+)\{([^{}]*)\}/g);
  const variables = new Map<string, string>();
  for (const [, ruleSelector = '', body = ''] of rules) {
    if (ruleSelector.trim() !== selector) continue;
    for (const [, name = '', value = ''] of body.matchAll(/(--[\w-]+)\s*:\s*([^;]+);/g)) {
      variables.set(name, value.trim());
    }
  }
  return variables;
}

function rolesOf(variables: Variables, palette: Variables): Map<string, string> {
  const roles = new Map<string, string>();
  for (const [name, value] of variables) {
    if (!name.startsWith(ROLE)) continue;
    const colour = palette.get(PALETTE_REFERENCE.exec(value)?.[1] ?? '');
    if (colour === undefined) throw new Error(`${name} must point to a palette value, not to "${value}".`);
    roles.set(name.slice(ROLE.length), colour);
  }
  return roles;
}

/** The colour each role resolves to. A theme lists its own roles only, so a forgotten one shows. */
export function readThemes(css: string): Record<'light' | 'dark', Variables> {
  const light = variablesOf(css, LIGHT);
  return { light: rolesOf(light, light), dark: rolesOf(variablesOf(css, DARK), light) };
}
