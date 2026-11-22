import { redirect, type RouteObject } from 'react-router'

import { CreateListingPage } from './pages/CreateListingPage'
import { EditListingPage } from './pages/EditListingPage'
import { ListingDetailPage } from './pages/ListingDetailPage'
import { ListingsPage } from './pages/ListingsPage'
import { MyListingsPage } from './pages/MyListingsPage'
import { ProtectedRoute } from '@/features/members'

export const listingsRoutes: RouteObject[] = [
  { path: 'listings', element: <ListingsPage /> },
  // Public, like the list: anyone can read a listing; reserving asks guests to sign in.
  { path: 'listings/:id', element: <ListingDetailPage /> },
  // The old drafts page is now a tab of My listings.
  { path: 'drafts', loader: () => redirect('/my-listings?tab=drafts') },
  {
    element: <ProtectedRoute />,
    children: [
      { path: 'listings/new', element: <CreateListingPage /> },
      { path: 'listings/:id/edit', element: <EditListingPage /> },
      { path: 'my-listings', element: <MyListingsPage /> },
    ],
  },
]
