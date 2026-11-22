import type { RouteObject } from 'react-router'

// Loaded on demand: the styleguide is a development reference, not part of the shopping path.
export const styleguideRoutes: RouteObject[] = [
  {
    path: 'styleguide',
    lazy: async () => ({ Component: (await import('./pages/StyleguidePage')).StyleguidePage }),
  },
]
