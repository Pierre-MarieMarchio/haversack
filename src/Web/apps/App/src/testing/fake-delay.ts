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

/** `AbortSignal.timeout` runs on a clock of the platform, which the fake timers do not move. */
export function fakeTheTimeLimit(): void {
  vi.spyOn(AbortSignal, 'timeout').mockImplementation((milliseconds) => {
    const controller = new AbortController();
    setTimeout(() => {
      controller.abort(new DOMException('The call took too long.', 'TimeoutError'));
    }, milliseconds);

    return controller.signal;
  });
}
