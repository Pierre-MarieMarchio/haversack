import { expect, type Page } from '@playwright/test';
import type { Account } from './account.ts';
import { app } from './apps.ts';

export async function createDocument(page: Page, account: Account, spaceId: string, folderId: string, title: string): Promise<string> {
  const headers = { Authorization: `Bearer ${account.accessToken}` };
  const created = await page.request.post(`${app('App').origin}/api/v1/spaces/${spaceId}/documents`, {
    headers,
    data: { folderId, title },
  });
  expect(created.status(), await created.text()).toBe(201);
  return ((await created.json()) as { id: string }).id;
}
