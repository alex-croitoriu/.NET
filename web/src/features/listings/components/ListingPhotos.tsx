import { useInView } from 'motion/react'
import { useRef } from 'react'

import { categoryIcon } from './labels'
import { useGetListingById } from '@/shared/api/generated/listings/listings'
import type { ListingCategory, ListingPhotoResponse, ListingSummary } from '@/shared/api/generated/model'
import { cn } from '@/shared/lib/utils'
import { type CarouselPhoto, PhotoCarousel } from '@/shared/ui/photo-carousel'

function toCarousel(title: string, urls: string[]): CarouselPhoto[] {
  return urls.map((src, i) => ({ src, alt: urls.length > 1 ? `${title}, photo ${i + 1} of ${urls.length}` : title }))
}

/** A listing without photos: its category's icon on the photo's frame, so cards keep one shape. */
export function NoPhoto({ category, className }: { category: ListingCategory; className?: string }) {
  const Icon = categoryIcon[category]
  return (
    <div className={cn('squircle grid aspect-4/3 place-items-center rounded-lg bg-muted', className)}>
      <div className="flex flex-col items-center gap-2 text-muted-foreground">
        <Icon className="size-8 opacity-60" aria-hidden />
        <p className="text-xs">No photos yet</p>
      </div>
    </div>
  )
}

/**
 * The photos on a listing card. The list only carries the cover, so the card shows that first and
 * loads the full set (GET /v1/listings/{id}, the same query the listing's page uses, so opening it is
 * then instant) once the card comes near the viewport. Swipe or use the arrows to go through them
 * without leaving the list; tapping a photo opens the listing.
 */
export function ListingCardPhotos({ listing }: { listing: ListingSummary }) {
  const ref = useRef<HTMLDivElement>(null)
  const nearView = useInView(ref, { once: true, margin: '200px' })
  const cover = listing.coverPhotoUrl
  const detail = useGetListingById(listing.id, {
    query: { enabled: nearView && !!cover, meta: { errorToast: false } },
  })
  const urls = detail.data?.photos.map((p) => p.url) ?? (cover ? [cover] : [])

  if (urls.length === 0) return <NoPhoto category={listing.category} className="mb-4" />

  return (
    // Above the card's stretched link so swipes and arrows reach the photos, and the card doesn't
    // shrink (its press feedback) while you swipe.
    <div ref={ref} className="relative z-10 mb-4" onPointerDown={(e) => e.stopPropagation()}>
      <PhotoCarousel
        photos={toCarousel(listing.title, urls)}
        label={`Photos of ${listing.title}`}
        link={`/listings/${listing.id}`}
      />
    </div>
  )
}

/** All of a listing's photos on its page: large, with arrows, a counter and thumbnails. */
export function ListingGallery({ title, photos }: { title: string; photos: ListingPhotoResponse[] }) {
  return (
    <PhotoCarousel
      photos={toCarousel(
        title,
        photos.map((p) => p.url),
      )}
      label={`Photos of ${title}`}
      controls="always"
      counter
      thumbnails
      priority
    />
  )
}
