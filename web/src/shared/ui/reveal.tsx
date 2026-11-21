import { AnimatePresence, type HTMLMotionProps, motion } from "motion/react"
import { type ReactNode, useState } from "react"

import { skeletonExit, staggerChildren, useRevealVariants } from "@/shared/lib/motion"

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
 * - Reduced motion: opacity only.
 */
export function Reveal({ as = "div", blur = true, children, ...props }: MotionTagProps & { blur?: boolean }) {
  const Comp = tags[as]
  const variants = useRevealVariants(blur)
  return (
    <Comp variants={variants} {...props}>
      {children}
    </Comp>
  )
}

/** A list or grid whose <Reveal> children cascade in. Doesn't animate (or blur) itself. */
export function RevealGroup({ as = "div", children, ...props }: MotionTagProps) {
  const Comp = tags[as]
  return (
    <Comp variants={staggerChildren} {...props}>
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
}: {
  loading: boolean
  skeleton: ReactNode
  children: ReactNode
  className?: string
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
            {...(startedLoading ? { initial: "hidden", animate: "visible" } : {})}
          >
            {children}
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  )
}
