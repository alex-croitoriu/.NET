import type { RouteObject } from 'react-router'

import { ListingsPage } from './pages/ListingsPage'

export const listingsRoutes: RouteObject[] = [{ path: 'listings', element: <ListingsPage /> }]
