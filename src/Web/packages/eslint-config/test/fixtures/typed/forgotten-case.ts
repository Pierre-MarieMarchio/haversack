import type { Tone } from './stability';

export function label(tone: Tone): string {
  switch (tone) {
    case 'neutral':
      return 'Neutral';
  }

  return 'Unknown';
}
