import { longDate } from './date.rules';

describe('longDate', () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it.each([
    ['fr', 'Europe/Paris', '24 décembre 2026'],
    ['fr', 'America/Montreal', '23 décembre 2026'],
    ['en', 'Europe/Paris', 'December 24, 2026'],
  ])('writes an instant in full, in %s, as the day it was in %s', (locale, timeZone, expected) => {
    vi.stubEnv('TZ', timeZone);

    expect(longDate('2026-12-23T23:30:00Z', locale)).toBe(expected);
  });
});
