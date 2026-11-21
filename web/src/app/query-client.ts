import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'

import { problemMessage, problemStatus } from '@/shared/api/problem'

// 401s are handled by the auth redirect (src/app/layout/AuthRedirect.tsx), not by a toast.
function toastError(error: unknown, id: string, enabled = true) {
  if (!enabled || problemStatus(error) === 401) return
  toast.error(problemMessage(error), { id })
}

export const queryClient = new QueryClient({
  queryCache: new QueryCache({
    onError: (error, query) => toastError(error, query.queryHash, query.meta?.errorToast),
  }),
  mutationCache: new MutationCache({
    onError: (error, _variables, _context, mutation) =>
      toastError(error, `mutation-${mutation.mutationId}`, mutation.meta?.errorToast),
  }),
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      // Client errors won't fix themselves; retry only network failures and 5xx.
      retry: (failureCount, error) => {
        const status = problemStatus(error)
        return failureCount < 2 && (status === undefined || status >= 500)
      },
    },
    mutations: { retry: false },
  },
})
