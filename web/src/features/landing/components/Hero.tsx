import { motion, useReducedMotion, useScroll, useTransform } from 'motion/react'
import { useRef } from 'react'
import { Link } from 'react-router'

import heroUrl from '../assets/hero.svg'
import { useParallax } from '@/shared/lib/motion'
import { Button } from '@/shared/ui/button'
import { Reveal } from '@/shared/ui/reveal'
import { WaveLayer } from '@/shared/ui/wave'

/**
 * The page's one loud moment: a large Outfit headline over layered, slowly drifting hills.
 * Scrolling past it fades the headline and eases the illustration up in scale (scroll-linked, so
 * it follows the finger rather than playing on its own).
 */
export function Hero() {
  const ref = useRef<HTMLElement>(null)
  const reduce = useReducedMotion()
  const { scrollY } = useScroll()
  const { scrollYProgress } = useScroll({ target: ref, offset: ['start start', 'end start'] })

  const headlineOpacity = useTransform(scrollYProgress, [0, 0.55], [1, 0])
  const imageScale = useTransform(scrollYProgress, [0, 1], [1, reduce ? 1 : 1.06])

  // Background layers move at different speeds: far layers barely, near layers more.
  const blobFar = useParallax(scrollY, 140)
  const blobNear = useParallax(scrollY, 80)
  const waveFar = useParallax(scrollY, 60)
  const waveMid = useParallax(scrollY, 30)

  return (
    <section ref={ref} className="relative isolate overflow-hidden" aria-labelledby="hero-title">
      {/* Background: soft blobs + three drifting wave layers, all theme tokens at low opacity. */}
      <div aria-hidden className="pointer-events-none absolute inset-0 -z-10">
        <motion.div
          style={{ y: blobFar }}
          className="absolute -top-32 -left-24 size-[26rem] rounded-full bg-primary/15 blur-3xl sm:size-[34rem]"
        />
        <motion.div
          style={{ y: blobNear }}
          className="absolute top-24 -right-32 size-[22rem] rounded-full bg-secondary/20 blur-3xl sm:size-[30rem]"
        />
        {/* Every layer is anchored to the section bottom (each fills down to its own bottom edge), so
            parallax only ever pushes them further down, never opening a gap. Far to near: */}
        <WaveLayer y={waveFar} className="bottom-0 h-72 text-accent/70 sm:h-[21rem]" seconds={30} amplitude={36} baseline={110} />
        <WaveLayer y={waveMid} className="bottom-0 h-56 text-secondary/15 sm:h-72" seconds={24} direction={-1} amplitude={44} baseline={140} />
        {/* Front layer in the page colour, so the hills sink into the next section with no hard edge. */}
        <WaveLayer className="-bottom-px h-28 text-background sm:h-36" seconds={20} amplitude={30} baseline={200} />
      </div>

      <div className="mx-auto grid max-w-6xl items-center gap-10 px-4 pt-10 pb-24 sm:px-6 sm:pt-16 sm:pb-32 lg:grid-cols-[1.05fr_1fr] lg:gap-14">
        <motion.div style={{ opacity: headlineOpacity }} className="flex flex-col gap-6">
          <Reveal>
            <h1 id="hero-title" className="font-display text-5xl leading-[1.02] text-balance sm:text-6xl lg:text-7xl">
              Pass it on to the next class.
            </h1>
          </Reveal>
          <Reveal as="p" className="max-w-md text-lg text-pretty text-muted-foreground">
            Buy and sell textbooks, problem sets, laptops and lab gear with students at your university. Reserve
            online, meet on campus.
          </Reveal>
          <Reveal className="flex flex-col gap-3 sm:flex-row">
            <Button asChild size="lg">
              <Link to="/listings">Browse listings</Link>
            </Button>
            <Button asChild size="lg" variant="outline">
              <Link to="/listings/new">Sell something</Link>
            </Button>
          </Reveal>
        </motion.div>

        <Reveal>
          <div className="squircle overflow-hidden rounded-xl border shadow-lg">
            <motion.img
              style={{ scale: imageScale }}
              src={heroUrl}
              width={1333}
              height={1000}
              alt="Three students walking across campus, one waving"
              fetchPriority="high"
              decoding="async"
              className="aspect-[4/3] w-full object-cover dark:brightness-90"
            />
          </div>
        </Reveal>
      </div>
    </section>
  )
}
