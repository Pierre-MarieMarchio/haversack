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
    },
  },
  create(context) {
    const [{ appFolder }] = context.options;
    const from = locate(appFolder, context.filename);
    if (!allowedLayers.has(from.layer)) return {};

    function check(node) {
      const specifier = node.source?.value;
      if (typeof specifier !== 'string' || !specifier.startsWith('.')) return;

      const to = locate(appFolder, path.resolve(path.dirname(context.filename), specifier));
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
