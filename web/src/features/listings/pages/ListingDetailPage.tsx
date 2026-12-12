import { ChevronLeftIcon, PackageOpenIcon, PencilIcon, RotateCwIcon } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useParams } from 'react-router'
import { toast } from 'sonner'

import { categorySingular, conditionLabel, reservationBadge, statusBadge } from '../components/labels'
import { ConfirmSaleButton } from '../components/ConfirmSaleButton'
import { effectiveStatus, isHoldRunning, runningHold } from '../components/holds'
import { ListingGallery } from '../components/ListingPhotos'
import { HoldNote } from '../components/HoldNote'
import { ReserveButton } from '../components/ReserveButton'
import { useBuyer } from '../hooks/use-buyer'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useSession } from '@/features/members'
import { useGetListingById, usePublishListing } from '@/shared/api/generated/listings/listings'
import type { GetListingByIdResponse, ReservationResponse } from '@/shared/api/generated/model'
import { problemStatus } from '@/shared/api/problem'
import { formatAge, formatDate, formatDateTime, formatMoney, formatMonthYear, moneyParts } from '@/shared/lib/format'
import { cn } from '@/shared/lib/utils'
import { Badge } from '@/shared/ui/badge'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { EmptyState } from '@/shared/ui/empty-state'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'

/**
 * One listing in full. Like the card, the price is the loud element: it sits in the side panel with the
 * Reserve action, which stays in view (sticky) on wide screens while the description scrolls.
 * On phones the panel comes straight after the title, so price and action are above the fold.
 */
export function ListingDetailPage() {
  const { id = '' } = useParams()
  // Not found is shown on the page, not as a toast.
  const listing = useGetListingById(id, { query: { meta: { errorToast: false } } })
  // Read once when the page opens (render must stay pure), like My reservations.
  const [now] = useState(Date.now)

  return (
    <PageTransition as="section" className="flex flex-col gap-6">
      <Reveal blur={false}>
        <Button asChild variant="ghost" size="sm" className="-ml-3">
          <Link to="/listings">
            <ChevronLeftIcon />
            All listings
          </Link>
        </Button>
      </Reveal>

      <ContentSwap loading={listing.isPending} skeleton={<ListingDetailSkeleton />}>
        {listing.data ? (
          <ListingDetail listing={listing.data} now={now} />
        ) : problemStatus(listing.error) === 404 ? (
          <Reveal>
            <EmptyState
              icon={PackageOpenIcon}
              titleAs="h1"
              title="This listing doesn’t exist"
              description="The seller may have deleted it, or the link is incomplete."
              actions={
                <Button asChild variant="outline">
                  <Link to="/listings">Browse listings</Link>
                </Button>
              }
            />
          </Reveal>
        ) : listing.isError ? (
          <Reveal>
            <EmptyState
              titleAs="h1"
              title="This listing didn’t load"
              description="Check that the API is running, then try again."
              actions={
                <Button variant="outline" loading={listing.isFetching} onClick={() => listing.refetch()}>
                  <RotateCwIcon />
                  Try again
                </Button>
              }
            />
          </Reveal>
        ) : null}
      </ContentSwap>
    </PageTransition>
  )
}

function ListingDetail({ listing, now }: { listing: GetListingByIdResponse; now: number }) {
  const { member } = useSession()
  // A "Reserved" listing whose hold has passed can already be reserved again (see holds.ts).
  const hold = runningHold(listing.reservations, now)
  const status = effectiveStatus(listing.status, hold)

  return (
    <RevealGroup className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] lg:gap-x-10">
      {/* Photos first: what the item looks like is the first question. On wide screens they head the left column. */}
      {listing.photos.length > 0 && (
        <Reveal as="section" aria-label="Photos" className="lg:col-start-1">
          <ListingGallery title={listing.title} photos={listing.photos} />
        </Reveal>
      )}

      <Reveal as="header" className="flex flex-col gap-3 lg:col-start-1">
        <div className="flex flex-wrap items-center gap-2">
          <p className="text-sm text-muted-foreground">{categorySingular[listing.category]}</p>
          <Badge variant={statusBadge[status].variant}>{statusBadge[status].label}</Badge>
        </div>
        <h1 className="font-display text-4xl text-balance sm:text-5xl">{listing.title}</h1>
        <p className="text-muted-foreground">{conditionLabel[listing.condition]}</p>
      </Reveal>

      <Reveal
        className={cn(
          'lg:sticky lg:top-24 lg:col-start-2 lg:row-start-1',
          listing.photos.length > 0 ? 'lg:row-span-5' : 'lg:row-span-4',
        )}
      >
        <PricePanel
          listing={listing}
          effectiveStatus={status}
          hold={hold}
          isSeller={member?.id === listing.sellerId}
          isHolder={!!hold && member?.id === hold.buyerId}
          now={now}
        />
      </Reveal>

      <Reveal as="section" aria-labelledby="listing-description" className="flex flex-col gap-3 lg:col-start-1">
        <h2 id="listing-description" className="font-display text-2xl">
          Description
        </h2>
        {listing.description ? (
          <p className="max-w-prose text-pretty whitespace-pre-line">{listing.description}</p>
        ) : (
          <p className="text-muted-foreground">The seller didn’t add a description.</p>
        )}
      </Reveal>

      <DetailsSection listing={listing} now={now} />

      {listing.reservations.length > 0 && (
        <ReservationsSection listing={listing} memberId={member?.id} now={now} />
      )}
    </RevealGroup>
  )
}

/** The facts a buyer compares: category, condition, age, what it cost new, when it was listed and sold. */
function DetailsSection({ listing, now }: { listing: GetListingByIdResponse; now: number }) {
  return (
    <Reveal as="section" aria-labelledby="listing-details" className="flex flex-col gap-3 lg:col-start-1">
      <h2 id="listing-details" className="font-display text-2xl">
        Details
      </h2>
      <Card className="gap-0 px-5 py-1">
        <dl className="divide-y">
          <Fact term="Category">{categorySingular[listing.category]}</Fact>
          <Fact term="Condition">{conditionLabel[listing.condition]}</Fact>
          {listing.purchasedOn && (
            <Fact term="Age">
              {formatAge(listing.purchasedOn, now)}, bought {formatMonthYear(listing.purchasedOn)}
            </Fact>
          )}
          {listing.originalPrice != null && (
            <Fact term="Original price">
              <span className="tabular">{formatMoney(listing.originalPrice, listing.currency)}</span>
            </Fact>
          )}
          <Fact term="Listed">
            <time dateTime={listing.createdAt}>{formatDate(listing.createdAt)}</time>
          </Fact>
          {listing.soldAt && (
            <Fact term="Sold">
              <time dateTime={listing.soldAt}>{formatDate(listing.soldAt)}</time>
              {listing.soldPrice != null && (
                <>
                  {' '}
                  for <span className="tabular">{formatMoney(listing.soldPrice, listing.currency)}</span>
                </>
              )}
            </Fact>
          )}
        </dl>
      </Card>
    </Reveal>
  )
}

/** Every reservation, newest first. Buyer names are for the seller only; everyone else sees "Another student". */
function ReservationsSection({
  listing,
  memberId,
  now,
}: {
  listing: GetListingByIdResponse
  memberId: string | undefined
  now: number
}) {
  const newestFirst = [...listing.reservations].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt))
  return (
    <Reveal as="section" aria-labelledby="listing-reservations" className="flex flex-col gap-3 lg:col-start-1">
      <h2 id="listing-reservations" className="font-display text-2xl">
        Reservations
      </h2>
      <Card className="gap-0 px-5 py-1">
        <ul className="divide-y">
          {newestFirst.map((reservation) => (
            <ReservationRow
              key={reservation.id}
              reservation={reservation}
              isYou={memberId === reservation.buyerId}
              showBuyer={memberId === listing.sellerId}
              now={now}
            />
          ))}
        </ul>
      </Card>
    </Reveal>
  )
}

/** The price, loud, and what this visitor can do: the seller's actions or the buyer's. */
function PricePanel({
  listing,
  effectiveStatus,
  hold,
  isSeller,
  isHolder,
  now,
}: {
  listing: GetListingByIdResponse
  effectiveStatus: GetListingByIdResponse['status']
  hold: ReservationResponse | undefined
  isSeller: boolean
  isHolder: boolean
  now: number
}) {
  const price = moneyParts(listing.price, listing.currency)
  const dimmed = effectiveStatus === 'Sold' || effectiveStatus === 'Draft'

  return (
    <Card className="gap-5 px-5 py-5">
      <div className="flex flex-col gap-1">
        <p className={dimmed ? 'text-muted-foreground' : undefined}>
          <span className="tabular font-display text-5xl leading-none">{price.amount}</span>
          <span className="ml-2 text-muted-foreground">{price.currency}</span>
        </p>
        {listing.originalPrice != null && (
          <p className="text-sm text-muted-foreground">
            <span className="tabular">{formatMoney(listing.originalPrice, listing.currency)}</span> when bought new
          </p>
        )}
      </div>

      {isSeller ? (
        <SellerActions listing={listing} hold={hold} now={now} />
      ) : (
        <BuyerActions listing={listing} effectiveStatus={effectiveStatus} hold={hold} isHolder={isHolder} />
      )}
    </Card>
  )
}

/** Anyone but the seller: reserve it, see your own hold, or see why it can't be reserved. */
function BuyerActions({
  listing,
  effectiveStatus,
  hold,
  isHolder,
}: {
  listing: GetListingByIdResponse
  effectiveStatus: GetListingByIdResponse['status']
  hold: ReservationResponse | undefined
  isHolder: boolean
}) {
  if (effectiveStatus === 'Active') {
    return (
      <div className="flex flex-col gap-3">
        <ReserveButton listing={{ ...listing, status: 'Active' }} size="lg" className="w-full" />
        <p className="text-sm text-pretty text-muted-foreground">
          The seller holds it for you for 48 hours. If you don’t buy it by then, it goes back on sale.
        </p>
      </div>
    )
  }
  if (effectiveStatus === 'Reserved' && hold && isHolder) {
    return (
      <div className="flex flex-col gap-3">
        <p className="text-sm text-pretty">
          Held for you until{' '}
          <time dateTime={hold.expiresAt} className="font-medium">
            {formatDateTime(hold.expiresAt)}
          </time>
          .
        </p>
        <Button asChild variant="outline" className="w-full">
          <Link to="/reservations">My reservations</Link>
        </Button>
      </div>
    )
  }
  if (effectiveStatus === 'Reserved' && hold) {
    return (
      <p className="text-sm text-pretty text-muted-foreground">
        Another student reserved this until{' '}
        <time dateTime={hold.expiresAt} className="font-medium text-foreground">
          {formatDateTime(hold.expiresAt)}
        </time>
        . If they don’t buy it, it goes back on sale.
      </p>
    )
  }
  return (
    <p className="text-sm text-muted-foreground">
      {effectiveStatus === 'Sold' ? 'This item has been sold.' : 'This listing isn’t published yet.'}
    </p>
  )
}

/** The seller's own listing: edit it while it can still change, publish a draft, confirm a held sale. */
function SellerActions({
  listing,
  hold,
  now,
}: {
  listing: GetListingByIdResponse
  hold: ReservationResponse | undefined
  now: number
}) {
  const refreshListings = useRefreshListings()
  const publish = usePublishListing({
    mutation: {
      onSuccess: () => {
        toast.success(`Published “${listing.title}”`, { description: 'It’s on sale now.' })
        return refreshListings()
      },
    },
  })

  // The real status, not the lapsed-hold one: the API refuses edits while a listing is Reserved.
  if (listing.status === 'Reserved' && hold) {
    return (
      <div className="flex flex-col gap-3">
        <ConfirmSaleButton listing={listing} size="lg" className="w-full" />
        <HoldNote hold={hold} now={now} />
        <p className="text-sm text-pretty text-muted-foreground">Confirm the sale once you’ve handed it over and been paid.</p>
      </div>
    )
  }
  if (listing.status === 'Reserved' || listing.status === 'Sold') {
    return (
      <p className="text-sm text-pretty text-muted-foreground">
        {listing.status === 'Sold'
          ? 'This is your listing. It’s sold, so it can’t be edited.'
          : 'This is your listing. The buyer’s hold ended, so anyone can reserve it again.'}
      </p>
    )
  }

  const edit = (
    <Button asChild variant={listing.status === 'Draft' ? 'outline' : 'default'} size="lg" className="w-full">
      <Link to={`/listings/${listing.id}/edit`}>
        <PencilIcon />
        Edit listing
      </Link>
    </Button>
  )

  return (
    <div className="flex flex-col gap-3">
      {listing.status === 'Draft' && (
        <Button size="lg" className="w-full" loading={publish.isPending} onClick={() => publish.mutate({ id: listing.id })}>
          {publish.isPending ? 'Publishing…' : 'Publish listing'}
        </Button>
      )}
      {edit}
      <p className="text-sm text-pretty text-muted-foreground">
        {listing.status === 'Draft'
          ? 'This is your draft. Nobody else can see it until you publish it.'
          : 'This is your listing. Changes show up for everyone as soon as you save.'}
      </p>
    </div>
  )
}

function Fact({ term, children }: { term: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-0.5 py-3 sm:flex-row sm:justify-between sm:gap-6">
      <dt className="text-sm text-muted-foreground">{term}</dt>
      <dd className="sm:text-right">{children}</dd>
    </div>
  )
}

function ReservationRow({
  reservation,
  isYou,
  showBuyer,
  now,
}: {
  reservation: ReservationResponse
  isYou: boolean
  showBuyer: boolean
  now: number
}) {
  const buyer = useBuyer(showBuyer ? reservation.buyerId : undefined)
  // Same lazy-expiry rule as the panel (holds.ts): an "Active" hold past its time has ended.
  const lapsed = reservation.status === 'Active' && !isHoldRunning(reservation, now)
  const badge = reservationBadge[lapsed ? 'Expired' : reservation.status]

  return (
    <li className="flex items-center justify-between gap-4 py-3">
      <div className="flex min-w-0 flex-col gap-0.5">
        {buyer.isLoading ? (
          <Skeleton className="my-1 h-4 w-28" aria-label="Loading the buyer" />
        ) : (
          <p className="font-medium">{isYou ? 'You' : (buyer.data?.displayName ?? 'Another student')}</p>
        )}
        <p className="text-sm text-muted-foreground">
          Reserved <time dateTime={reservation.createdAt}>{formatDateTime(reservation.createdAt)}</time>
        </p>
      </div>
      <Badge variant={badge.variant}>{badge.label}</Badge>
    </li>
  )
}

function ListingDetailSkeleton() {
  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] lg:gap-x-10" aria-label="Loading listing">
      <Skeleton className="squircle aspect-4/3 w-full rounded-lg lg:col-start-1" />
      <div className="flex flex-col gap-3 lg:col-start-1">
        <div className="flex items-center gap-2">
          <Skeleton className="h-4 w-20" />
          <Skeleton className="h-5 w-16" />
        </div>
        <Skeleton className="h-10 w-3/4 sm:h-12" />
        <Skeleton className="h-4 w-28" />
      </div>
      <Card className="gap-5 px-5 py-5 lg:col-start-2 lg:row-span-4 lg:row-start-1" aria-hidden>
        <Skeleton className="h-12 w-36" />
        <Skeleton className="h-10 w-full" />
        <Skeleton className="h-4 w-full" />
      </Card>
      <div className="flex flex-col gap-3 lg:col-start-1">
        <Skeleton className="h-7 w-32" />
        <Skeleton className="h-4 w-full max-w-prose" />
        <Skeleton className="h-4 w-5/6 max-w-prose" />
        <Skeleton className="h-4 w-2/3 max-w-prose" />
      </div>
      <div className="flex flex-col gap-3 lg:col-start-1">
        <Skeleton className="h-7 w-24" />
        <Skeleton className="squircle h-40 w-full rounded-xl" />
      </div>
    </div>
  )
}
