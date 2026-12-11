/**
 * Renders a component the way the app does: a fresh TanStack Query client, a data router (so
 * useSearchParams, Link and useNavigate work) and MotionConfig. Combine with fakeApi for data.
 *
 *   const { user, router } = renderWithProviders(<ListingsPage />, { url: '/listings?q=book' })
 *   await user.click(screen.getByRole('button', { name: 'Next' }))
 *   expect(router.state.location.search).toBe('?q=book&page=2')
 */
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MotionConfig } from 'motion/react'
import type { ReactElement } from 'react'
import { createMemoryRouter, RouterProvider } from 'react-router'

export function renderWithProviders(ui: ReactElement, { url = '/', path = '*' }: { url?: string; path?: string } = {}) {
  const queryClient = new QueryClient({
    // Errors are final in tests: no retries, no waiting.
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  // Other paths render a marker, so a test can see where a link or navigate() went.
  const router = createMemoryRouter(
    [
      { path, element: ui },
      ...(path === '*' ? [] : [{ path: '*', element: <p>Navigated away</p> }]),
    ],
    { initialEntries: [url] },
  )
  const user = userEvent.setup()
  const result = render(
    <QueryClientProvider client={queryClient}>
      <MotionConfig reducedMotion="user">
        <RouterProvider router={router} />
      </MotionConfig>
    </QueryClientProvider>,
  )
  return { ...result, user, router, queryClient }
}
