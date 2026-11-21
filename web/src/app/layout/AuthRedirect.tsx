import { useEffect } from 'react'
import { useNavigate } from 'react-router'
import { toast } from 'sonner'

import { authToken } from '@/shared/lib/auth-token'

/** When the API rejects the token (401) or it expires, send the user to /login and back afterwards. */
export function AuthRedirect() {
  const navigate = useNavigate()

  useEffect(
    () =>
      authToken.onUnauthorized((reason) => {
        const { pathname, search } = window.location
        if (pathname === '/login') return
        toast(reason === 'expired' ? 'Your session expired. Sign in again to continue.' : 'Sign in again to continue.', {
          id: 'session-ended',
        })
        navigate(`/login?redirect=${encodeURIComponent(pathname + search)}`, { replace: true })
      }),
    [navigate],
  )

  return null
}
