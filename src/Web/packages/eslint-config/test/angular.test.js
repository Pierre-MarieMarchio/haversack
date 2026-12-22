import path from 'node:path';
import { ESLint } from 'eslint';
import tseslint from 'typescript-eslint';
import { describe, expect, it } from 'vitest';
import { appConfig } from '../angular.js';

const workspace = path.resolve(import.meta.dirname, '../../..');
const typedFixtures = path.join(import.meta.dirname, 'fixtures', 'typed');

const typeAwareAngularRules = [
  '@angular-eslint/no-experimental',
  '@angular-eslint/no-developer-preview',
  '@angular-eslint/no-uncalled-signals',
  '@angular-eslint/reactive-context-must-read-signal',
];

/** Lints with the project's own configuration; type-aware rules are off, since the file exists only here. */
async function brokenRules(folder, file, code) {
  const withoutTypes = [
    tseslint.configs.disableTypeChecked,
    { rules: Object.fromEntries(typeAwareAngularRules.map((rule) => [rule, 'off'])) },
  ];
  const eslint = new ESLint({ cwd: path.join(workspace, folder), overrideConfig: withoutTypes });
  const results = await eslint.lintText(code, { filePath: path.join(workspace, folder, file) });
  return results.flatMap((result) => result.messages).map((message) => message.ruleId ?? message.message);
}

/** Lints a file of test/fixtures/typed, which has types, with the rules an app gets. */
async function brokenTypedRules(file) {
  const eslint = new ESLint({ cwd: typedFixtures, overrideConfigFile: true, overrideConfig: appConfig(typedFixtures) });
  const results = await eslint.lintFiles([file]);
  return results.flatMap((result) => result.messages).map((message) => message.ruleId ?? message.message);
}

const boundaries = 'haversack/folder-boundaries';
const imports = 'no-restricted-imports';

describe.each(['apps/App', 'apps/Landing'])('the folders of %s', (app) => {
  it.each([
    ['another feature', 'features/library/list.ts', "import '../spaces/store';"],
    ['another feature, loaded later', 'features/library/list.ts', "void import('../spaces/store');"],
    ['another feature, exported again', 'features/library/list.ts', "export * from '../spaces/store';"],
    ['a page from a feature', 'features/library/list.ts', "import '../../pages/home/home';"],
    ['the root of the app from a feature', 'features/library/list.ts', "import '../../app.routes';"],
    ['another page', 'pages/home/home.ts', "import '../profile/profile';"],
    ['a feature from shared', 'shared/title.ts', "import '../features/spaces/store';"],
    ['shared from core', 'core/session.ts', "import '../shared/title';"],
  ])('refuse %s', async (_, file, code) => {
    expect(await brokenRules(app, `src/app/${file}`, code)).toEqual([boundaries]);
  });

  it.each([
    ['its own files from a feature', 'features/library/ui/list.ts', "import '../store';"],
    ['shared and core from a feature', 'features/library/list.ts', "import '../../shared/title';\nimport '../../core/session';"],
    ['a feature from a page', 'pages/home/home.ts', "import '../../features/spaces/store';"],
    ['a page from the routes', 'app.routes.ts', "void import('./pages/home/home');"],
    ['core from core', 'core/session.ts', "import './browser';"],
  ])('accept %s', async (_, file, code) => {
    expect(await brokenRules(app, `src/app/${file}`, code)).toEqual([]);
  });

  it('refuse the experimental entry of SignalStore, and accept the stable one', async () => {
    const file = 'src/app/features/library/store.ts';

    expect(await brokenRules(app, file, "import '@ngrx/signals/resource';")).toEqual([imports]);
    expect(await brokenRules(app, file, "import '@ngrx/signals';\nimport '@ngrx/signals/entities';")).toEqual([]);
  });

  it.each([
    ['a page', 'pages/home/home.ts', "import '@haversack/api-client';"],
    ['a subpath, from a page', 'pages/home/home.ts', "import '@haversack/api-client/server';"],
    ['the session store', 'core/session/stores/session.store.ts', "import '@haversack/api-client';"],
    ['a feature', 'features/library/store.ts', "import '@haversack/api-client';"],
    ['a store of a feature', 'features/library/stores/library.store.ts', "import '@haversack/api-client';"],
    ['a component of a feature', 'features/library/components/list/list.ts', "import '@haversack/api-client';"],
    ['an online folder of core outside the session', 'core/library/online/x.ts', "import '@haversack/api-client';"],
    ['an online folder of shared', 'shared/frame/online/x.ts', "import '@haversack/api-client';"],
    ['an online folder under a role of a feature', 'features/library/stores/online/x.ts', "import '@haversack/api-client';"],
  ])('refuse the API client from %s', async (_, file, code) => {
    expect(await brokenRules(app, `src/app/${file}`, code)).toEqual([imports]);
  });

  it.each([
    ['the online adapter', 'core/session/online/online-session.ts'],
    ['a folder under the online adapter', 'core/session/online/fake/fake-session.ts'],
    ['the online adapter of a feature', 'features/library/online/online-library.ts'],
  ])('accept the API client from %s', async (_, file) => {
    const code = "import '@haversack/api-client';\nimport '@haversack/api-client/server';";

    expect(await brokenRules(app, `src/app/${file}`, code)).toEqual([]);
  });

  it.each([
    ['a spec of core', 'src/app/core/session/stores/session.store.spec.ts', "import '../../../../testing/fake-session';"],
    ['a spec of a page', 'src/app/pages/home/home.spec.ts', "import '../../../testing/fake-session';"],
    ['src/testing itself', 'src/testing/fake-session.ts', "import './fake-browser';"],
  ])('accept src/testing from %s', async (_, file, code) => {
    expect(await brokenRules(app, file, code)).toEqual([]);
  });

  it.each([
    ['a store', 'src/app/core/session/stores/session.store.ts', "import '../../../../testing/fake-session';"],
    ['the configuration of the app', 'src/app/app.config.ts', "import '../testing/fake-session';"],
    ['the entry of the app', 'src/main.ts', "import './testing/fake-session';"],
  ])('refuse src/testing from %s', async (_, file, code) => {
    expect(await brokenRules(app, file, code)).toEqual([boundaries]);
  });

  it.each([
    ['a page', 'pages/home/home.ts'],
    ['the session store', 'core/session/stores/session.store.ts'],
    ['the online adapter', 'core/session/online/online-session.ts'],
  ])('refuse the experimental entry of SignalStore from %s', async (_, file) => {
    expect(await brokenRules(app, `src/app/${file}`, "import '@ngrx/signals/resource';")).toEqual([imports]);
  });

  it('refuse a style that stylelint would not read', async () => {
    const component = "import { Component } from '@angular/core';\n@Component({ selector: 'app-x', template: '', styles: 'p { color: red }' })\nexport class X {}";

    expect(await brokenRules(app, 'src/app/shared/x.ts', component)).toEqual(['@angular-eslint/component-max-inline-declarations']);
    expect(await brokenRules(app, 'src/app/shared/x.html', '<p style="color: red" i18n>x</p>')).toEqual(['@angular-eslint/template/no-inline-styles']);
  });
});

describe.each(['apps/App', 'apps/Landing'])('the texts of %s', (app) => {
  const i18n = '@angular-eslint/template/i18n';

  it.each([
    ['a text', '<p>Bonjour</p>', [i18n]],
    ['a label', '<ui-field label="Nom"></ui-field>', [i18n]],
    ['a marked text', '<p i18n>Bonjour</p>', []],
    ['a marked label', '<ui-field label="Nom" i18n-label layout="inline"></ui-field>', []],
  ])('are marked for translation: %s', async (_, template, rules) => {
    expect(await brokenRules(app, 'src/app/shared/x.html', template)).toEqual(rules);
  });
});

describe('the ui package', () => {
  it.each([
    ['a store', "import '@ngrx/signals';", imports],
    ['a part of a store', "import '@ngrx/signals/entities';", imports],
    ['the API client', "import '@haversack/api-client';", imports],
    ['the HTTP client of Angular', "import '@angular/common/http';", imports],
    ['a call by hand', "void fetch('/api/v1/spaces');", 'no-restricted-globals'],
  ])('refuses %s', async (_, code, rule) => {
    expect(await brokenRules('packages/ui', 'src/field/field.ts', code)).toEqual([rule]);
  });

  it('accepts Angular', async () => {
    expect(await brokenRules('packages/ui', 'src/field/field.ts', "import '@angular/core';")).toEqual([]);
  });
});

describe.each([
  ['apps/App', 'src/app/pages/home/home.ts'],
  ['apps/Landing', 'src/app/app.ts'],
  ['packages/ui', 'src/button/button.ts'],
])('the Angular code of %s', (folder, file) => {
  const error = 2;

  it.each([
    ...typeAwareAngularRules,
    '@angular-eslint/computed-must-return',
    '@angular-eslint/no-async-lifecycle-method',
    '@angular-eslint/no-implicit-take-until-destroyed',
    '@typescript-eslint/switch-exhaustiveness-check',
  ])('is held by %s', async (rule) => {
    const eslint = new ESLint({ cwd: path.join(workspace, folder) });
    const config = await eslint.calculateConfigForFile(path.join(workspace, folder, file));

    expect(config.rules[rule]?.[0]).toBe(error);
  });

  it('refuses a computed value that returns nothing, and a lifecycle method that hides a promise', async () => {
    const computedWithoutValue = "import { computed } from '@angular/core';\nexport const total = computed(() => {});";
    const asyncLifecycle = "import { Component } from '@angular/core';\n@Component({ selector: 'app-x', template: '' })\nexport class X {\n  async ngOnInit(): Promise<void> {\n    await Promise.resolve();\n  }\n}";

    expect(await brokenRules(folder, file, computedWithoutValue)).toContain('@angular-eslint/computed-must-return');
    expect(await brokenRules(folder, file, asyncLifecycle)).toContain('@angular-eslint/no-async-lifecycle-method');
  });
});

describe('the rules that read types', () => {
  it.each([
    ['an API marked experimental', 'experimental.ts', '@angular-eslint/no-experimental'],
    ['an API in developer preview', 'developer-preview.ts', '@angular-eslint/no-developer-preview'],
    ['a switch that forgets a case', 'forgotten-case.ts', '@typescript-eslint/switch-exhaustiveness-check'],
  ])('refuse %s', async (_, file, rule) => {
    expect(await brokenTypedRules(file)).toEqual([rule]);
  });

  it('accept a stable API and a switch that names every case', async () => {
    expect(await brokenTypedRules('accepted.ts')).toEqual([]);
  });
});
