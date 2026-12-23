import { execFileSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { mkdirSync, writeFileSync } from 'node:fs';
import { arch, platform, release } from 'node:os';
import { join, relative } from 'node:path';
import { chromiumArguments, discoverApps, findProjectRoot } from '@haversack/browser-smoke/apps';
import { chromium, expect, type Browser, type CDPSession, type Locator, type Page } from '@playwright/test';
import { createAccount, type Account } from './account.ts';
import { app } from './apps.ts';
import { bytesOf, documentOfAtMost, longDocument, type PageNode } from './long-document.ts';
import { signInWithKeyboard } from './sign-in.ts';
import { createSpace } from './spaces.ts';
import { editorOf, isContentSave, nextSave } from './writing.ts';

const root = findProjectRoot(import.meta.dirname);
const folder = join(import.meta.dirname, '..', 'measurements');
const { origin } = app('App');

const profiles = [
  { name: 'desktop', processorSlowdown: 1, kilobitsPerSecond: undefined },
  { name: 'slow', processorSlowdown: 4, kilobitsPerSecond: 512 },
];
const limitBytes = 1_048_576;
// Left under the limit for what the keystrokes add.
const margin = 4096;
const keystrokes = 50;
const openings = 3;
const timeout = 120_000;

type Profile = (typeof profiles)[number];

interface Timed {
  strokes: number[];
  sent: number[];
  textShownAt?: number;
  editorShownAt?: number;
}

/**
 * In the page: a keystroke lasts from its event to the first task after the frame that follows it, and the document is
 * shown at the first frame that holds its text, in the reader then in the editor.
 */
function watch(): void {
  const timed: Timed = { strokes: [], sent: [] };
  Object.assign(window, { timed });
  // The browser does not tell the size of a body given to `fetch` as a request.
  const fetched = window.fetch.bind(window);
  window.fetch = async (input, init) => {
    if (input instanceof Request && input.method === 'PUT') {
      timed.sent.push((await input.clone().arrayBuffer()).byteLength);
    }
    return fetched(input, init);
  };
  const afterFrame = (done: () => void): void => {
    requestAnimationFrame(() => {
      const channel = new MessageChannel();
      channel.port1.onmessage = done;
      channel.port2.postMessage(undefined);
    });
  };
  addEventListener(
    'keydown',
    (event) => {
      afterFrame(() => timed.strokes.push(performance.now() - event.timeStamp));
    },
    true,
  );
  const seen = new Set<string>();
  const notice = (key: 'textShownAt' | 'editorShownAt', selector: string): void => {
    if (!seen.has(key) && document.querySelector(selector) !== null) {
      seen.add(key);
      afterFrame(() => (timed[key] = performance.now()));
    }
  };
  new MutationObserver(() => {
    notice('textShownAt', 'app-document-reader p, .tiptap p');
    notice('editorShownAt', '.tiptap p');
  }).observe(document, { childList: true, subtree: true });
}

const timedOf = (page: Page): Promise<Timed> => page.evaluate(() => (window as unknown as { timed: Timed }).timed);

function summarise(values: readonly number[]) {
  const sorted = values.toSorted((one, other) => one - other);
  const round = (value: number | undefined) => Math.round((value ?? Number.NaN) * 10) / 10;
  return { median: round(sorted[Math.floor(sorted.length / 2)]), highest: round(sorted.at(-1)) };
}

async function seed(page: Page, account: Account, spaceId: string, content: readonly PageNode[]): Promise<string> {
  const headers = { Authorization: `Bearer ${account.accessToken}` };
  const space = `${origin}/api/v1/spaces/${spaceId}`;
  const { folders } = (await (await page.request.get(`${space}/folders`, { headers })).json()) as { folders: { id: string }[] };
  const created = await page.request.post(`${space}/documents`, {
    headers: { ...headers, 'Idempotency-Key': randomUUID() },
    data: { folderId: folders[0]?.id, title: `Jeu long, ${String(Math.round(bytesOf(content) / 1024))} Kio` },
  });
  expect(created.status(), await created.text()).toBe(201);
  const { id } = (await created.json()) as { id: string };
  const read = await page.request.get(`${space}/documents/${id}`, { headers });
  const saved = await page.request.put(`${space}/documents/${id}/content`, {
    headers: { ...headers, 'If-Match': (read.headers()['etag'] ?? '').replace(/^W\//, '') },
    data: { contentFormat: 1, blocks: [{ type: 'TEXT', content }] },
  });
  expect(saved.status(), await saved.text()).toBe(204);
  return `${origin}/spaces/${spaceId}/documents/${id}`;
}

/** What the screen weighs, in the columns of `mesures.md`. */
function weightOf(page: Page, reading: string) {
  return page.evaluate((url) => {
    const loaded = [...performance.getEntriesByType('navigation'), ...performance.getEntriesByType('resource')] as PerformanceResourceTiming[];
    return {
      requests: loaded.length,
      bytes: loaded.reduce((sum, entry) => sum + entry.transferSize, 0),
      elements: document.querySelectorAll('*').length - document.querySelectorAll('svg *').length,
      documentBytes: (performance.getEntriesByName(url)[0] as PerformanceResourceTiming).encodedBodySize,
    };
  }, reading);
}

async function open(page: Page, devtools: CDPSession, address: string) {
  const textShown: number[] = [];
  const editorShown: number[] = [];
  let weight: Awaited<ReturnType<typeof weightOf>> | undefined;
  for (let pass = 0; pass < openings; pass++) {
    await devtools.send('Network.clearBrowserCache');
    await page.goto(address);
    await page.waitForFunction(() => (window as unknown as { timed: Timed }).timed.editorShownAt !== undefined);
    const timed = await timedOf(page);
    weight = await weightOf(page, address.replace('/spaces/', '/api/v1/spaces/'));
    textShown.push(timed.textShownAt ?? Number.NaN);
    editorShown.push(timed.editorShownAt ?? Number.NaN);
  }
  return { ...weight, textShownMilliseconds: summarise(textShown), editorShownMilliseconds: summarise(editorShown) };
}

async function mainThread(devtools: CDPSession) {
  const { metrics } = await devtools.send('Performance.getMetrics');
  const of = (name: string) => (metrics.find((metric) => metric.name === name)?.value ?? 0) * 1000;
  return { task: of('TaskDuration'), script: of('ScriptDuration'), style: of('RecalcStyleDuration'), layout: of('LayoutDuration') };
}

async function typeAt(page: Page, devtools: CDPSession, line: Locator) {
  await line.evaluate((element) => {
    element.scrollIntoView({ block: 'center' });
  });
  await line.click();
  await page.keyboard.press('End');
  // What the click sets off is over before the main thread is read.
  await page.waitForTimeout(500);
  const before = (await timedOf(page)).strokes.length;
  const busy = await mainThread(devtools);
  for (let stroke = 1; stroke <= keystrokes; stroke++) {
    await page.keyboard.press(stroke % 6 === 0 ? 'Space' : 'a');
    await page.waitForFunction(
      (expected) => (window as unknown as { timed: Timed }).timed.strokes.length >= expected,
      before + stroke,
    );
  }
  const spent = await mainThread(devtools);
  const strokes = (await timedOf(page)).strokes.slice(-keystrokes);

  const share = (key: keyof typeof busy) => Math.round(((spent[key] - busy[key]) / keystrokes) * 10) / 10;

  return {
    keystrokeMilliseconds: summarise(strokes),
    mainThreadMillisecondsPerKeystroke: { task: share('task'), script: share('script'), style: share('style'), layout: share('layout') },
  };
}

async function save(page: Page) {
  const response = await nextSave(page);
  await response.finished();
  expect(response.status()).toBe(204);
  return {
    milliseconds: Math.round(response.request().timing().responseEnd),
    bodyBytes: (await timedOf(page)).sent.at(-1),
  };
}

async function measure(browser: Browser, profile: Profile, content: readonly PageNode[], isOverflowed: boolean) {
  const context = await browser.newContext({ viewport: { width: 1920, height: 1080 } });
  try {
    context.setDefaultTimeout(timeout);
    const page = await context.newPage();
    const account = await createAccount(page.request);
    const spaceId = await createSpace(page, account, 'Jeu long', 'CAMPAIGN');
    const address = await seed(page, account, spaceId, content);
    await signInWithKeyboard(page, account);
    await context.addInitScript(watch);

    const devtools = await context.newCDPSession(page);
    await devtools.send('Network.enable');
    await devtools.send('Performance.enable');
    await devtools.send('Emulation.setCPUThrottlingRate', { rate: profile.processorSlowdown });
    if (profile.kilobitsPerSecond !== undefined) {
      const throughput = profile.kilobitsPerSecond * 125;
      await devtools.send('Network.emulateNetworkConditions', { offline: false, latency: 0, downloadThroughput: throughput, uploadThroughput: throughput });
    }

    const opening = await open(page, devtools, address);
    const paragraphs = editorOf(page).locator(':scope > p');
    const lists = editorOf(page).locator(':scope > ul');
    const places = {
      start: paragraphs.first(),
      middle: paragraphs.nth(Math.floor((await paragraphs.count()) / 2)),
      end: paragraphs.last(),
      // In a list, where the bar also asks whether the item can go one level down.
      middleList: lists.nth(Math.floor((await lists.count()) / 2)).locator('li > p').nth(1),
    };
    const typing: Record<string, Awaited<ReturnType<typeof typeAt>>> = {};
    for (const [place, line] of Object.entries(places)) {
      typing[place] = await typeAt(page, devtools, line);
    }
    const saved = await save(page);

    let overflow: unknown;
    if (isOverflowed) {
      const refused = page.waitForResponse((response) => response.request().method() === 'PUT' && isContentSave(response.url()));
      await page.keyboard.insertText('lanterne '.repeat((margin * 2) / 9));
      const response = await refused;
      await expect(page.getByText('Ce document dépasse 1 Mio')).toBeVisible();
      overflow = { status: response.status(), problem: await response.json() as unknown };
    }

    return { profile: profile.name, contentBytes: bytesOf(content), opening, typing, save: saved, overflow };
  } finally {
    await context.close();
  }
}

function git(...args: string[]): string {
  return execFileSync('git', args, { cwd: root, encoding: 'utf8' }).trim();
}

const browser = await chromium.launch({ args: chromiumArguments(discoverApps(root, process.env), process.env) });
try {
  const documents = [
    { name: '60 pages', content: longDocument(60), isOverflowed: false },
    { name: 'near 1 MiB', content: documentOfAtMost(limitBytes - margin), isOverflowed: true },
  ];
  const results = [];
  for (const { name, content, isOverflowed } of documents) {
    for (const profile of profiles) {
      results.push({ document: name, ...(await measure(browser, profile, content, isOverflowed)) });
      console.log(JSON.stringify(results.at(-1)));
    }
  }

  const measuredAt = new Date().toISOString();
  const commit = git('rev-parse', 'HEAD');
  const record = {
    measuredAt,
    commit,
    uncommittedChanges: git('status', '--porcelain', '--', 'src/Web/apps', 'src/Web/packages/api-client') !== '',
    browser: `Chromium ${browser.version()}`,
    system: `${platform()} ${release()} ${arch()}`,
    cache: 'empty at each opening',
    profiles,
    keystrokes,
    results,
  };
  mkdirSync(folder, { recursive: true });
  const file = join(folder, `${measuredAt.replaceAll(':', '').slice(0, 15)}-${commit.slice(0, 7)}.json`);
  writeFileSync(file, `${JSON.stringify(record, undefined, 2)}\n`, { flag: 'wx' });
  console.log(`Written to ${relative(root, file)}`);
} finally {
  await browser.close();
}
