import { createBrowserRouter, RouterProvider } from 'react-router'

import { AppLayout } from '@/app/layout/AppLayout'
import { NotFound, RouteError } from '@/app/layout/RouteStates'
import { landingRoutes } from '@/features/landing'
import { listingsRoutes } from '@/features/listings'
import { membersRoutes } from '@/features/members'
import { styleguideRoutes } from '@/features/styleguide'

const router = createBrowserRouter([
  {
    path: '/',
    element: <AppLayout />,
    errorElement: <RouteError />,
    children: [
      ...landingRoutes,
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
