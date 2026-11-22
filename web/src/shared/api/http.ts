/**
 * The single HTTP client. Generated hooks (./generated) call it through `http`, the orval mutator.
 * Nothing else in the app sends requests: no fetch, no other axios instances.
 */
import axios, { AxiosError, type AxiosRequestConfig } from 'axios'

import { authToken } from '@/shared/lib/auth-token'

export const api = axios.create({
  // Proxied to the .NET API by Vite in development (vite.config.ts). Generated paths start at /v1/...
  baseURL: '/api',
  headers: { Accept: 'application/json' },
})

api.interceptors.request.use((config) => {
  const token = authToken.get()
  if (token) config.headers.set('Authorization', `Bearer ${token.accessToken}`)
  return config
})

api.interceptors.response.use(undefined, (error: unknown) => {
  // A 401 on a request that carried a token means the session is no longer valid: drop it, and the
  // app layer redirects to /login. A 401 without a token (e.g. wrong password on login) is left to the caller.
  if (axios.isAxiosError(error) && error.response?.status === 401 && error.config?.headers?.has('Authorization')) {
    authToken.clear('unauthorized')
  }
  return Promise.reject(error)
})

/** orval mutator: every generated call goes through here. */
export const http = <T>(config: AxiosRequestConfig, options?: AxiosRequestConfig): Promise<T> =>
  api.request<T>({ ...config, ...options }).then(({ data }) => data)

export type ErrorType<E> = AxiosError<E>
export type BodyType<B> = B
