import path from 'node:path';

const allowedLayers = new Map([
  ['pages', ['features', 'shared', 'core']],
  ['features', ['shared', 'core']],
  ['shared', ['shared', 'core']],
  ['core', ['core']],
]);

function locate(appFolder, file) {
  const [layer, subject] = path.relative(appFolder, file).split(path.sep);
  return { layer, subject };
}

function isInside(folder, file) {
  return !path.relative(folder, file).startsWith('..');
}

function isAllowed(from, to) {
  if (from.layer === to.layer && from.subject === to.subject) return true;
  return allowedLayers.get(from.layer).includes(to.layer);
}

/** Resolves each relative import, since "../spaces/x" does not say that it leaves a feature. */
export const folderBoundaries = {
  meta: {
    type: 'problem',
    schema: [{ type: 'object', properties: { appFolder: { type: 'string' } }, required: ['appFolder'], additionalProperties: false }],
    messages: {
      crossed: '{{from}} may import only {{allowed}} and its own files: move what is shared down, or assemble it in a page.',
      testing: 'Only a spec, or src/testing itself, imports src/testing: see docs/architecture/front.md.',
    },
  },
  create(context) {
    const [{ appFolder }] = context.options;
    const from = locate(appFolder, context.filename);
    const testingFolder = path.join(appFolder, '..', 'testing');
    const mayImportTesting = context.filename.endsWith('.spec.ts') || isInside(testingFolder, context.filename);

    function check(node) {
      const specifier = node.source?.value;
      if (typeof specifier !== 'string' || !specifier.startsWith('.')) return;

      const target = path.resolve(path.dirname(context.filename), specifier);
      if (isInside(testingFolder, target)) {
        if (!mayImportTesting) context.report({ node: node.source, messageId: 'testing' });
        return;
      }
      if (!allowedLayers.has(from.layer)) return;

      const to = locate(appFolder, target);
      if (isAllowed(from, to)) return;

      context.report({
        node: node.source,
        messageId: 'crossed',
        data: { from: `${from.layer}/${from.subject}`, allowed: allowedLayers.get(from.layer).join(', ') },
      });
    }

    return {
      ImportDeclaration: check,
      ImportExpression: check,
      ExportAllDeclaration: check,
      ExportNamedDeclaration: check,
    };
  },
};
