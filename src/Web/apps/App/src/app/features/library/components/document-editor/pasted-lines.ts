// U+2028 stands for a line break until the line is split there.
export const lineBreak = '\u2028';

// What stays a block for ProseMirror to read: whatever else a browser lays out as one is made a div.
const blocks = 'body, div, h1, h2, h3, h4, h5, h6, li, ol, p, pre, ul';

const blockTags =
  'address, article, aside, blockquote, caption, center, col, colgroup, dd, details, dialog, dir, dl, dt, fieldset, ' +
  'figcaption, figure, footer, form, header, hgroup, hr, legend, main, menu, nav, search, section, summary, table, ' +
  'tbody, td, tfoot, th, thead, tr';

// What text-schema reads as a title: h1 and h2, and the h3 a title of level 2 is copied as.
const titles = 'h1, h2, h3[data-level="2"]';

// Between the tags of these, blanks only lay the source out.
const listsAndTables = 'ul, ol, table, colgroup, thead, tbody, tfoot, tr';

// HTML's own blanks only: a hard space fills a line.
const blank = /^[ \t\n\f\r]*$/;

/** The nearest `white-space` written on the way up decides, as on the page the text comes from. */
function keepsLineBreaks(element: Element | null): boolean {
  if (element === null) {
    return false;
  }

  const written = element instanceof HTMLElement ? element.style.whiteSpace : '';
  if (written !== '' && written !== 'inherit') {
    return /^(pre|break-spaces)/.test(written);
  }

  return element.tagName === 'PRE' || keepsLineBreaks(element.parentElement);
}

function breakPreformattedLines(pasted: Document): void {
  const walker = pasted.createTreeWalker(pasted.body, NodeFilter.SHOW_TEXT);
  const texts: Text[] = [];
  while (walker.nextNode() !== null) {
    texts.push(walker.currentNode as Text);
  }

  for (const text of texts.filter((candidate) => keepsLineBreaks(candidate.parentElement))) {
    // Not even left there: ProseMirror would make items and paragraphs of them.
    if (text.parentElement?.matches(listsAndTables) === true && blank.test(text.data)) {
      text.remove();
      continue;
    }
    // One line at a time: the lines of a long text, spread into one call, overflow the stack.
    for (const [index, line] of text.data.split('\n').entries()) {
      if (index > 0) {
        text.before(pasted.createElement('br'));
      }
      text.before(line);
    }
    text.remove();
  }
}

const hasABlockChild = (element: Element) => [...element.children].some((child) => child.matches(blocks));

function isLaidOutAsABlock(element: HTMLElement): boolean {
  const display = element.style.display;
  const isAnItem = /flex|grid/.test(element.parentElement?.style.display ?? '');

  return (
    isAnItem ||
    (display === '' ? element.matches(blockTags) : /^(block|flex|grid|list-item|table|flow-root)/.test(display))
  );
}

function makeDiv(element: HTMLElement): void {
  const div = element.ownerDocument.createElement('div');
  div.setAttribute('style', element.getAttribute('style') ?? '');
  // An inline element stays, inside its div: it may carry the bold or the italic.
  const held = element.matches(`p, ${titles}, ${blockTags}`) ? [...element.childNodes] : [element];
  element.replaceWith(div);
  for (const node of held) {
    div.append(node);
  }
}

/** As a browser does with an inline element around blocks: it goes down to what each of them holds. */
function pushDown(inline: Element, parent: Element): void {
  for (const node of [...parent.childNodes]) {
    if (node instanceof Element && node.matches(blocks)) {
      pushDown(inline, node);
    } else if (!isUnseen(node)) {
      const around = inline.cloneNode(false) as Element;
      node.replaceWith(around);
      around.append(node);
    }
  }
}

// What the editor reads of an inline element: a mark, or blanks to keep.
const isRead = ({ tagName, style }: HTMLElement) =>
  /^(B|STRONG|I|EM)$/.test(tagName) ||
  `${style.fontWeight}${style.fontStyle}` !== '' ||
  style.whiteSpace.startsWith('pre');

function takeApart(inline: HTMLElement): void {
  // Only what is read is copied around the content of each block: copying every level of nested elements would freeze
  // the page.
  if (isRead(inline)) {
    pushDown(inline, inline);
  }
  while (inline.firstChild !== null) {
    inline.before(inline.firstChild);
  }
  inline.remove();
}

function makeDivs(pasted: Document): void {
  // From the inside out: an element holds a block once that block is a div.
  for (const element of [...pasted.body.querySelectorAll<HTMLElement>(':not(br)')].reverse()) {
    // A cell shares its line with its row: with nothing written in it, it adds none.
    if (element.matches('td, th') && blank.test(element.textContent)) {
      element.replaceChildren();
    }
    const isABlock = element.matches(blocks);
    // Parsed again, a paragraph is cut in two by the block it holds, or by the title its line is made.
    const isCutInTwo = element.tagName === 'P' && (element.querySelector(blocks) ?? element.closest(titles)) !== null;
    if (isCutInTwo || (!isABlock && isLaidOutAsABlock(element))) {
      makeDiv(element);
    }
    if (!isABlock && element.isConnected && hasABlockChild(element)) {
      takeApart(element);
    }
  }
}

// A blank, a comment, or an inline element that holds no more than these.
function isUnseen(node: ChildNode): boolean {
  if (node instanceof Element) {
    return !node.matches(`br, ${blocks}`) && [...node.childNodes].every(isUnseen);
  }

  return node.nodeType !== Node.TEXT_NODE || blank.test(node.textContent ?? '');
}

/** Past the end of the inline elements around the node; null at the edge of its block. */
function shownBeside(node: ChildNode, side: 'previousSibling' | 'nextSibling'): ChildNode | null {
  let beside = node[side];
  while (beside !== null && isUnseen(beside)) {
    beside = beside[side];
  }
  const parent = node.parentElement;

  return beside === null && parent !== null && !parent.matches(blocks) ? shownBeside(parent, side) : beside;
}

/** As a browser does beside a block: each run of inline content is put in a block of its own. */
function giveEveryLineItsBlock(pasted: Document): void {
  for (const block of [pasted.body, ...pasted.body.querySelectorAll(blocks)]) {
    if (!hasABlockChild(block)) {
      continue;
    }
    let line: HTMLElement | undefined;
    for (const node of [...block.childNodes]) {
      if (node instanceof Element && node.matches(blocks)) {
        line = undefined;
      } else if (line !== undefined) {
        line.append(node);
      } else if (!isUnseen(node)) {
        line = pasted.createElement('div');
        node.replaceWith(line);
        line.append(node);
      }
    }
  }
}

/** A title holds text alone: each of its lines is made one. A list item cannot start with one, so a list stays. */
function titleEveryLine(pasted: Document): void {
  for (const line of pasted.querySelectorAll(blocks)) {
    const around = line.parentElement?.closest(`li, ol, ul, ${titles}`);
    const isText = !line.matches(`li, ol, ul, ${titles}`) && !hasABlockChild(line) && !blank.test(line.textContent);
    if (isText && around?.matches(titles) === true) {
      const title = around.cloneNode(false) as Element;
      while (line.firstChild !== null) {
        title.append(line.firstChild);
      }
      line.append(title);
    }
  }
  for (const title of pasted.querySelectorAll<HTMLElement>(titles)) {
    if (hasABlockChild(title)) {
      makeDiv(title);
    }
  }
}

/** ProseMirror drops a line break it has no node for: each is made here what the page it comes from shows. */
export function withLines(html: string): string {
  const pasted = new DOMParser().parseFromString(html, 'text/html');
  breakPreformattedLines(pasted);
  makeDivs(pasted);
  for (const br of pasted.querySelectorAll('br')) {
    const sides = [shownBeside(br, 'previousSibling'), shownBeside(br, 'nextSibling')];
    // Chromium adds one of its own to a copy, and two paragraphs are spaced already.
    if (br.matches('.Apple-interchange-newline') || sides.every((side) => side?.nodeName === 'P')) {
      br.remove();
    }
  }
  giveEveryLineItsBlock(pasted);
  for (const br of pasted.querySelectorAll('br')) {
    if (shownBeside(br, 'nextSibling') !== null) {
      br.replaceWith(lineBreak);
      continue;
    }
    // Alone on its line, it shows one. A paragraph or a title is one without it, and a list must not gain an item.
    const block = br.closest(blocks);
    if (shownBeside(br, 'previousSibling') === null && block?.matches('p, h1, h2, ul > div, ol > div') === false) {
      // Nothing else in there is shown, and ProseMirror would make a second line of a blank beside the empty one.
      block.replaceChildren(pasted.createElement('p'));
    } else {
      // Left in place, ProseMirror would read a space after preformatted text.
      br.remove();
    }
  }
  titleEveryLine(pasted);

  return pasted.body.innerHTML;
}
