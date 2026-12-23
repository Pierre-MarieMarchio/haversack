import type { Locator } from '@playwright/test';

export async function boxOf(target: Locator) {
  const box = await target.boundingBox();
  if (box === null) {
    throw new Error(`${target.toString()} has no box`);
  }
  return box;
}
