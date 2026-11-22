import axios from 'axios'

/** RFC 9457 body produced by the API's single ToProblem() mapping. */
export type ProblemDetails = { type?: string; title?: string; status?: number; detail?: string }

/** A sentence for the user: the API's `detail` when present, otherwise a status-based fallback. */
export function problemMessage(error: unknown): string {
  if (axios.isAxiosError<ProblemDetails>(error)) {
    if (!error.response) return 'Can’t reach the server. Check your connection and try again.'
    const { status, data } = error.response
    if (data?.detail) return data.detail
    if (status === 401) return 'Your session ended. Sign in again.'
    if (status === 403) return 'You don’t have permission to do that.'
    if (status === 404) return 'That item no longer exists.'
    if (status >= 500) return 'The server ran into a problem. Try again in a moment.'
    return data?.title ?? `Request failed (${status}).`
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export function problemStatus(error: unknown): number | undefined {
  return axios.isAxiosError(error) ? error.response?.status : undefined
}
