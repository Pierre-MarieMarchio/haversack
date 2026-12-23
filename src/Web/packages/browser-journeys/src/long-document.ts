/** The long set of `docs/reference/dossier-projet/ecoconception/mesures.md`: invented notes of a game, the same at each run. */

interface TextNode {
  readonly type: 'text';
  readonly text: string;
  readonly marks?: readonly { readonly type: 'bold' | 'italic' }[];
}

export type PageNode =
  | { readonly type: 'heading'; readonly attrs: { readonly level: 1 }; readonly content: readonly TextNode[] }
  | { readonly type: 'paragraph'; readonly content: readonly TextNode[] }
  | { readonly type: 'bulletList'; readonly content: readonly { readonly type: 'listItem'; readonly content: readonly PageNode[] }[] };

const vocabulary = (
  'le la les un une des de du dans sur sous vers avec sans pour mais puis quand encore toujours déjà ' +
  'marais brume lanterne clef tour pont barque passeur gardienne meunier héraut cartographe orage crue ' +
  'relique serment dette rumeur piste indice témoin veillée auberge grenier crypte verger falaise sentier ' +
  'ancien discret humide éteint fêlé scellé oublié promis menacé caché ' +
  'cherche trouve cache ouvre ferme guette raconte refuse promet traverse remonte écoute'
).split(' ');

const wordsPerPage = 500;
const headingWords = 3;
const itemWords = 11;
const itemCount = 7;
const paragraphCount = 4;
const paragraphWords = (wordsPerPage - headingWords - itemWords * itemCount) / paragraphCount;

/** A linear congruential generator: fictive text needs no better, and the same seed writes the same page. */
function wordsFrom(seed: number): (count: number) => string {
  let state = seed;
  return (count) =>
    Array.from({ length: count }, () => {
      state = (state * 1_103_515_245 + 12_345) % 2_147_483_648;
      return vocabulary[Math.floor(state / 65_536) % vocabulary.length] ?? '';
    }).join(' ');
}

const text = (value: string): TextNode => ({ type: 'text', text: value });

const paragraph = (...content: TextNode[]): PageNode => ({ type: 'paragraph', content });

function page(number: number): readonly PageNode[] {
  const words = wordsFrom(number);
  const marked = (type: 'bold' | 'italic'): TextNode => ({ ...text(words(2)), marks: [{ type }] });
  const plain = (): PageNode => paragraph(text(`${words(paragraphWords)}.`));

  return [
    { type: 'heading', attrs: { level: 1 }, content: [text(`Séance ${String(number)}, ${words(1)}`)] },
    paragraph(text(`${words(40)} `), marked('bold'), text(` ${words(40)} `), marked('italic'), text(` ${words(paragraphWords - 84)}.`)),
    {
      type: 'bulletList',
      content: Array.from({ length: itemCount }, () => ({ type: 'listItem', content: [paragraph(text(words(itemWords)))] })),
    },
    ...Array.from({ length: paragraphCount - 1 }, plain),
  ];
}

export function longDocument(pages: number): readonly PageNode[] {
  return Array.from({ length: pages }, (_, index) => page(index + 1)).flat();
}

/** As the server measures a content: its JSON as received, in UTF-8. */
export const bytesOf = (content: unknown): number => Buffer.byteLength(JSON.stringify(content));

export function documentOfAtMost(bytes: number): readonly PageNode[] {
  const nodes: PageNode[] = [];
  let size = bytesOf(nodes);
  for (let number = 1; ; number++) {
    for (const node of page(number)) {
      // One comma between two nodes.
      size += bytesOf(node) + 1;
      if (size > bytes) {
        return nodes;
      }
      nodes.push(node);
    }
  }
}
