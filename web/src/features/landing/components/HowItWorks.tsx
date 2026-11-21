import { CalendarClockIcon, HandshakeIcon, TagIcon } from 'lucide-react'
import { motion, useReducedMotion, useScroll } from 'motion/react'
import { useRef } from 'react'

import { inViewStep } from '@/shared/lib/motion'
import { Reveal } from '@/shared/ui/reveal'

const steps = [
  {
    Icon: TagIcon,
    title: 'List it',
    body: 'Describe what you’re selling, pick a category and set a price. Other students see it as soon as you publish.',
  },
  {
    Icon: CalendarClockIcon,
    title: 'Reserve it',
    body: 'Found what you need? Reserve it and the seller holds it for you for 48 hours, so nobody else can take it.',
  },
  {
    Icon: HandshakeIcon,
    title: 'Meet on campus',
    body: 'Meet somewhere public on campus, check the item, pay, and the seller confirms the sale.',
  },
]

/**
 * A real sequence, so it reads as a timeline: the rail fills as you scroll and each step reveals on
 * its own as it reaches the viewport.
 */
export function HowItWorks() {
  const listRef = useRef<HTMLOListElement>(null)
  const reduce = useReducedMotion()
  const { scrollYProgress } = useScroll({ target: listRef, offset: ['start 80%', 'end 55%'] })

  return (
    <section aria-labelledby="how-title" className="mx-auto grid max-w-6xl gap-10 px-4 py-16 sm:px-6 sm:py-24 lg:grid-cols-[1fr_1.4fr] lg:gap-16">
      <Reveal inView className="flex flex-col gap-3 lg:sticky lg:top-28 lg:self-start">
        <h2 id="how-title" className="font-display text-3xl sm:text-4xl">
          How it works
        </h2>
        <p className="max-w-sm text-pretty text-muted-foreground">
          From your shelf to someone else’s bag in three steps, without shipping anything.
        </p>
      </Reveal>

      <ol ref={listRef} className="relative flex flex-col gap-12 sm:gap-20">
        {/* Rail + progress (transform only: scaleY from the top). */}
        <span aria-hidden className="absolute top-2 bottom-2 left-5 w-px bg-border sm:left-6" />
        <motion.span
          aria-hidden
          style={{ scaleY: reduce ? 1 : scrollYProgress }}
          className="absolute top-2 bottom-2 left-5 w-px origin-top bg-primary sm:left-6"
        />
        {steps.map(({ Icon, title, body }) => (
          <Reveal as="li" inView viewport={inViewStep} key={title} className="relative flex gap-5 sm:gap-7">
            <span className="squircle relative z-10 grid size-10 shrink-0 place-items-center rounded-lg border bg-card text-primary shadow-xs sm:size-12">
              <Icon className="size-5" aria-hidden />
            </span>
            <div className="flex flex-col gap-1.5 pt-1.5 sm:pt-2.5">
              <h3 className="text-lg font-semibold">{title}</h3>
              <p className="max-w-md text-pretty text-muted-foreground">{body}</p>
            </div>
          </Reveal>
        ))}
      </ol>
    </section>
  )
}
