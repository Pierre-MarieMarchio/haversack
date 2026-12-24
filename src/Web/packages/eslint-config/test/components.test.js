import { globSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';

const workspace = path.resolve(import.meta.dirname, '../../..');

const read = (file) => readFileSync(path.join(workspace, file), 'utf8');

const withoutComments = (css) => css.replaceAll(/\/\*[\s\S]*?\*\//g, '');

/** The values of the type an input is declared with, or null when they cannot be read from the source. */
function valuesOfType(source, type) {
  const named = /^\w+$/.test(type) ? new RegExp(String.raw`type\s+${type}\s*=\s*([^;]+);`).exec(source)?.[1] : type;
  const members = named?.split('|').map((member) => member.trim());
  return members?.every((member) => /^'[^']+'$/.test(member)) ? members.map((member) => member.slice(1, -1)) : null;
}

/** What a component leaves unstyled: a variant value with no block in its CSS, or a binding the test cannot read. */
function unstyledVariants(source, css) {
  const missing = [];
  for (const [, attribute, , expression] of source.matchAll(/\[attr\.data-([\w-]+)\]['"`]\s*:\s*(['"`])([\s\S]*?)\2/g)) {
    const name = /^(\w+)\(\)$/.exec(expression)?.[1];
    const declaration = name && new RegExp(String.raw`\b${name}\s*=\s*input(?:\.required)?<([^>]+)>\(([^)]*)\)`).exec(source);
    const values = declaration && valuesOfType(source, declaration[1].trim());
    if (!values) {
      missing.push(`data-${attribute}: the values of "${name ?? expression}" cannot be read`);
      continue;
    }
    const base = declaration[2].trim().replaceAll("'", '');
    for (const value of values.filter((candidate) => candidate !== base)) {
      if (!new RegExp(String.raw`\[data-${attribute}=['"]${value}['"]\]`).test(withoutComments(css))) {
        missing.push(`data-${attribute}='${value}'`);
      }
    }
  }
  return missing;
}

/** The `--ui-*` variables an app sets that no component of ui reads. */
function variablesNobodyReads(appStylesheets, componentStylesheets) {
  const readBy = new Set(componentStylesheets.flatMap((css) => [...withoutComments(css).matchAll(/var\(\s*(--ui-[\w-]+)/g)].map((match) => match[1])));
  const set = appStylesheets.flatMap((css) => [...withoutComments(css).matchAll(/(?<![\w-])(--ui-[\w-]+)\s*:/g)].map((match) => match[1]));
  return [...new Set(set)].filter((variable) => !readBy.has(variable));
}

const states = ['hover', 'disabled', 'invalid', 'focus', 'pressed'];

/** The name a component's variables start with: its selector's, without `ui`, or null when it cannot be read. */
function componentName(source) {
  const selector = /selector:\s*'([^']+)'/.exec(source)?.[1].split(',')[0];
  const name = /\[ui(\w+)\]/.exec(selector ?? '')?.[1] ?? /(?:^|\s)ui-([\w-]+)$/.exec(selector ?? '')?.[1];
  return name?.replaceAll(/(?<!^)[A-Z]/g, (letter) => `-${letter}`).toLowerCase() ?? null;
}

/** The `--ui-*` variables a component reads that break `--ui-<name>-[<state>-]<property>`, or a name it cannot read. */
function misnamedVariables(source, css) {
  const name = componentName(source);
  if (!name) {
    return ['the name of the component cannot be read from its selector'];
  }
  const variablesRead = [...withoutComments(css).matchAll(/var\(\s*(--ui-[\w-]+)/g)].map((match) => match[1]);
  return [...new Set(variablesRead)].filter((variable) => {
    const rest = variable.startsWith(`--ui-${name}-`) ? variable.slice(`--ui-${name}-`.length).split('-') : null;
    return !rest || rest.some((word, index) => states.includes(word) && (index > 0 || rest.length === 1));
  });
}

describe('the variants of a component', () => {
  const button = `
    export type ButtonVariant = 'primary' | 'secondary' | 'danger';
    @Component({ host: { '[attr.data-variant]': 'variant()' } })
    export class Button { readonly variant = input<ButtonVariant>('primary'); }`;
  const styled = ":host([data-variant='secondary']) {} :host([data-variant='danger']) {}";

  it('have a style each, but the default one', () => {
    expect(unstyledVariants(button, styled)).toEqual([]);
  });

  it('may not leave one without', () => {
    expect(unstyledVariants(button, ":host([data-variant='secondary']) {}")).toEqual(["data-variant='danger'"]);
  });

  it('may be written in the input', () => {
    const field = `
      @Component({ host: { '[attr.data-layout]': 'layout()' } })
      export class Field { readonly layout = input<'stacked' | 'inline'>('stacked'); }`;
    expect(unstyledVariants(field, ":host([data-layout='inline']) {}")).toEqual([]);
    expect(unstyledVariants(field, ':host {}')).toEqual(["data-layout='inline'"]);
  });

  it('are not the ones of a comment', () => {
    expect(unstyledVariants(button, ":host([data-variant='secondary']) {} /* :host([data-variant='danger']) {} */")).toEqual([
      "data-variant='danger'",
    ]);
  });

  it.each([
    ['an expression that is not a call', "'[attr.data-tone]': 'tone() ?? null'", 'tone() ?? null'],
    ['a call with an argument', "'[attr.data-tone]': 'tone(1)'", 'tone(1)'],
    ['a binding written in double quotes', '"[attr.data-tone]": "tone() ?? null"', 'tone() ?? null'],
    ['a binding written between backticks', "'[attr.data-tone]': `tone() ?? null`", 'tone() ?? null'],
    ['a binding written on several lines', "'[attr.data-tone]': `tone()\n ?? null`", 'tone()\n ?? null'],
  ])('fail the test when a binding is not a call to an input: %s', (_, binding, expression) => {
    const source = `@Component({ host: { ${binding} } }) class A { tone = input<'info' | 'warning'>('info'); }`;
    expect(unstyledVariants(source, '')).toEqual([`data-tone: the values of "${expression}" cannot be read`]);
  });

  it('read every binding of a component', () => {
    const source = `
      @Component({ host: { '[attr.data-size]': 'size()', '[attr.data-tone]': 'tone() ?? null' } })
      class A { size = input<'s' | 'm'>('s'); tone = input<'info' | 'warning'>('info'); }`;
    expect(unstyledVariants(source, '')).toEqual(["data-size='m'", 'data-tone: the values of "tone() ?? null" cannot be read']);
  });

  it.each([
    ['a type that is not in the file', "@Component({ host: { '[attr.data-tone]': 'tone()' } }) class A { tone = input<Tone>('info'); }"],
    ['a type that is not a list of words', "type Tone = string; @Component({ host: { '[attr.data-tone]': 'tone()' } }) class A { tone = input<Tone>('info'); }"],
    ['an input that is not there', "@Component({ host: { '[attr.data-tone]': 'tone()' } }) class A {}"],
  ])('fail the test when they cannot be read: %s', (_, source) => {
    expect(unstyledVariants(source, '')).toEqual(['data-tone: the values of "tone" cannot be read']);
  });
});

describe('the variables of ui an app sets', () => {
  const components = ['.a { color: var(--ui-button-background, red); }'];

  it('are read by a component', () => {
    expect(variablesNobodyReads(['p { --ui-button-background: red; }'], components)).toEqual([]);
  });

  it('may not be unknown', () => {
    expect(variablesNobodyReads(['p { --ui-unknown-color: red; }'], components)).toEqual(['--ui-unknown-color']);
  });

  it('are not the ones of a comment, nor the ones the app does not set', () => {
    expect(variablesNobodyReads(['/* --ui-unknown-color: red; */ p { color: var(--ui-other-color); }'], components)).toEqual([]);
  });

  it('are not read by a comment of a component', () => {
    expect(variablesNobodyReads(['p { --ui-ghost-color: red; }'], ['/* var(--ui-ghost-color) */ .a {}'])).toEqual(['--ui-ghost-color']);
  });

  it('are not the ones of a longer name', () => {
    expect(variablesNobodyReads(['p { --app--ui-x: red; }'], components)).toEqual([]);
  });
});

describe('the variables of a component', () => {
  const button = "@Component({ selector: 'button[uiButton], a[uiButton]' }) class Button {}";

  it.each([
    ['an element', "selector: 'ui-empty-state'", '.a { color: var(--ui-empty-state-heading-color); }'],
    ['an attribute', "selector: '[uiCard]'", '.a { color: var(--ui-card-color); }'],
    ['a camel-cased attribute', "selector: 'input[uiFieldControl]'", '.a { color: var(--ui-field-control-color); }'],
    ['a state before the property', button, '.a { color: var(--ui-button-hover-background, red); }'],
    ['a state first, with a property of two words', button, '.a { color: var(--ui-button-invalid-border-color, red); }'],
  ])('start with the name of the component, and a state comes right after it: %s', (_, source, css) => {
    expect(misnamedVariables(source, css)).toEqual([]);
  });

  it('may not carry the name of another component', () => {
    expect(misnamedVariables(button, '.a { color: var(--ui-card-color, red); }')).toEqual(['--ui-card-color']);
  });

  it('may not carry only the start of the name', () => {
    expect(misnamedVariables(button, '.a { color: var(--ui-buttons-color, red); }')).toEqual(['--ui-buttons-color']);
  });

  it.each(['hover', 'disabled', 'invalid', 'focus', 'pressed'])('may not put the state "%s" after the property', (state) => {
    const variable = `--ui-button-border-color-${state}`;
    expect(misnamedVariables(button, `.a { color: var(${variable}, red); }`)).toEqual([variable]);
  });

  it('may not carry a state alone', () => {
    expect(misnamedVariables(button, '.a { color: var(--ui-button-hover, red); }')).toEqual(['--ui-button-hover']);
  });

  it('are not the ones of a comment', () => {
    expect(misnamedVariables(button, '/* var(--ui-card-color) */ .a {}')).toEqual([]);
  });

  it('are still read between two comments', () => {
    expect(misnamedVariables(button, '/* a */ .x { color: var(--ui-card-color); } /* b */')).toEqual(['--ui-card-color']);
  });

  it('are not the ones of a second comment', () => {
    expect(misnamedVariables(button, '/* a */ .x {} /* var(--ui-card-color) */')).toEqual([]);
  });

  it('start with the name of the first selector', () => {
    const source = "selector: 'ui-foo, [uiBar]'";
    expect(misnamedVariables(source, '.a { color: var(--ui-foo-color); }')).toEqual([]);
    expect(misnamedVariables(source, '.a { color: var(--ui-bar-color); }')).toEqual(['--ui-bar-color']);
  });

  it.each([
    ['no selector', '@Component({}) class A {}'],
    ['a selector with no ui name', "@Component({ selector: 'app-root' }) class A {}"],
  ])('fail the test when the name cannot be read: %s', (_, source) => {
    expect(misnamedVariables(source, '')).toEqual(['the name of the component cannot be read from its selector']);
  });
});

describe('the components of ui', () => {
  const stylesheets = globSync('packages/ui/src/*/*.css', { cwd: workspace }).toSorted();

  it('have stylesheets to check', () => {
    expect(stylesheets.length).toBeGreaterThan(0);
  });

  it.each(stylesheets)('style every value of a variant: %s', (stylesheet) => {
    const source = path.join(workspace, stylesheet.replace(/\.css$/, '.ts'));
    expect(unstyledVariants(readFileSync(source, 'utf8'), read(stylesheet))).toEqual([]);
  });

  it.each(stylesheets)('name their variables after their selector: %s', (stylesheet) => {
    const source = path.join(workspace, stylesheet.replace(/\.css$/, '.ts'));
    expect(misnamedVariables(readFileSync(source, 'utf8'), read(stylesheet))).toEqual([]);
  });

  it('read every --ui-* variable an app sets', () => {
    const apps = globSync('apps/*/src/**/*.css', { cwd: workspace });
    expect(apps.length).toBeGreaterThan(0);
    expect(variablesNobodyReads(apps.map(read), stylesheets.map(read))).toEqual([]);
  });
});
