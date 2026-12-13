import { ApiError } from '@/shared/api/apiError'

export function waitMilliseconds(milliseconds: number): Promise<void> {
  return new Promise((resolve) => {
    setTimeout(resolve, milliseconds)
  })
}

/**
 * Runs the action and, while the API answers `503 audio.busy` (an upload is using the GPU), waits and tries again
 * with the same clip, so no phrase is lost. Any other error, or too many busy answers, is thrown.
 */
export async function retryWhileBusy<TResult>(
  action: () => Promise<TResult>,
  wait: (milliseconds: number) => Promise<void> = waitMilliseconds,
  retryDelayMs = 3000,
  maxAttempts = 5,
): Promise<TResult> {
  for (let attempt = 1; ; attempt++) {
    try {
      return await action()
    } catch (actionError) {
      const isBusy = actionError instanceof ApiError && actionError.code === 'audio.busy'
      if (!isBusy || attempt >= maxAttempts) {
        throw actionError
      }
      await wait(retryDelayMs)
    }
  }
}
