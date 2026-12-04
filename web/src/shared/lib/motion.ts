/**
 * The only place animation values live. Components import presets from here; they never inline
 * durations, curves or springs.
 *
 * Rules (emil-design-eng):
 * - Entering/exiting → ease-out. On-screen movement → ease-in-out. Never ease-in.
 * - UI motion stays under 300ms; exits are faster than entrances.
 * - Press feedback 100–160ms, scale 0.97. Nothing enters from scale(0).
 * - Only transform, opacity and filter are animated. Filter (blur) only on individual cards and
 *   sections, never on a page container or a block taller than the viewport (use <Reveal blur={false}>).
 * - Hover motion only for fine pointers: Motion's `whileHover` already ignores touch.
 * - Reduced motion: opacity only. <MotionConfig reducedMotion="user"> (src/app/providers.tsx) strips
 *   transforms; filter is not a transform, so blur presets are swapped for `fadeIn` by `useRevealVariants`.
 * - Keyboard-driven and 100+/day interactions are not animated at all.
 */
import { type MotionValue, type Transition, useReducedMotion, useTransform, type Variants } from 'motion/react'

import { useMediaQuery } from '@/shared/lib/use-media-query'

/** Cubic-bézier curves. Mirrored as --ease-* in src/index.css; change both together. */
export const ease = {
  out: [0.23, 1, 0.32, 1],
  inOut: [0.77, 0, 0.175, 1],
  drawer: [0.32, 0.72, 0, 1],
} as const satisfies Record<string, readonly [number, number, number, number]>

/** Seconds. */
export const duration = {
  press: 0.12,
  fast: 0.15,
  base: 0.22,
  slow: 0.28,
} as const

/** Springs for interruptible, state-following motion (hover, press, layout). No bounce in UI chrome. */
export const spring = {
  /** Hover/press feedback: settles fast, no overshoot. */
  snappy: { type: 'spring', duration: 0.25, bounce: 0 },
  /** Larger surfaces and rare moments: a hint of overshoot. */
  gentle: { type: 'spring', duration: 0.45, bounce: 0.15 },
  /** Content entering (blurIn): a little slower than feedback, never bouncy. */
  reveal: { type: 'spring', duration: 0.4, bounce: 0 },
} as const satisfies Record<string, Transition>

/** Fade + 8px rise for small inline elements (an error message). Sections and cards use `blurIn`. */
export const fadeUp: Variants = {
  hidden: { opacity: 0, y: 8 },
  visible: { opacity: 1, y: 0, transition: { duration: duration.slow, ease: ease.out } },
  exit: { opacity: 0, y: 4, transition: { duration: duration.fast, ease: ease.out } },
}

/**
 * Content entering: opacity 0 → 1, blur 10px → 0, y 8 → 0, scale 0.98 → 1.
 * Transform and blur ride the `reveal` spring; opacity finishes first (200ms ease-out) so text is
 * readable before the last pixels settle. The filter is removed once done (`transitionEnd`): a
 * resting `blur(0px)` would still create a stacking context and a compositing layer.
 * No exit: leaving pages fade as a whole (`pageFrame`), which is cheaper and faster.
 */
export const blurIn: Variants = {
  hidden: { opacity: 0, filter: 'blur(10px)', y: 8, scale: 0.98 },
  visible: {
    opacity: 1,
    filter: 'blur(0px)',
    y: 0,
    scale: 1,
    transition: { ...spring.reveal, opacity: { duration: 0.2, ease: ease.out } },
    transitionEnd: { filter: 'none' },
  },
}

/** Reduced-motion stand-in for `blurIn`: opacity only. */
export const fadeIn: Variants = {
  hidden: { opacity: 0 },
  visible: { opacity: 1, transition: { duration: 0.2, ease: ease.out } },
}

/**
 * Small items added to or removed from a set the user is editing (photo tiles in a form): a quick
 * scale-and-fade in, a faster fade out. Never from scale 0.
 */
export const popIn: Variants = {
  hidden: { opacity: 0, scale: 0.96 },
  visible: { opacity: 1, scale: 1, transition: spring.snappy },
  exit: { opacity: 0, scale: 0.96, transition: { duration: duration.fast, ease: ease.out } },
}

/** `blurIn`, or `fadeIn` when the user prefers reduced motion. */
export function useRevealVariants(blur = true): Variants {
  const reduce = useReducedMotion()
  return reduce || !blur ? fadeIn : blurIn
}

const STAGGER_GAP = 0.06
const STAGGER_CAP = 6

/**
 * Container that cascades its children ~60ms apart. Children after the 6th arrive with the 6th, so
 * a 12-card list finishes as fast as a 6-card one (decorative motion never makes people wait).
 */
export const staggerChildren: Variants = {
  hidden: {},
  visible: {
    transition: { delayChildren: (index: number) => Math.min(index, STAGGER_CAP) * STAGGER_GAP },
  },
}

/**
 * The routed page as a whole (src/app/layout/AppLayout.tsx). Opacity only, never filter: exits in
 * 150ms; the entrance is carried by the page's own <Reveal> children.
 */
export const pageFrame: Variants = {
  hidden: {},
  visible: {},
  exit: { opacity: 0, transition: { duration: duration.fast, ease: ease.out } },
}

/** Fade-out for a skeleton being replaced by real content (<ContentSwap>). */
export const skeletonExit = { opacity: 0, transition: { duration: duration.fast, ease: ease.out } } as const

/** Spread onto pointer-clickable surfaces (interactive cards). Fine pointers only. */
export const hoverLift = {
  whileHover: { y: -2 },
  transition: spring.snappy,
} as const

/** Spread onto anything pressable. */
export const pressShrink = {
  whileTap: { scale: 0.97 },
  transition: { duration: duration.press, ease: ease.out },
} as const

/** Combined lift + press for clickable cards. */
export const liftAndPress = {
  whileHover: hoverLift.whileHover,
  whileTap: pressShrink.whileTap,
  transition: spring.snappy,
} as const

/** Scroll-triggered reveals (`whileInView`): once, when a quarter of the element is visible. */
export const inViewOnce = { once: true, amount: 0.25 } as const

/**
 * For items that should appear one at a time while scrolling (timeline steps): each triggers only
 * once its top passes 70% of the viewport height, so items that are on screen together still arrive
 * in reading order as you scroll.
 */
export const inViewStep = { once: true, margin: '0px 0px -30% 0px' } as const

/**
 * Ambient, constant motion (background waves): a seamless horizontal loop over a 200%-wide element
 * holding two identical periods. Linear, because constant motion has no start or end to ease.
 * Off with reduced motion: spread `{}` instead (see WaveLayer).
 */
export function drift(seconds = 24, direction: 1 | -1 = 1) {
  return {
    animate: { x: direction === 1 ? ['0%', '-50%'] : ['-50%', '0%'] },
    transition: { duration: seconds, ease: 'linear', repeat: Infinity },
  } as const
}

/**
 * Parallax offset for a background layer: moves `distance` px over the first `range` px of scroll.
 * 35% intensity on narrow screens, none with reduced motion. Transform only (apply as `style={{ y }}`).
 */
export function useParallax(scrollY: MotionValue<number>, distance: number, range = 1200): MotionValue<number> {
  const reduce = useReducedMotion()
  const narrow = useMediaQuery('(max-width: 639px)')
  const factor = reduce ? 0 : narrow ? 0.35 : 1
  return useTransform(scrollY, [0, range], [0, distance * factor])
}
