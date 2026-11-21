import { motion, type MotionValue, useReducedMotion } from "motion/react"

import { drift } from "@/shared/lib/motion"
import { cn } from "@/shared/lib/utils"

const PERIOD = 1440
const HEIGHT = 320

/**
 * A smooth wave filled down to the bottom edge, `periods` wide. Built from one cubic + one smooth
 * cubic per period, so the end of each period has the same height and slope as its start: two
 * periods side by side tile seamlessly, which is what lets `drift` loop without a seam.
 */
export function wavePath({ baseline = 160, amplitude = 48, periods = 1 } = {}): string {
  const third = PERIOD / 6
  let d = `M0 ${baseline}`
  for (let i = 0; i < periods; i++) {
    const x = i * PERIOD
    d +=
      ` C${x + third} ${baseline - amplitude} ${x + PERIOD / 2 - third} ${baseline - amplitude} ${x + PERIOD / 2} ${baseline}` +
      ` S${x + PERIOD - third} ${baseline + amplitude} ${x + PERIOD} ${baseline}`
  }
  return `${d} L${PERIOD * periods} ${HEIGHT} L0 ${HEIGHT} Z`
}

/**
 * One layer of the drifting background. Colour comes from `className` as a text colour with alpha
 * (e.g. `text-secondary/15`), painted with currentColor, so it follows the theme.
 * Two periods, 200% wide, translated -50% over `seconds`. Static with reduced motion.
 */
export function WaveLayer({
  className,
  seconds = 24,
  direction = 1,
  baseline,
  amplitude,
  y,
}: {
  className?: string
  seconds?: number
  direction?: 1 | -1
  baseline?: number
  amplitude?: number
  /** Parallax offset from useParallax(). */
  y?: MotionValue<number>
}) {
  const reduce = useReducedMotion()
  return (
    <motion.div aria-hidden className={cn("pointer-events-none absolute inset-x-0", className)} style={{ y }}>
      <motion.svg
        viewBox={`0 0 ${PERIOD * 2} ${HEIGHT}`}
        preserveAspectRatio="none"
        className="block h-full w-[200%]"
        {...(reduce ? {} : drift(seconds, direction))}
      >
        <path d={wavePath({ baseline, amplitude, periods: 2 })} fill="currentColor" />
      </motion.svg>
    </motion.div>
  )
}

/**
 * Wavy edge between two sections instead of a straight line. Paint it with the colour of the
 * section it leads into (`className="text-band"` before a band, `text-background` after one).
 * `flip` points the wave down, for the bottom edge of a band.
 */
export function WaveDivider({ className, flip = false }: { className?: string; flip?: boolean }) {
  return (
    <svg
      aria-hidden
      viewBox={`0 0 ${PERIOD} ${HEIGHT}`}
      preserveAspectRatio="none"
      className={cn("pointer-events-none block h-12 w-full sm:h-20", flip && "rotate-180", className)}
    >
      <path d={wavePath({ baseline: 170, amplitude: 70 })} fill="currentColor" />
    </svg>
  )
}
