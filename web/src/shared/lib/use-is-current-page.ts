import { useIsPresent } from 'motion/react'
import { useLocation } from 'react-router'

/**
 * False while this page is on its way out: either it is fading out after a navigation (AppLayout's
 * AnimatePresence keeps it mounted), or a navigation has already changed the URL but React hasn't
 * rendered it yet (React Router applies route changes as a transition, while store updates such as
 * signing out render immediately, against the old route).
 *
 * Render-time redirects (<Navigate>) must check this, or a leaving page can override the navigation
 * that is removing it.
 */
export function useIsCurrentPage(): boolean {
  const isPresent = useIsPresent()
  const { pathname } = useLocation()
  return isPresent && pathname === window.location.pathname
}
