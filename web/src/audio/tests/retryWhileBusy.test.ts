import { describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/shared/api/apiError'
import { retryWhileBusy } from '../utils/retryWhileBusy'

const busy = new ApiError(503, 'El dictado está ocupado en este momento.', 'audio.busy')
const noWait = vi.fn(() => Promise.resolve())

describe('retryWhileBusy', () => {
  it('retries the same clip while the API is busy, then returns the text', async () => {
    const transcribe = vi
      .fn()
      .mockRejectedValueOnce(busy)
      .mockRejectedValueOnce(busy)
      .mockResolvedValue({ text: 'Hola' })

    const result = await retryWhileBusy(transcribe, noWait, 3000)

    expect(result).toEqual({ text: 'Hola' })
    expect(transcribe).toHaveBeenCalledTimes(3)
    expect(noWait).toHaveBeenCalledWith(3000)
  })

  it('does not retry other errors', async () => {
    const tooLong = new ApiError(400, 'El audio supera la duración máxima de 60 segundos.', 'audio.too_long')
    const transcribe = vi.fn().mockRejectedValue(tooLong)

    await expect(retryWhileBusy(transcribe, noWait)).rejects.toBe(tooLong)
    expect(transcribe).toHaveBeenCalledTimes(1)
  })

  it('gives up after the last attempt', async () => {
    const transcribe = vi.fn().mockRejectedValue(busy)

    await expect(retryWhileBusy(transcribe, noWait, 3000, 3)).rejects.toBe(busy)
    expect(transcribe).toHaveBeenCalledTimes(3)
  })
})
