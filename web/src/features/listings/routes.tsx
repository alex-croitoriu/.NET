import type { RouteObject } from 'react-router'

import { CreateListingPage } from './pages/CreateListingPage'
import { ListingDetailPage } from './pages/ListingDetailPage'
import { ListingsPage } from './pages/ListingsPage'
import { ProtectedRoute } from '@/features/members'

export const listingsRoutes: RouteObject[] = [
  { path: 'listings', element: <ListingsPage /> },
  // Public, like the list: anyone can read a listing; reserving asks guests to sign in.
  { path: 'listings/:id', element: <ListingDetailPage /> },
  {
    element: <ProtectedRoute />,
    children: [{ path: 'listings/new', element: <CreateListingPage /> }],
  },
]
