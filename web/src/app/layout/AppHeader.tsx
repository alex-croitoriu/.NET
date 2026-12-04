import { motion, useMotionValueEvent, useScroll } from 'motion/react'
import { useState } from 'react'
import { NavLink } from 'react-router'

import { ThemeToggle } from '@/app/layout/ThemeToggle'
import { UserMenu, useAuthToken } from '@/features/members'
import { pressShrink, spring } from '@/shared/lib/motion'
import { cn } from '@/shared/lib/utils'
import { wavePath } from '@/shared/ui/wave'

const MotionNavLink = motion.create(NavLink)

/** True once the page has scrolled under the header, so the bar can lift off it. */
function useScrolled(threshold = 8) {
  const { scrollY } = useScroll()
  const [scrolled, setScrolled] = useState(() => typeof window !== 'undefined' && window.scrollY > threshold)
  useMotionValueEvent(scrollY, 'change', (y) => setScrolled(y > threshold))
  return scrolled
}

/**
 * The home button's mark: two hills in the primary colour, the same wave motif as the landing page,
 * so the brand and the page read as one thing.
 */
function LogoMark() {
  return (
    <span
      aria-hidden
      className="squircle relative grid size-8 shrink-0 overflow-hidden rounded-lg bg-primary shadow-sm ring-1 ring-primary/30 ring-inset"
    >
      <svg viewBox="0 0 1440 320" preserveAspectRatio="none" className="absolute inset-x-0 bottom-0 h-3/5 w-full">
        <path d={wavePath({ baseline: 150, amplitude: 90 })} className="fill-primary-foreground/35" />
      </svg>
      <svg viewBox="0 0 1440 320" preserveAspectRatio="none" className="absolute inset-x-0 bottom-0 h-2/5 w-full -scale-x-100">
        <path d={wavePath({ baseline: 170, amplitude: 80 })} className="fill-primary-foreground" />
      </svg>
    </span>
  )
}

function HomeLink() {
  return (
    <MotionNavLink
      to="/"
      aria-label="CampusMarket home"
      {...pressShrink}
      className="squircle flex h-10 shrink-0 items-center gap-2.5 rounded-xl pr-3 pl-1 outline-none transition-colors duration-150 ease-out hover:bg-background/60 focus-visible:ring-[3px] focus-visible:ring-ring/50 dark:hover:bg-input/30"
    >
      <LogoMark />
      <span className="font-display text-lg font-semibold">CampusMarket</span>
    </MotionNavLink>
  )
}

/**
 * One tab of the main nav. The active tab sits on a lighter, raised pill (the same look as the
 * TabsList on My listings) that slides between tabs when you navigate (shared layoutId, a snappy
 * spring, no bounce). Reduced motion: MotionConfig drops the slide and the pill just moves.
 */
function NavTab({ to, children, short }: { to: string; children: string; /** Label on phones, where the row is narrow. */ short?: string }) {
  return (
    <MotionNavLink
      to={to}
      {...pressShrink}
      className={({ isActive }) =>
        cn(
          'squircle relative inline-flex h-9 min-w-0 flex-1 touch-manipulation items-center justify-center rounded-xl px-2 text-sm font-medium whitespace-nowrap sm:flex-none sm:px-3.5 outline-none transition-colors duration-150 ease-out focus-visible:ring-[3px] focus-visible:ring-ring/50 pointer-coarse:h-10',
          isActive
            ? 'text-foreground'
            : 'text-muted-foreground hover:bg-background/50 hover:text-foreground dark:hover:bg-input/20',
        )
      }
    >
      {({ isActive }) => (
        <>
          {isActive && (
            <motion.span
              layoutId="nav-indicator"
              transition={spring.snappy}
              aria-hidden
              className="squircle absolute inset-0 rounded-xl bg-background shadow-sm dark:border dark:border-input dark:bg-input/30"
            />
          )}
          {short ? (
            <span className="relative">
              <span className="sm:hidden">{short}</span>
              <span className="hidden sm:inline">{children}</span>
            </span>
          ) : (
            <span className="relative">{children}</span>
          )}
        </>
      )}
    </MotionNavLink>
  )
}

/**
 * Floating header: a frosted squircle bar inset from the page edges. Content scrolls underneath it,
 * blurred by the bar; once the page has scrolled it gets a shadow so it reads as lifted.
 * Narrow screens: the tabs move to a second row inside the same bar and share its width (never a
 * scroll box: it would clip the active tab's shadow).
 */
export function AppHeader() {
  const signedIn = useAuthToken() !== null
  const scrolled = useScrolled()

  return (
    // The wrapper is see-through and ignores the pointer, so only the bar itself blocks clicks.
    <header className="pointer-events-none sticky top-0 z-40 px-3 pt-3 sm:px-6">
      <div
        data-scrolled={scrolled}
        className="squircle pointer-events-auto mx-auto flex max-w-6xl flex-wrap items-center gap-x-2 gap-y-1 rounded-2xl border border-border/70 bg-muted/80 p-1.5 backdrop-blur-md transition-[background-color,box-shadow,border-color] duration-200 ease-out data-[scrolled=true]:border-border data-[scrolled=true]:bg-muted/65 data-[scrolled=true]:shadow-lg"
      >
        <HomeLink />
        <nav
          aria-label="Main"
          className="order-last flex w-full gap-1 sm:order-0 sm:w-auto"
        >
          <NavTab to="/listings">Listings</NavTab>
          {signedIn && (
            <NavTab to="/reservations" short="Reservations">
              My reservations
            </NavTab>
          )}
          <NavTab to="/styleguide">Styleguide</NavTab>
        </nav>
        <div className="ml-auto flex items-center gap-1 pr-0.5">
          <ThemeToggle />
          <UserMenu />
        </div>
      </div>
    </header>
  )
}
