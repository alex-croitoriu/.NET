/**
 * A fake API for component tests. It replaces the transport of the app's one axios instance
 * (`api` in shared/api/http.ts), so everything above it is the real thing: generated hooks, TanStack
 * Query, the auth header, the 401 handling and problemMessage(). Tests describe the server, not the
 * hooks, so refactoring a page doesn't break them.
 *
 *   fakeApi.on('GET', '/v1/listings', () => ({ body: page }))
 *   fakeApi.on('POST', '/v1/listings/price-suggestion', () => problem(503))
 *   expect(fakeApi.calls('GET', '/v1/listings')[0].params).toEqual({ ... })
 *
 * Reset after every test (setup.ts). A request without a route fails the request and logs an error.
 */
import { AxiosError, AxiosHeaders, type AxiosAdapter, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'

import { api } from '@/shared/api/http'
import type { ProblemDetails } from '@/shared/api/problem'

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'

export type FakeRequest = {
  method: Method
  /** Path without the /api base, e.g. /v1/listings/42. */
  path: string
  /** Values of `:name` segments in the route. */
  pathParams: Record<string, string>
  /** Query string parameters, as the generated client passed them. */
  params: Record<string, unknown>
  /** Parsed JSON body (FormData is passed through as is). */
  body: unknown
  headers: Record<string, string>
}

export type FakeResponse = { status?: number; body?: unknown }
type Handler = (request: FakeRequest) => FakeResponse | Promise<FakeResponse>
type Route = { method: Method; pattern: string; handler: Handler }

let routes: Route[] = []
let log: FakeRequest[] = []

/** Matches `/v1/listings/:id` against `/v1/listings/42`; returns the path params or null. */
function match(pattern: string, path: string): Record<string, string> | null {
  const want = pattern.split('/')
  const got = path.split('/')
  if (want.length !== got.length) return null
  const pathParams: Record<string, string> = {}
  for (let i = 0; i < want.length; i++) {
    if (want[i].startsWith(':')) pathParams[want[i].slice(1)] = decodeURIComponent(got[i])
    else if (want[i] !== got[i]) return null
  }
  return pathParams
}

function parseBody(data: unknown): unknown {
  if (typeof data !== 'string') return data
  try {
    return JSON.parse(data)
  } catch {
    return data
  }
}

const adapter: AxiosAdapter = async (config: InternalAxiosRequestConfig) => {
  const method = (config.method ?? 'get').toUpperCase() as Method
  const path = (config.url ?? '').split('?')[0]
  const headers = Object.fromEntries(
    Object.entries(config.headers.toJSON()).map(([name, value]) => [name, String(value)]),
  )

  // Latest route first, so a test can override a default route set up earlier.
  let found: { route: Route; pathParams: Record<string, string> } | undefined
  for (const route of [...routes].reverse()) {
    const pathParams = route.method === method ? match(route.pattern, path) : null
    if (pathParams) {
      found = { route, pathParams }
      break
    }
  }

  const request: FakeRequest = {
    method,
    path,
    pathParams: found?.pathParams ?? {},
    params: (config.params as Record<string, unknown> | undefined) ?? {},
    body: parseBody(config.data),
    headers,
  }
  log.push(request)

  if (!found) {
    const message = `fake API: no route for ${method} ${path}`
    console.error(message)
    throw new AxiosError(message, AxiosError.ERR_NETWORK, config)
  }

  const { status = 200, body = null } = await found.route.handler(request)
  const response: AxiosResponse = { data: body, status, statusText: String(status), headers: {}, config, request: {} }
  if (status >= 400) {
    throw new AxiosError(
      `Request failed with status code ${status}`,
      status >= 500 ? AxiosError.ERR_BAD_RESPONSE : AxiosError.ERR_BAD_REQUEST,
      config,
      {},
      response,
    )
  }
  return response
}

api.defaults.adapter = adapter

export const fakeApi = {
  /** Answer `method pattern` (`:name` matches one segment) with the handler's response. */
  on(method: Method, pattern: string, handler: Handler) {
    routes.push({ method, pattern, handler })
  },

  /** Requests received so far, optionally only those matching a route. */
  calls(method?: Method, pattern?: string): FakeRequest[] {
    return log.filter((r) => (!method || r.method === method) && (!pattern || match(pattern, r.path) !== null))
  },
}

/** A ProblemDetails error response, as the API's ToProblem() sends it. */
export function problem(status: number, detail?: string): FakeResponse {
  const body: ProblemDetails = { status, title: `Error ${status}`, detail }
  return { status, body }
}

/**
 * The error the generated client rejects with for a ProblemDetails response, for testing pure functions
 * that take one (components get theirs through fakeApi and problem()).
 */
export function apiError(status: number, detail?: string): AxiosError {
  const config = { headers: new AxiosHeaders() } as InternalAxiosRequestConfig
  const response: AxiosResponse = { status, data: problem(status, detail).body, statusText: '', headers: {}, config }
  return new AxiosError(
    `Request failed with status code ${status}`,
    status >= 500 ? AxiosError.ERR_BAD_RESPONSE : AxiosError.ERR_BAD_REQUEST,
    config,
    {},
    response,
  )
}

/** A response that waits until `resolve` is called: for asserting loading states. */
export function deferred(response: FakeResponse = {}): { handler: Handler; resolve: () => void } {
  let release: () => void = () => {}
  const gate = new Promise<void>((resolve) => (release = resolve))
  return { handler: async () => (await gate, response), resolve: () => release() }
}

export function resetFakeApi() {
  routes = []
  log = []
}
