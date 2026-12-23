import { limitReachedMessage } from './limit-reached-message';

describe('limitReachedMessage', () => {
  it.each([3, 5])('says that the limit of %i active campaigns or one-shots is reached', (limit) => {
    expect(limitReachedMessage(limit)).toBe(
      `La limite de ${String(limit)} campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour l'instant.`,
    );
  });
});
