import { CalendarClockIcon } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'

import { CancelReservationButton } from '../components/CancelReservationButton'
import { useSession } from '../hooks/use-session'
import { useGetMyReservations } from '@/shared/api/generated/members/members'
import type { MyReservationItem, ReservationStatus } from '@/shared/api/generated/model'
import { formatDateTime, formatRelative } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/badge'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'

const statusBadge: Record<ReservationStatus, { label: string; variant: 'default' | 'secondary' | 'outline' }> = {
  Active: { label: 'Held for you', variant: 'default' },
  Confirmed: { label: 'Bought', variant: 'secondary' },
  Expired: { label: 'Expired', variant: 'outline' },
  Cancelled: { label: 'Cancelled', variant: 'outline' },
}

export function MyReservationsPage() {
  const { member } = useSession()
  const reservations = useGetMyReservations(member?.id ?? '', { query: { enabled: !!member } })
  const items = reservations.data?.items
  // Read once when the page opens (render must stay pure). If a hold lapses while the page stays open,
  // the server refuses the cancel and the error toast explains.
  const [now] = useState(Date.now)

  return (
    <PageTransition as="section" className="mx-auto flex w-full max-w-2xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-1">
        <h1 className="font-display text-3xl sm:text-4xl">My reservations</h1>
        <p className="text-muted-foreground">Each reservation holds the item for you until it expires.</p>
      </Reveal>

      <ContentSwap
        loading={!items}
        skeleton={
          <ul className="flex flex-col gap-3" aria-label="Loading reservations">
            {[0, 1, 2].map((i) => (
              <li key={i}>
                <ReservationSkeleton />
              </li>
            ))}
          </ul>
        }
      >
        {items && items.length === 0 ? (
          <Reveal>
            <Card className="items-center gap-3 px-6 py-12 text-center">
              <CalendarClockIcon className="size-6 text-muted-foreground" aria-hidden />
              <p className="font-medium">Nothing reserved yet</p>
              <p className="max-w-xs text-sm text-pretty text-muted-foreground">
                Reserve a listing and it shows up here with the time the seller holds it until.
              </p>
              <Button asChild variant="outline" className="mt-2">
                <Link to="/listings">Browse listings</Link>
              </Button>
            </Card>
          </Reveal>
        ) : (
          <RevealGroup as="ul" className="flex flex-col gap-3">
            {items?.map((item) => (
              <Reveal as="li" key={item.reservationId}>
                <ReservationRow item={item} now={now} />
              </Reveal>
            ))}
          </RevealGroup>
        )}
      </ContentSwap>
    </PageTransition>
  )
}

function ReservationRow({ item, now }: { item: MyReservationItem; now: number }) {
  // The server marks a hold Expired lazily, so an "Active" reservation can already be past its time.
  const lapsed = item.status === 'Active' && Date.parse(item.expiresAt) <= now
  const status: ReservationStatus = lapsed ? 'Expired' : item.status
  const badge = statusBadge[status]
  const active = status === 'Active'

  return (
    // The title's link covers the row and opens the listing; the Cancel button sits above it.
    <Card
      interactive
      className="relative flex-col gap-3 px-5 py-4 sm:flex-row sm:items-center sm:justify-between sm:gap-4"
    >
      <div className="flex min-w-0 flex-col gap-1">
        <p className="truncate font-medium">
          <Link to={`/listings/${item.listingId}`} className="outline-none after:absolute after:inset-0 after:content-['']">
            {item.listingTitle}
          </Link>
        </p>
        <p className="text-sm text-muted-foreground">
          {/* The API returns when a hold expires, not when it was cancelled or confirmed, so only
              active and expired holds show a time. */}
          {status === 'Active' ? (
            <time dateTime={item.expiresAt} title={formatDateTime(item.expiresAt)}>
              Held until {formatDateTime(item.expiresAt)} ({formatRelative(item.expiresAt)})
            </time>
          ) : status === 'Expired' ? (
            <time dateTime={item.expiresAt}>Hold ended {formatDateTime(item.expiresAt)}</time>
          ) : status === 'Cancelled' ? (
            'You cancelled this reservation.'
          ) : (
            'The seller confirmed the sale.'
          )}
        </p>
      </div>
      <div className="flex shrink-0 items-center justify-between gap-3 sm:justify-end">
        <Badge variant={badge.variant}>{badge.label}</Badge>
        {active && (
          <div className="relative z-10">
            <CancelReservationButton item={item} />
          </div>
        )}
      </div>
    </Card>
  )
}

function ReservationSkeleton() {
  return (
    <Card className="flex-row items-center justify-between gap-4 px-5 py-4">
      <div className="flex flex-col gap-2">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="h-3.5 w-56" />
      </div>
      <Skeleton className="h-5 w-20" />
    </Card>
  )
}
