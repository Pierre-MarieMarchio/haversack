import { randomUUID } from 'node:crypto';
import { findProjectRoot, stackOrigin } from '@haversack/browser-smoke/apps';
import { test as base, expect, type APIRequestContext } from '@playwright/test';
import { app } from './apps.ts';

/** An account of one test alone: two tests sharing a session would turn the same token, which the API reads as theft. */
export interface Account {
  readonly email: string;
  readonly password: string;
  readonly accessToken: string;
}

const password = 'Str0ng!Passw0rd';
const mailpit = stackOrigin(findProjectRoot(import.meta.dirname), process.env, 'MAILPIT_UI_PORT');
const auth = `${app('App').origin}/api/v1/auth`;

interface Found {
  messages: { ID: string }[];
}

// No account exists until the address is proven, so the code is read from the mail the API sends, as a person reads it.
async function registrationCode(request: APIRequestContext, email: string): Promise<string> {
  let code = '';
  await expect(async () => {
    const found = (await (await request.get(`${mailpit}/api/v1/search`, { params: { query: `to:"${email}"` } })).json()) as Found;
    const first = found.messages[0];
    expect(first, `no registration code reached ${email}`).toBeDefined();
    const { HTML } = (await (await request.get(`${mailpit}/api/v1/message/${first?.ID ?? ''}`)).json()) as { HTML: string };
    code = /class="code">\s*([0-9]+)\s*</.exec(HTML)?.[1] ?? '';
    expect(code, `the mail to ${email} holds no code`).not.toBe('');
  }).toPass();
  return code;
}

/** Registers and confirms an account through the App's relay. Confirming signs it in: `request` then holds its session cookie. */
export async function createAccount(request: APIRequestContext): Promise<Account> {
  const email = `journey-${randomUUID()}@localhost`;
  const registered = await request.post(`${auth}/register`, { data: { email, password } });
  expect(registered.status(), await registered.text()).toBe(202);
  const { registrationId } = (await registered.json()) as { registrationId: string };

  const code = await registrationCode(request, email);
  const verified = await request.post(`${auth}/register/verify`, {
    data: { registrationId, code },
    headers: { 'X-Refresh-Token-Mode': 'cookie' },
  });
  expect(verified.status(), await verified.text()).toBe(200);
  const { tokens } = (await verified.json()) as { tokens: { accessToken: string } };

  return { email, password, accessToken: tokens.accessToken };
}

/** Each test that asks for it gets an account of its own, whose session cookie the browser holds. */
export const test = base.extend<{ account: Account }>({
  account: async ({ page }, use) => {
    await use(await createAccount(page.request));
  },
});

export { expect };
