import { CalendarClockIcon } from 'lucide-react'
import { Link } from 'react-router'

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
                <ReservationRow item={item} />
              </Reveal>
            ))}
          </RevealGroup>
        )}
      </ContentSwap>
    </PageTransition>
  )
}

function ReservationRow({ item }: { item: MyReservationItem }) {
  const badge = statusBadge[item.status]
  const active = item.status === 'Active'
  return (
    <Card className="flex-row items-center justify-between gap-4 px-5 py-4">
      <div className="flex min-w-0 flex-col gap-1">
        <p className="truncate font-medium">{item.listingTitle}</p>
        <p className="text-sm text-muted-foreground">
          {active ? (
            <time dateTime={item.expiresAt} title={formatDateTime(item.expiresAt)}>
              Held until {formatDateTime(item.expiresAt)} ({formatRelative(item.expiresAt)})
            </time>
          ) : (
            <time dateTime={item.expiresAt}>Hold ended {formatDateTime(item.expiresAt)}</time>
          )}
        </p>
      </div>
      <Badge variant={badge.variant}>{badge.label}</Badge>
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
