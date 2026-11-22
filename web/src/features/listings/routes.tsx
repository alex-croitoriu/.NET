import type { RouteObject } from 'react-router'

import { CreateListingPage } from './pages/CreateListingPage'
import { EditListingPage } from './pages/EditListingPage'
import { ListingDetailPage } from './pages/ListingDetailPage'
import { ListingsPage } from './pages/ListingsPage'
import { MyDraftsPage } from './pages/MyDraftsPage'
import { ProtectedRoute } from '@/features/members'

export const listingsRoutes: RouteObject[] = [
  { path: 'listings', element: <ListingsPage /> },
  // Public, like the list: anyone can read a listing; reserving asks guests to sign in.
  { path: 'listings/:id', element: <ListingDetailPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      { path: 'listings/new', element: <CreateListingPage /> },
      { path: 'listings/:id/edit', element: <EditListingPage /> },
      { path: 'drafts', element: <MyDraftsPage /> },
    ],
  },
]
