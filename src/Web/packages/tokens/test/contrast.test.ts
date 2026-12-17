import { describe, expect, it } from 'vitest';
import { contrast } from './contrast.ts';
import { readThemes, readTokens, type Variables } from './stylesheet.ts';

const TEXT_MINIMUM = 4.5;
const CONTROL_MINIMUM = 3;

interface Pair {
  front: string;
  back: string;
  minimum: number;
}

function fillsUnder(role: string, roles: readonly string[]): string[] {
  const fill = role.replace(/^on-/, 'fill-');
  const fills = roles.filter((back) => back === fill || back.startsWith(`${fill}-`));
  if (fills.length === 0) throw new Error(`The role "${role}" has no "${fill}" under it.`);
  return fills;
}

function pairsOf(role: string, roles: readonly string[]): Pair[] {
  const kind = role.split('-', 1)[0];
  const onEverySurface = (minimum: number) =>
    roles.filter((back) => back.startsWith('surface-')).map((back) => ({ front: role, back, minimum }));

  switch (kind) {
    case 'text':
      return onEverySurface(TEXT_MINIMUM);
    case 'fill':
    case 'outline':
      return onEverySurface(CONTROL_MINIMUM);
    case 'on':
      return fillsUnder(role, roles).map((back) => ({ front: role, back, minimum: TEXT_MINIMUM }));
    case 'surface':
    case 'separator':
    case 'backdrop':
      return [];
    default:
      throw new Error(`No contrast rule covers the role "${role}": start its name with a known kind.`);
  }
}

function colourOf(theme: Variables, role: string): string {
  const colour = theme.get(role);
  if (colour === undefined) throw new Error(`The role "${role}" does not exist.`);
  return colour;
}

const themes = readThemes(readTokens());

describe('contrast', () => {
  it('matches the ratios WCAG gives', () => {
    expect(contrast('#000000', '#ffffff')).toBeCloseTo(21, 5);
    expect(contrast('#a39a86', '#fbfaf6')).toBeCloseTo(2.67, 2);
  });
});

describe('themes', () => {
  it('give a colour to the same roles', () => {
    expect([...themes.dark.keys()].sort()).toEqual([...themes.light.keys()].sort());
  });
});

describe.each(Object.entries(themes))('%s theme', (_, theme) => {
  const roles = [...theme.keys()];
  const pairs = roles.flatMap((role) => pairsOf(role, roles));

  it('has text and surfaces to compare', () => {
    expect(pairs.length).toBeGreaterThan(0);
  });

  it.each(pairs)('$front on $back reaches $minimum', ({ front, back, minimum }) => {
    expect(contrast(colourOf(theme, front), colourOf(theme, back))).toBeGreaterThanOrEqual(minimum);
  });
});
