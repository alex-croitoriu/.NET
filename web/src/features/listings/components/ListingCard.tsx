import type { ListingSummary } from '@/shared/api/generated/model'
import { moneyParts } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/badge'
import { Card } from '@/shared/ui/card'
import { Skeleton } from '@/shared/ui/skeleton'

import { categorySingular, conditionLabel, statusBadge } from './labels'
import { ReserveButton } from './ReserveButton'

/**
 * The price is the one loud element on the page: set in the serif, large, with tabular figures so a
 * column of cards reads like a price list. Everything else stays small and quiet.
 */
export function ListingCard({ listing }: { listing: ListingSummary }) {
  const price = moneyParts(listing.price, listing.currency)
  const status = statusBadge[listing.status]
  const dimmed = listing.status === 'Sold' || listing.status === 'Draft'

  return (
    <Card
      className="h-full gap-0 px-5 py-5"
      aria-labelledby={`listing-${listing.id}`}
      role="article"
    >
      <div className="flex items-start justify-between gap-3">
        <p className="text-sm text-muted-foreground">{categorySingular[listing.category]}</p>
        <Badge variant={status.variant}>{status.label}</Badge>
      </div>

      <h2 id={`listing-${listing.id}`} className="mt-2 text-base leading-snug font-semibold text-balance">
        {listing.title}
      </h2>
      <p className="mt-1 text-sm text-muted-foreground">{conditionLabel[listing.condition]}</p>

      <div className="mt-auto flex items-end justify-between gap-3 pt-6">
        <p className={dimmed ? 'text-muted-foreground' : undefined}>
          <span className="tabular font-display text-[2rem] leading-none">{price.amount}</span>
          <span className="ml-1.5 text-sm text-muted-foreground">{price.currency}</span>
        </p>
        <ReserveButton listing={listing} />
      </div>
    </Card>
  )
}

export function ListingCardSkeleton() {
  return (
    <Card className="h-full gap-0 px-5 py-5" aria-hidden>
      <div className="flex items-start justify-between">
        <Skeleton className="h-4 w-20" />
        <Skeleton className="h-5 w-16" />
      </div>
      <Skeleton className="mt-3 h-5 w-3/4" />
      <Skeleton className="mt-2 h-4 w-24" />
      <div className="mt-auto flex items-end justify-between pt-6">
        <Skeleton className="h-8 w-28" />
        <Skeleton className="h-8 w-20" />
      </div>
    </Card>
  )
}
