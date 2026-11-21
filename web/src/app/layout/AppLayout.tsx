import { AnimatePresence, motion } from 'motion/react'
import { NavLink, useLocation, useMatches, useOutlet } from 'react-router'

import { AuthRedirect } from '@/app/layout/AuthRedirect'
import { ThemeToggle } from '@/app/layout/ThemeToggle'
import { UserMenu, useAuthToken } from '@/features/members'
import { pageFrame } from '@/shared/lib/motion'
import type { RouteHandle } from '@/shared/lib/route-handle'
import { cn } from '@/shared/lib/utils'

function NavItem({ to, children }: { to: string; children: string }) {
  return (
    <NavLink
      to={to}
      className={({ isActive }) =>
        cn(
          'squircle inline-flex h-8 shrink-0 items-center rounded-md px-3 text-sm font-medium transition-colors duration-150 ease-out outline-none hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 active:bg-accent pointer-coarse:h-10',
          isActive ? 'text-foreground' : 'text-muted-foreground',
        )
      }
    >
      {({ isActive }) => (
        <span className={cn('relative', isActive && 'after:absolute after:inset-x-0 after:-bottom-1.5 after:h-0.5 after:rounded-full after:bg-primary')}>
          {children}
        </span>
      )}
    </NavLink>
  )
}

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
  const signedIn = useAuthToken() !== null

  const nav = (
    <>
      <NavItem to="/listings">Listings</NavItem>
      {signedIn && <NavItem to="/reservations">My reservations</NavItem>}
      <NavItem to="/styleguide">Styleguide</NavItem>
    </>
  )

  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#main"
        className="squircle sr-only rounded-md bg-primary px-3 py-2 text-sm text-primary-foreground focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50"
      >
        Skip to content
      </a>
      <header className="sticky top-0 z-40 border-b bg-background/85 backdrop-blur supports-[backdrop-filter]:bg-background/70">
        <div className="mx-auto flex h-14 max-w-6xl items-center gap-4 px-4 sm:px-6">
          <NavLink to="/" className="shrink-0 font-display text-xl outline-none focus-visible:underline">
            CampusMarket
          </NavLink>
          <nav aria-label="Main" className="hidden items-center gap-1 sm:flex">
            {nav}
          </nav>
          <div className="ml-auto flex items-center gap-1.5">
            <ThemeToggle />
            <UserMenu />
          </div>
        </div>
        {/* Narrow screens: links move to a scrollable second row. */}
        <nav aria-label="Main" className="flex gap-1 overflow-x-auto px-3 pb-2 [scrollbar-width:none] sm:hidden">
          {nav}
        </nav>
      </header>

      <main id="main" className="flex-1">
        <RouteTransition />
      </main>

      <AuthRedirect />
    </div>
  )
}
