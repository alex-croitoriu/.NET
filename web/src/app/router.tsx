import { createBrowserRouter, Navigate, RouterProvider } from 'react-router'

import { AppLayout } from '@/app/layout/AppLayout'
import { NotFound, RouteError } from '@/app/layout/RouteStates'
import { listingsRoutes } from '@/features/listings'
import { membersRoutes } from '@/features/members'
import { styleguideRoutes } from '@/features/styleguide'

const router = createBrowserRouter([
  {
    path: '/',
    element: <AppLayout />,
    errorElement: <RouteError />,
    children: [
      { index: true, element: <Navigate to="/listings" replace /> },
      ...listingsRoutes,
      ...membersRoutes,
      ...styleguideRoutes,
      { path: '*', element: <NotFound /> },
    ],
  },
])

export function AppRouter() {
  return <RouterProvider router={router} />
}
