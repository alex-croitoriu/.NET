import { ChevronLeftIcon, ChevronRightIcon } from 'lucide-react'
import { useReducedMotion } from 'motion/react'
import { type KeyboardEvent, type UIEvent, useRef, useState } from 'react'
import { Link } from 'react-router'

import { cn } from '@/shared/lib/utils'
import { Button } from '@/shared/ui/button'

export type CarouselPhoto = { src: string; alt: string }

/**
 * Swipeable photos: a CSS scroll-snap strip, so touch swipe, trackpad scroll and momentum are the
 * browser's own (on the compositor, interruptible). Arrows and thumbnails scroll the strip; the
 * strip's scroll position is the single source of truth for which photo is shown.
 *
 * - `link`: every photo opens this page (used on listing cards, where a tap means "open").
 * - `controls`: `hover` shows the arrows on hover/focus with a fine pointer only (cards; touch
 *   swipes), `always` keeps them visible (the listing page).
 * - `counter` adds "2 / 5"; `thumbnails` adds a row of clickable thumbnails under the photo.
 * Reduced motion: the arrows jump instead of scrolling smoothly.
 */
export function PhotoCarousel({
  photos,
  label,
  link,
  controls = 'hover',
  counter = false,
  thumbnails = false,
  priority = false,
  className,
}: {
  photos: CarouselPhoto[]
  label: string
  link?: string
  controls?: 'hover' | 'always'
  counter?: boolean
  thumbnails?: boolean
  /** The first photo is the largest image above the fold: load it eagerly. */
  priority?: boolean
  className?: string
}) {
  const { strip, index, show, onKeyDown, onScroll } = useCarousel(photos.length)
  const many = photos.length > 1

  return (
    // Arrow keys work from anything focused inside: the arrows, a thumbnail.
    <div className={cn('flex flex-col gap-3', className)} onKeyDown={onKeyDown}>
      <div
        role="group"
        aria-roledescription="carousel"
        aria-label={label}
        className="group/carousel squircle relative overflow-hidden rounded-lg bg-muted"
      >
        <div
          ref={strip}
          onScroll={onScroll}
          className="flex aspect-4/3 snap-x snap-mandatory overflow-x-auto overscroll-x-contain scrollbar-none"
        >
          {photos.map((photo, i) => (
            <Slide key={photo.src} photo={photo} index={i} count={photos.length} link={link} priority={priority && i === 0} />
          ))}
        </div>

        {many && (
          <>
            <CarouselArrows index={index} count={photos.length} controls={controls} onShow={show} />
            <CarouselPosition photos={photos} index={index} counter={counter} />
          </>
        )}
      </div>

      {thumbnails && many && <CarouselThumbnails photos={photos} index={index} onShow={show} />}
    </div>
  )
}

/** The strip's scroll position is the shown photo; `show` scrolls to one (jumps with reduced motion). */
function useCarousel(count: number) {
  const strip = useRef<HTMLDivElement>(null)
  const [index, setIndex] = useState(0)
  const reduceMotion = useReducedMotion()

  function show(target: number) {
    const el = strip.current
    if (!el) return
    const next = Math.max(0, Math.min(count - 1, target))
    el.scrollTo({ left: next * el.clientWidth, behavior: reduceMotion ? 'auto' : 'smooth' })
  }

  function onKeyDown(event: KeyboardEvent) {
    if (event.key === 'ArrowLeft') show(index - 1)
    else if (event.key === 'ArrowRight') show(index + 1)
    else return
    event.preventDefault()
  }

  function onScroll(event: UIEvent<HTMLDivElement>) {
    setIndex(Math.round(event.currentTarget.scrollLeft / event.currentTarget.clientWidth))
  }

  return { strip, index, show, onKeyDown, onScroll }
}

function Slide({
  photo,
  index,
  count,
  link,
  priority,
}: {
  photo: CarouselPhoto
  index: number
  count: number
  link: string | undefined
  priority: boolean
}) {
  const image = (
    <img
      src={photo.src}
      alt={photo.alt}
      width={800}
      height={600}
      loading={priority ? 'eager' : 'lazy'}
      fetchPriority={priority ? 'high' : undefined}
      decoding="async"
      draggable={false}
      className="size-full object-cover"
    />
  )
  return (
    <div
      role="group"
      aria-roledescription="slide"
      aria-label={`${index + 1} of ${count}`}
      className="size-full shrink-0 snap-center snap-always"
    >
      {link ? (
        // The card's title is the accessible link; these only make a tap on the photo open it too.
        <Link to={link} tabIndex={-1} aria-hidden className="block size-full">
          {image}
        </Link>
      ) : (
        image
      )}
    </div>
  )
}

function CarouselArrows({
  index,
  count,
  controls,
  onShow,
}: {
  index: number
  count: number
  controls: 'hover' | 'always'
  onShow: (index: number) => void
}) {
  const arrowClass = cn(
    'absolute top-1/2 z-10 -translate-y-1/2 transition-opacity duration-150 ease-out disabled:opacity-0',
    controls === 'hover' &&
      'opacity-0 group-hover/carousel:opacity-100 focus-visible:opacity-100 pointer-coarse:hidden group-hover/carousel:disabled:opacity-0',
  )
  return (
    <>
      <Button
        variant="overlay"
        size="icon-sm"
        aria-label="Previous photo"
        disabled={index === 0}
        onClick={() => onShow(index - 1)}
        className={cn(arrowClass, 'left-2')}
      >
        <ChevronLeftIcon />
      </Button>
      <Button
        variant="overlay"
        size="icon-sm"
        aria-label="Next photo"
        disabled={index === count - 1}
        onClick={() => onShow(index + 1)}
        className={cn(arrowClass, 'right-2')}
      >
        <ChevronRightIcon />
      </Button>
    </>
  )
}

/** "2 / 5" (or the same, for screen readers only) and the position dots. */
function CarouselPosition({ photos, index, counter }: { photos: CarouselPhoto[]; index: number; counter: boolean }) {
  return (
    <>
      {counter ? (
        <p
          aria-live="polite"
          className="tabular pointer-events-none absolute top-2 right-2 rounded-full bg-foreground/60 px-2 py-0.5 text-xs font-medium text-background backdrop-blur-sm"
        >
          {index + 1} / {photos.length}
        </p>
      ) : (
        <span className="sr-only" aria-live="polite">
          Photo {index + 1} of {photos.length}
        </span>
      )}

      {/* Position dots: decoration for sighted users; the arrows and the live text carry it for screen readers. */}
      <div aria-hidden className="pointer-events-none absolute inset-x-0 bottom-2 flex justify-center">
        <div className="flex gap-1 rounded-full bg-foreground/35 px-1.5 py-1 backdrop-blur-sm">
          {photos.map((photo, i) => (
            <span
              key={photo.src}
              className={cn(
                'size-1.5 rounded-full bg-background transition-[opacity,transform] duration-150 ease-out',
                i === index ? 'scale-125 opacity-100' : 'opacity-50',
              )}
            />
          ))}
        </div>
      </div>
    </>
  )
}

function CarouselThumbnails({
  photos,
  index,
  onShow,
}: {
  photos: CarouselPhoto[]
  index: number
  onShow: (index: number) => void
}) {
  return (
    <div className="flex gap-2 overflow-x-auto p-1 scrollbar-none" aria-label="Choose a photo">
      {photos.map((photo, i) => (
        <button
          key={photo.src}
          type="button"
          aria-label={`Show photo ${i + 1}`}
          aria-current={i === index ? 'true' : undefined}
          onClick={() => onShow(i)}
          className={cn(
            'squircle size-16 shrink-0 cursor-pointer touch-manipulation overflow-hidden rounded-md outline-none transition-[opacity,box-shadow] duration-150 ease-out focus-visible:ring-[3px] focus-visible:ring-ring/50 sm:size-18',
            i === index
              ? 'ring-2 ring-primary ring-offset-2 ring-offset-background'
              : 'opacity-60 hover:opacity-100',
          )}
        >
          <img src={photo.src} alt="" width={72} height={72} loading="lazy" decoding="async" draggable={false} className="size-full object-cover" />
        </button>
      ))}
    </div>
  )
}
