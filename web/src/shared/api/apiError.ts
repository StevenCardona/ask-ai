import { AxiosError, AxiosHeaders } from 'axios'
import { es } from '@/i18n/es'

/** A failed API call. `detail` is always ready to show; branch on `code`, never on `detail`. */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined
  readonly detail: string
  readonly retryAfterSeconds: number | undefined

  constructor(status: number, detail: string, code?: string, retryAfterSeconds?: number) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
    this.code = code
    this.retryAfterSeconds = retryAfterSeconds
  }
}

interface ProblemDetails {
  detail?: string
  code?: string
}

/**
 * Turns an axios error into `ApiError`: ProblemDetails `code` / `detail` (api-reference §2), `Retry-After`,
 * or the network text when the server could not be reached. Stream requests carry their error body as a stream.
 */
export async function toApiError(error: unknown): Promise<ApiError> {
  if (error instanceof ApiError) {
    return error
  }
  if (!(error instanceof AxiosError) || error.response === undefined) {
    return new ApiError(0, es.errors.network)
  }

  const { status, data, headers } = error.response
  const problem = await readProblemDetails(data)
  const retryAfterHeader = AxiosHeaders.from(headers as AxiosHeaders).get('Retry-After')
  const retryAfterSeconds = typeof retryAfterHeader === 'string' ? Number.parseInt(retryAfterHeader, 10) : Number.NaN

  return new ApiError(
    status,
    problem.detail ?? es.errors.generic,
    problem.code,
    Number.isNaN(retryAfterSeconds) ? undefined : retryAfterSeconds,
  )
}

async function readProblemDetails(data: unknown): Promise<ProblemDetails> {
  try {
    const body = data instanceof ReadableStream ? await new Response(data).text() : data
    const parsed: unknown = typeof body === 'string' ? JSON.parse(body) : body
    return typeof parsed === 'object' && parsed !== null ? (parsed as ProblemDetails) : {}
  } catch {
    return {}
  }
}
