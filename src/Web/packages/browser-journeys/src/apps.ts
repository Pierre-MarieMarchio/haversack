import { discoverApps, findProjectRoot, type WebApp } from '@haversack/browser-smoke/apps';

/** The web app of that name, at the port the stack's environment gives it. */
export function app(name: string): WebApp {
  const found = discoverApps(findProjectRoot(import.meta.dirname), process.env).find((one) => one.name === name);
  if (found === undefined) {
    throw new Error(`cleanarch.json records no web app named ${name}.`);
  }
  return found;
}
