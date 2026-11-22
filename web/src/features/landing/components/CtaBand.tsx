import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'
import { Reveal, RevealGroup } from '@/shared/ui/reveal'
import { WaveLayer } from '@/shared/ui/wave'

export function CtaBand() {
  return (
    <RevealGroup inView as="section" aria-labelledby="cta-title" className="mx-auto max-w-6xl px-4 pb-16 sm:px-6 sm:pb-24">
      <Reveal className="squircle relative isolate overflow-hidden rounded-xl bg-primary text-primary-foreground shadow-lg">
        {/* The hills again, in the panel's own colour, quietly closing the page's motif. */}
        <WaveLayer className="-z-10 bottom-0 h-24 text-primary-foreground/10 sm:h-32" seconds={28} amplitude={40} />
        <div className="flex flex-col items-start gap-6 px-6 py-10 sm:flex-row sm:items-center sm:justify-between sm:px-12 sm:py-14">
          <div className="flex max-w-lg flex-col gap-2">
            <h2 id="cta-title" className="font-display text-3xl text-balance sm:text-4xl">
              Got last semester’s books?
            </h2>
            <p className="text-pretty text-primary-foreground/85">
              Someone in the year below needs them. Listing takes a minute.
            </p>
          </div>
          <Button
            asChild
            size="lg"
            className="w-full bg-primary-foreground text-primary hover:bg-primary-foreground/90 active:bg-primary-foreground/85 focus-visible:ring-primary-foreground/50 sm:w-auto"
          >
            <Link to="/listings/new">Sell something</Link>
          </Button>
        </div>
      </Reveal>
    </RevealGroup>
  )
}
