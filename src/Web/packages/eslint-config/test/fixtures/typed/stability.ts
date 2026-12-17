/** @experimental */
export function experimentalTotal(): number {
  return 1;
}

/** @developerPreview */
export function previewTotal(): number {
  return 2;
}

export function stableTotal(): number {
  return 3;
}

export type Tone = 'neutral' | 'danger';
