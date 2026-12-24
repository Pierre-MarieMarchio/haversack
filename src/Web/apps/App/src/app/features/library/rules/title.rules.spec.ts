import { isSameTitle, titleProblemOf } from './title.rules';

describe('titleProblemOf', () => {
  it.each([
    ['', 'missing'],
    ['   ', 'missing'],
    ['a'.repeat(501), 'tooLong'],
  ] as const)('refuses %o as %s', (title, problem) => {
    expect(titleProblemOf(title)).toBe(problem);
  });

  it.each(['a', 'a'.repeat(500), `  ${'a'.repeat(500)}  `])('accepts %o, counted without its outer spaces', (title) => {
    expect(titleProblemOf(title)).toBeNull();
  });
});

describe('isSameTitle', () => {
  it('compares two titles without their outer spaces', () => {
    expect(isSameTitle(' Aria ', 'Aria')).toBe(true);
    expect(isSameTitle('Aria la Grise', 'Aria')).toBe(false);
  });
});
