let last = 0;

/** HTML links a label, a hint or a title to its element by an id, which must be unique in the page. */
export function uniqueId(prefix: string): string {
  last += 1;
  return `${prefix}-${String(last)}`;
}
