import type { RouteObject } from 'react-router'

import { CreateListingPage } from './pages/CreateListingPage'
import { ListingsPage } from './pages/ListingsPage'
import { ProtectedRoute } from '@/features/members'

export const listingsRoutes: RouteObject[] = [
  { path: 'listings', element: <ListingsPage /> },
  {
    element: <ProtectedRoute />,
    children: [{ path: 'listings/new', element: <CreateListingPage /> }],
  },
]
