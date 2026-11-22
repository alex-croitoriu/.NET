import type { RouteObject } from 'react-router'

import { ProtectedRoute } from './components/ProtectedRoute'
import { LoginPage } from './pages/LoginPage'
import { MyReservationsPage } from './pages/MyReservationsPage'
import { RegisterPage } from './pages/RegisterPage'

export const membersRoutes: RouteObject[] = [
  { path: 'login', element: <LoginPage /> },
  { path: 'register', element: <RegisterPage /> },
  {
    element: <ProtectedRoute />,
    children: [{ path: 'reservations', element: <MyReservationsPage /> }],
  },
]
