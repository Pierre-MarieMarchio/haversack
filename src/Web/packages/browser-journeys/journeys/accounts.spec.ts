import { app } from '../src/apps.ts';
import { expect, test } from '../src/account.ts';

const auth = `${app('App').origin}/api/v1/auth`;

test.describe.configure({ mode: 'parallel' });

for (const one of ['first', 'second']) {
  test(`the ${one} of two tests run together has an account and a session of its own`, async ({ page, account }) => {
    const cookies = await page.context().cookies(auth);
    expect(cookies.map(({ name }) => name), 'the browser holds no session').toContain('refresh_token');

    const refreshed = await page.request.post(`${auth}/refresh`, { headers: { 'X-Refresh-Token-Mode': 'cookie' } });
    expect(refreshed.status(), await refreshed.text()).toBe(200);

    const asCaller = { headers: { Authorization: `Bearer ${account.accessToken}` } };
    const me = await page.request.get(`${auth}/me`, asCaller);
    expect(((await me.json()) as { email: string }).email).toBe(account.email);
    const sessions = await page.request.get(`${auth}/sessions`, asCaller);
    expect(((await sessions.json()) as { sessions: unknown[] }).sessions, `${account.email} holds another session than its own`).toHaveLength(1);
  });
}
