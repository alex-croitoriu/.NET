import { Navigate, Outlet, useLocation } from 'react-router'

import { useAuthToken } from '../hooks/use-session'
import { useIsCurrentPage } from '@/shared/lib/use-is-current-page'

/** Layout route: renders its children only with a valid token, otherwise sends you to /login and back. */
export function ProtectedRoute() {
  const token = useAuthToken()
  const location = useLocation()
  // A leaving page (e.g. right after "Log out" navigates away) must not send you to /login.
  const isCurrentPage = useIsCurrentPage()

  if (!token && isCurrentPage) {
    const redirect = encodeURIComponent(location.pathname + location.search)
    return <Navigate to={`/login?redirect=${redirect}`} replace />
  }
  return <Outlet />
}
