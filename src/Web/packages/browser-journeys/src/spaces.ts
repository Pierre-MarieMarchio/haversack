import { expect, type Page } from '@playwright/test';
import type { Account } from './account.ts';
import { app } from './apps.ts';

export async function createSpace(page: Page, account: Account, name: string, type: 'CAMPAIGN' | 'ONE_SHOT'): Promise<string> {
  const headers = { Authorization: `Bearer ${account.accessToken}` };
  const created = await page.request.post(`${app('App').origin}/api/v1/spaces`, { headers, data: { name, type } });
  expect(created.status(), await created.text()).toBe(201);
  return ((await created.json()) as { id: string }).id;
}
