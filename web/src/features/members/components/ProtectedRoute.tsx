import { Navigate, Outlet, useLocation } from 'react-router'

import { useAuthToken } from '../hooks/use-session'

/** Layout route: renders its children only with a valid token, otherwise sends you to /login and back. */
export function ProtectedRoute() {
  const token = useAuthToken()
  const location = useLocation()

  if (!token) {
    const redirect = encodeURIComponent(location.pathname + location.search)
    return <Navigate to={`/login?redirect=${redirect}`} replace />
  }
  return <Outlet />
}
