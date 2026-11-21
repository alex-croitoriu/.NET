import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useSyncExternalStore } from 'react'

import { useGetCurrentMember } from '@/shared/api/generated/auth/auth'
import type { LoginResponse } from '@/shared/api/generated/model'
import { authToken } from '@/shared/lib/auth-token'

/** Queries whose data belongs to the signed-in member (dropped on sign-out / account switch). */
const isMemberScoped = (key: readonly unknown[]) =>
  typeof key[0] === 'string' && (key[0].startsWith('/v1/auth') || key[0].startsWith('/v1/members'))

export function useAuthToken() {
  return useSyncExternalStore(authToken.subscribe, authToken.get)
}

export function useSession() {
  const token = useAuthToken()
  const queryClient = useQueryClient()

  const me = useGetCurrentMember({
    query: { enabled: token !== null, staleTime: 5 * 60_000 },
  })

  const signIn = useCallback(
    (response: LoginResponse) => {
      queryClient.removeQueries({ predicate: (q) => isMemberScoped(q.queryKey) })
      authToken.set({ accessToken: response.accessToken, expiresAt: response.expiresAt })
    },
    [queryClient],
  )

  const signOut = useCallback(() => {
    authToken.clear('logout')
    queryClient.removeQueries({ predicate: (q) => isMemberScoped(q.queryKey) })
  }, [queryClient])

  return {
    isAuthenticated: token !== null,
    member: token ? me.data : undefined,
    isLoadingMember: token !== null && me.isPending,
    signIn,
    signOut,
  }
}
