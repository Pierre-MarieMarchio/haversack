const HEX_COLOUR = /^#[0-9a-f]{6}$/i;

function linearChannel(hex: string): number {
  const value = Number.parseInt(hex, 16) / 255;
  return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
}

function luminance(colour: string): number {
  if (!HEX_COLOUR.test(colour)) {
    throw new Error(`"${colour}" is not a six-digit hex colour, so its contrast cannot be computed.`);
  }

  return (
    0.2126 * linearChannel(colour.slice(1, 3)) +
    0.7152 * linearChannel(colour.slice(3, 5)) +
    0.0722 * linearChannel(colour.slice(5, 7))
  );
}

/** https://www.w3.org/TR/WCAG22/#dfn-contrast-ratio */
export function contrast(one: string, other: string): number {
  const [darker, lighter] = [luminance(one), luminance(other)].sort((a, b) => a - b) as [number, number];
  return (lighter + 0.05) / (darker + 0.05);
}
