import type { RouteObject } from 'react-router'

import { LandingPage } from './pages/LandingPage'
import type { RouteHandle } from '@/shared/lib/route-handle'

export const landingRoutes: RouteObject[] = [
  { index: true, element: <LandingPage />, handle: { fullBleed: true } satisfies RouteHandle },
]
