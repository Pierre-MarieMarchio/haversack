import { vi } from 'vitest';

/** Once the component is rendered: its first rendering waits on real timers. */
export function fakeTheDelay(): void {
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
}

/** `whenStable`, under fake timers too, where the rendering Angular schedules only runs as time is advanced. */
export async function rendered(fixture: { whenStable(): Promise<unknown> }): Promise<void> {
  const stable = fixture.whenStable();

  if (!vi.isFakeTimers()) {
    await stable;
    return;
  }

  const rendering = { isDone: false };
  void stable.then(() => {
    rendering.isDone = true;
  });
  while (!rendering.isDone) {
    await vi.advanceTimersByTimeAsync(1);
  }
}
