import { AnimatePresence, type HTMLMotionProps, motion } from "motion/react"
import { type ReactNode, useState } from "react"

import { inViewOnce, skeletonExit, staggerChildren, useRevealVariants } from "@/shared/lib/motion"

// Static map (not motion[as] at render time) so component identity never changes between renders.
const tags = {
  div: motion.div,
  section: motion.section,
  header: motion.header,
  footer: motion.footer,
  article: motion.article,
  ul: motion.ul,
  ol: motion.ol,
  li: motion.li,
  p: motion.p,
  nav: motion.nav,
} as unknown as Record<Tag, typeof motion.div>

type Tag = "div" | "section" | "header" | "footer" | "article" | "ul" | "ol" | "li" | "p" | "nav"

type MotionTagProps = Omit<HTMLMotionProps<"div">, "variants" | "animate" | "exit"> & { as?: Tag }

/** Runs its own entrance the first time it scrolls into view, instead of following its parent. */
const inViewProps = { initial: "hidden", whileInView: "visible", viewport: inViewOnce } as const

/**
 * Wraps every page. Staggers its direct <Reveal>/<RevealGroup> children (~60ms apart) on mount.
 * It never animates itself: the page container gets no filter (src/app/layout/AppLayout.tsx fades
 * the whole route out on navigation).
 */
export function PageTransition({ as = "div", children, ...props }: MotionTagProps) {
  const Comp = tags[as]
  return (
    <Comp variants={staggerChildren} initial="hidden" animate="visible" {...props}>
      {children}
    </Comp>
  )
}

/**
 * One content block (a header, a card, a section) entering with `blurIn`: opacity, blur, 8px rise
 * and 0.98 → 1 scale. Takes its timing from the nearest <PageTransition>/<RevealGroup>/<ContentSwap>.
 * - `blur={false}` for blocks taller than the viewport (blurring a huge layer is expensive): fade only.
 * - `initial={false}` to show it without an entrance (items added after the first reveal).
 * - `inView` to reveal on its own when scrolled into view (once), e.g. timeline steps one by one.
 * - Reduced motion: opacity only.
 */
export function Reveal({
  as = "div",
  blur = true,
  inView = false,
  children,
  ...props
}: MotionTagProps & { blur?: boolean; inView?: boolean }) {
  const Comp = tags[as]
  const variants = useRevealVariants(blur)
  return (
    <Comp variants={variants} {...(inView ? inViewProps : {})} {...props}>
      {children}
    </Comp>
  )
}

/**
 * A list, grid or page section whose <Reveal> children cascade in. Doesn't animate (or blur) itself.
 * `inView`: the cascade starts when the group scrolls into view (once) — use it for sections below
 * the fold.
 */
export function RevealGroup({ as = "div", inView = false, children, ...props }: MotionTagProps & { inView?: boolean }) {
  const Comp = tags[as]
  return (
    <Comp variants={staggerChildren} {...(inView ? inViewProps : {})} {...props}>
      {children}
    </Comp>
  )
}

/**
 * Skeleton → content without a hard swap: the skeleton fades out (150ms) while the content's
 * <Reveal> children blur in over it. `popLayout` lifts the leaving skeleton out of the flow, so there
 * is no blank frame between the two and the blur hides the overlap. If the data is already there on
 * mount, the content simply takes part in the page's own entrance.
 */
export function ContentSwap({
  loading,
  skeleton,
  children,
  className,
  inView = false,
}: {
  loading: boolean
  skeleton: ReactNode
  children: ReactNode
  className?: string
  /** Below the fold: content that replaces the skeleton reveals when scrolled into view, not on arrival. */
  inView?: boolean
}) {
  // Content that replaces a skeleton runs its own entrance; content present from the start inherits.
  const [startedLoading] = useState(loading)

  return (
    // `relative`: anchors the popped-out skeleton while it fades.
    <div className="relative">
      <AnimatePresence mode="popLayout">
        {loading ? (
          <motion.div key="skeleton" className={className} exit={skeletonExit} aria-busy>
            {skeleton}
          </motion.div>
        ) : (
          <motion.div
            key="content"
            className={className}
            variants={staggerChildren}
            {...(startedLoading ? (inView ? inViewProps : { initial: "hidden", animate: "visible" }) : {})}
          >
            {children}
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  )
}
