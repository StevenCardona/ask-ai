import axios, { type AxiosRequestConfig } from 'axios'
import { toApiError } from './apiError'

/**
 * The only way the app talks to the API. Paths are relative to `/api` (the Vite proxy in development keeps
 * one origin, so the session cookie is sent). Every failure becomes an `ApiError`; a cancelled request
 * (AbortSignal) rejects with axios' `CanceledError` (`axios.isCancel`).
 */
const axiosInstance = axios.create({
  baseURL: '/api',
  withCredentials: true,
})

axiosInstance.interceptors.response.use(
  (response) => {
    return response
  },
  async (error: unknown) => {
    if (axios.isCancel(error)) {
      throw error
    }
    throw await toApiError(error)
  },
)

/** Raw body of a streamed answer (Server-Sent Events). */
export type ByteStream = ReadableStream<Uint8Array<ArrayBuffer>>

export type HttpRequestConfig = Pick<AxiosRequestConfig, 'signal' | 'params' | 'adapter'>

export const httpClient = {
  async get<TResponse>(url: string, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await axiosInstance.get<TResponse>(url, config)
    return response.data
  },

  async post<TResponse>(url: string, body?: unknown, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await axiosInstance.post<TResponse>(url, body, config)
    return response.data
  },

  async put<TResponse>(url: string, body?: unknown, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await axiosInstance.put<TResponse>(url, body, config)
    return response.data
  },

  async patch<TResponse>(url: string, body?: unknown, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await axiosInstance.patch<TResponse>(url, body, config)
    return response.data
  },

  async delete<TResponse>(url: string, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await axiosInstance.delete<TResponse>(url, config)
    return response.data
  },

  /** POST whose answer is Server-Sent Events: resolves with the body stream (read it with `readServerSentEvents`). */
  async stream(url: string, body?: unknown, config?: HttpRequestConfig): Promise<ByteStream> {
    const response = await axiosInstance.post<ByteStream>(url, body, {
      adapter: 'fetch',
      responseType: 'stream',
      ...config,
    })
    return response.data
  },
}
