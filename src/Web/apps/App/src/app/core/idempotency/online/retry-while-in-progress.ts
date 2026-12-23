const retriesWhileInProgress = 3;
const retryDelayInMilliseconds = 1000;

/** `send` must ask under the same idempotency key every time: see "Les données" in docs/architecture/front.md. */
export async function retryWhileInProgress<Answer extends { readonly error?: unknown }>(
  send: () => Promise<Answer | undefined>,
): Promise<Answer | undefined> {
  let answer = await send();

  for (let retry = 0; retry < retriesWhileInProgress && isInProgress(answer?.error); retry++) {
    await pause(retryDelayInMilliseconds);
    answer = await send();
  }

  return answer;
}

// Only an online adapter may import the API client and its guard for problem details.
function isInProgress(error: unknown): boolean {
  return typeof error === 'object' && error !== null && 'code' in error && error.code === 'idempotency.inProgress';
}

function pause(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}
