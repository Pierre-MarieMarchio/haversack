import path from 'node:path';
import angular from 'angular-eslint';
import { defineConfig, globalIgnores } from 'eslint/config';
import { typescriptConfig } from './index.js';
import { folderBoundaries } from './rules/folder-boundaries.js';

const experimentalResource = {
  group: ['@ngrx/signals/resource'],
  message: 'This entry is experimental: see docs/architecture/front.md.',
};

const apiClientOutsideAdapter = {
  group: ['@haversack/api-client', '@haversack/api-client/*'],
  message: 'A store passes through a port, and only an online adapter calls the API: see "Les données" in docs/architecture/front.md.',
};

const translatedTemplates = {
  files: ['src/app/**/*.html'],
  ignores: ['**/*.spec.ts/**'],
  rules: {
    '@angular-eslint/template/i18n': [
      'error',
      // The inputs of ui that choose a look, and hold no text.
      { checkId: false, ignoreAttributes: ['variant', 'tone', 'layout'] },
    ],
  },
};

function angularConfig(rootDir, prefix) {
  return defineConfig(
    globalIgnores(['dist/', 'coverage/', '.angular/']),
    { files: ['**/*.ts', '**/*.js', '**/*.mjs'], extends: [typescriptConfig(rootDir)] },
    {
      files: ['**/*.ts'],
      extends: [angular.configs.tsRecommended],
      processor: angular.processInlineTemplates,
      rules: {
        // An attribute dresses a native element, such as button[uiButton].
        '@angular-eslint/component-selector': [
          'error',
          [
            { type: 'element', prefix, style: 'kebab-case' },
            { type: 'attribute', prefix, style: 'camelCase' },
          ],
        ],
        '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix, style: 'camelCase' }],
        // A component with no state is an empty class under its decorator.
        '@typescript-eslint/no-extraneous-class': ['error', { allowWithDecorator: true }],
        '@angular-eslint/prefer-signals': 'error',
        '@angular-eslint/prefer-output-emitter-ref': 'error',
        '@angular-eslint/prefer-host-metadata-property': 'error',
        '@angular-eslint/prefer-on-push-component-change-detection': 'error',
        // Stylelint reads stylesheets only, so a style written elsewhere would escape it.
        '@angular-eslint/component-max-inline-declarations': ['error', { styles: 0, template: 20, animations: 20 }],
        'no-restricted-imports': ['error', { patterns: [experimentalResource] }],
        // docs/architecture/front.md asks for the latest stable Angular, and never an API marked experimental.
        '@angular-eslint/no-experimental': 'error',
        '@angular-eslint/no-developer-preview': 'error',
        // What follows compiles and is a mistake each time.
        '@angular-eslint/no-uncalled-signals': 'error',
        '@angular-eslint/reactive-context-must-read-signal': 'error',
        '@angular-eslint/computed-must-return': 'error',
        '@angular-eslint/no-async-lifecycle-method': 'error',
        '@angular-eslint/no-implicit-take-until-destroyed': 'error',
        '@typescript-eslint/switch-exhaustiveness-check': 'error',
      },
    },
    {
      files: ['**/*.html'],
      extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
      rules: {
        '@angular-eslint/template/no-inline-styles': 'error',
      },
    },
  );
}

export function appConfig(rootDir) {
  return defineConfig(
    angularConfig(rootDir, 'app'),
    translatedTemplates,
    {
      files: ['src/app/**/*.ts'],
      plugins: { haversack: { rules: { 'folder-boundaries': folderBoundaries } } },
      rules: {
        'haversack/folder-boundaries': ['error', { appFolder: path.join(rootDir, 'src', 'app') }],
      },
    },
    {
      files: ['src/app/**/*.ts'],
      ignores: ['src/app/core/session/online/**'],
      rules: {
        // This block replaces the one of angularConfig, so it repeats its pattern.
        'no-restricted-imports': ['error', { patterns: [experimentalResource, apiClientOutsideAdapter] }],
      },
    },
  );
}

export function uiConfig(rootDir) {
  return defineConfig(angularConfig(rootDir, 'ui'), {
    files: ['src/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            { group: ['@ngrx/*'], message: 'A component of ui knows no store: pass it a value.' },
            { group: ['@haversack/api-client', '@haversack/api-client/*', '@angular/common/http'], message: 'A component of ui never calls the API.' },
          ],
        },
      ],
      'no-restricted-globals': ['error', { name: 'fetch', message: 'A component of ui never calls the API.' }],
    },
  });
}
