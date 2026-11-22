import { useBuyer } from '../hooks/use-buyer'
import type { ReservationResponse } from '@/shared/api/generated/model'
import { formatDateTime, formatRelative } from '@/shared/lib/format'
import { Skeleton } from '@/shared/ui/skeleton'

/**
 * Seller-only: who is holding your listing, until when, and how to reach them for the handover.
 * Used by My listings and the seller's panel on the listing page.
 */
export function HoldNote({ hold, now }: { hold: ReservationResponse; now: number }) {
  const buyer = useBuyer(hold.buyerId)

  if (buyer.isPending) {
    return (
      <div className="flex flex-col gap-1.5 py-0.5" aria-label="Loading the buyer">
        <Skeleton className="h-3.5 w-56" />
        <Skeleton className="h-3.5 w-40" />
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-0.5 text-sm text-pretty text-muted-foreground">
      <p>
        {buyer.data ? <span className="font-medium text-foreground">{buyer.data.displayName}</span> : 'A student'} is
        holding it until{' '}
        <time dateTime={hold.expiresAt} className="font-medium text-foreground">
          {formatDateTime(hold.expiresAt)}
        </time>{' '}
        ({formatRelative(hold.expiresAt, now)}).
      </p>
      {buyer.data && (
        <p>
          Arrange the handover at{' '}
          {/* Above the card's stretched link (relative z-10), so it stays clickable. */}
          <a
            href={`mailto:${buyer.data.email}`}
            className="relative z-10 font-medium wrap-break-word text-foreground underline underline-offset-4 hover:text-primary"
          >
            {buyer.data.email}
          </a>
          .
        </p>
      )}
    </div>
  )
}
