import { retryWhileInProgress } from './retry-while-in-progress';

const inProgress = { error: { code: 'idempotency.inProgress' } };
const created = { data: 'created' };

type Answer = { readonly data?: string; readonly error?: unknown } | undefined;

function answering(...answers: Answer[]) {
  return vi.fn(() => Promise.resolve(answers.shift()));
}

describe('retryWhileInProgress', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['setTimeout'] });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('asks again a second later while the first request is still running', async () => {
    const send = answering(inProgress, inProgress, created);

    const sending = retryWhileInProgress(send);
    await vi.advanceTimersByTimeAsync(999);
    expect(send).toHaveBeenCalledOnce();
    await vi.advanceTimersByTimeAsync(1);
    expect(send).toHaveBeenCalledTimes(2);
    await vi.advanceTimersByTimeAsync(1000);

    expect(await sending).toBe(created);
  });

  it('gives up after asking three more times, with the last answer', async () => {
    const send = vi.fn(() => Promise.resolve(inProgress));

    const sending = retryWhileInProgress(send);
    await vi.advanceTimersByTimeAsync(60_000);

    expect(await sending).toBe(inProgress);
    expect(send).toHaveBeenCalledTimes(4);
  });

  it.each<[string, Answer]>([
    ['a success', created],
    ['no answer', undefined],
    ['another refusal', { error: { code: 'idempotency.keyReused' } }],
    ['an error that is no problem details', { error: '<html></html>' }],
  ])('asks once on %s', async (_case, answer) => {
    const send = answering(answer);

    const sending = retryWhileInProgress(send);
    await vi.advanceTimersByTimeAsync(60_000);

    expect(await sending).toBe(answer);
    expect(send).toHaveBeenCalledOnce();
  });
});
