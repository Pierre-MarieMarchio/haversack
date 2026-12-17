import { stableTotal, type Tone } from './stability';

export const total = stableTotal();

export function label(tone: Tone): string {
  switch (tone) {
    case 'neutral':
      return 'Neutral';
    case 'danger':
      return 'Danger';
  }
}
