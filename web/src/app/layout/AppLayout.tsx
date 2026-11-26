import { AnimatePresence, motion } from 'motion/react'
import { useLocation, useMatches, useOutlet } from 'react-router'

import { AppHeader } from '@/app/layout/AppHeader'
import { AuthRedirect } from '@/app/layout/AuthRedirect'
import { pageFrame } from '@/shared/lib/motion'
import type { RouteHandle } from '@/shared/lib/route-handle'

/**
 * Route transitions: the leaving page fades out in 150ms (opacity only, never filter on the whole
 * page), then the next page mounts and its <PageTransition> blurs its sections in.
 * Keyed by pathname, so search-param changes (category tabs, pagination) don't re-run it.
 */
function RouteTransition() {
  const location = useLocation()
  // useOutlet() captures the matched route element, so the exiting copy keeps rendering the old page.
  const outlet = useOutlet()
  // The container belongs to the frame (not <main>), so a leaving page keeps its own layout while it fades.
  const fullBleed = useMatches().some((match) => (match.handle as RouteHandle | undefined)?.fullBleed)

  return (
    <AnimatePresence mode="wait" onExitComplete={() => window.scrollTo({ top: 0 })}>
      <motion.div
        key={location.pathname}
        variants={pageFrame}
        initial="hidden"
        animate="visible"
        exit="exit"
        className={fullBleed ? undefined : 'mx-auto w-full max-w-6xl px-4 py-8 sm:px-6 sm:py-12'}
      >
        {outlet}
      </motion.div>
    </AnimatePresence>
  )
}

export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#main"
        className="squircle sr-only rounded-md bg-primary px-3 py-2 text-sm text-primary-foreground focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50"
      >
        Skip to content
      </a>
      <AppHeader />

      <main id="main" className="flex-1">
        <RouteTransition />
      </main>

      <AuthRedirect />
    </div>
  )
}
