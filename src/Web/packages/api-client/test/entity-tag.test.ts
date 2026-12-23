import { describe, expect, it } from 'vitest';
import { entityTag } from '../src/index.ts';

function tagged(tag: string): Response {
  return new Response(null, { headers: { ETag: tag } });
}

describe('entityTag', () => {
  it('gives a strong tag as it is', () => {
    expect(entityTag(tagged('"AAAABw"'))).toBe('"AAAABw"');
  });

  it('gives the strong form of a tag a proxy weakened', () => {
    expect(entityTag(tagged('W/"AAAABw"'))).toBe('"AAAABw"');
  });

  it('gives nothing for a response without a tag', () => {
    expect(entityTag(new Response(null))).toBeUndefined();
  });
});
