/**
 * Signs a test in: stores a token (as POST /v1/auth/login would) and answers GET /v1/auth/me with the
 * member, so useSession() and the auth header work as in the app. Call before rendering.
 */
import { fakeApi } from './fake-api'
import type { GetCurrentMemberResponse } from '@/shared/api/generated/model'
import { authToken } from '@/shared/lib/auth-token'

export function signInAs(member: GetCurrentMemberResponse) {
  authToken.set({ accessToken: `token-for-${member.id}`, expiresAt: new Date(Date.now() + 60 * 60_000).toISOString() })
  fakeApi.on('GET', '/v1/auth/me', () => ({ body: member }))
}
