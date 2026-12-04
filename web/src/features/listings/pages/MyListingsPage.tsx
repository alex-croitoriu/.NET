import {
  CalendarClockIcon,
  FilePenLineIcon,
  HandCoinsIcon,
  PencilIcon,
  PlusIcon,
  RotateCwIcon,
  StoreIcon,
  type LucideIcon,
} from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { ConfirmSaleButton } from '../components/ConfirmSaleButton'
import { HoldNote } from '../components/HoldNote'
import { categoryIcon, categorySingular, conditionLabel, statusBadge } from '../components/labels'
import { useBuyer } from '../hooks/use-buyer'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { useSession } from '@/features/members'
import { useGetListingById, usePublishListing } from '@/shared/api/generated/listings/listings'
import { useGetMyListings } from '@/shared/api/generated/members/members'
import type { ListingStatus, MyListingItem } from '@/shared/api/generated/model'
import { formatDate, moneyParts } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/badge'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { ContentSwap, PageTransition, Reveal, RevealGroup } from '@/shared/ui/reveal'
import { Skeleton } from '@/shared/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/shared/ui/tabs'

/** One tab per status, in the order a listing moves through them. `id` is the ?tab= value. */
const tabs: { id: string; status: ListingStatus; label: string; empty: { icon: LucideIcon; title: string; body: string } }[] = [
  {
    id: 'drafts',
    status: 'Draft',
    label: 'Drafts',
    empty: {
      icon: FilePenLineIcon,
      title: 'No drafts',
      body: 'When you sell something, choose Save as draft to finish it later. It waits here until you publish it.',
    },
  },
  {
    id: 'on-sale',
    status: 'Active',
    label: 'On sale',
    empty: {
      icon: StoreIcon,
      title: 'Nothing on sale',
      body: 'Published listings wait here until another student reserves one.',
    },
  },
  {
    id: 'reserved',
    status: 'Reserved',
    label: 'Reserved',
    empty: {
      icon: CalendarClockIcon,
      title: 'No reservations right now',
      body: 'When a student reserves one of your listings, it moves here. Confirm the sale once you’ve handed it over.',
    },
  },
  {
    id: 'sold',
    status: 'Sold',
    label: 'Sold',
    empty: {
      icon: HandCoinsIcon,
      title: 'Nothing sold yet',
      body: 'Listings move here when you confirm a sale.',
    },
  },
]

/**
 * Everything the signed-in member has put up for sale, in every status, from GET /v1/members/{id}/listings.
 * Without ?tab= it opens where there's something to do: reserved first (a buyer is waiting), then on sale.
 */
export function MyListingsPage() {
  const { member } = useSession()
  const [params, setParams] = useSearchParams()
  const listings = useGetMyListings(member?.id ?? '', undefined, { query: { enabled: !!member } })
  const items = listings.data?.items
  // Read once when the page opens (render must stay pure), like My reservations.
  const [now] = useState(Date.now)
  // Rows blur in with the page; rows shown after switching tabs (frequent) appear without an entrance.
  const [revealed, setRevealed] = useState(false)

  const byStatus = (status: ListingStatus) => items?.filter((item) => item.status === status) ?? []
  const requested = tabs.find((t) => t.id === params.get('tab'))
  const current =
    requested ??
    tabs.find((t) => t.status === 'Reserved' && byStatus(t.status).length > 0) ??
    tabs.find((t) => t.status === 'Active')!
  const shown = byStatus(current.status)

  return (
    <PageTransition as="section" className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <Reveal as="header" className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="flex flex-col gap-1">
          <h1 className="font-display text-3xl sm:text-4xl">My listings</h1>
          <p className="text-pretty text-muted-foreground">Everything you’ve put up for sale. Only you can see drafts.</p>
        </div>
        <Button asChild variant="outline" className="shrink-0 self-start sm:self-auto">
          <Link to="/listings/new">
            <PlusIcon />
            Sell something
          </Link>
        </Button>
      </Reveal>

      <Tabs value={current.id} onValueChange={(id) => setParams({ tab: id })} className="gap-6">
        {/* Scrolls sideways on narrow screens instead of wrapping. */}
        <Reveal className="-mx-4 overflow-x-auto px-4 scrollbar-none sm:mx-0 sm:px-0">
          <TabsList aria-label="Filter by status">
            {tabs.map((t) => (
              <TabsTrigger key={t.id} value={t.id} className="px-3 pointer-coarse:px-4">
                {t.label}
                {items && <span className="tabular text-muted-foreground">{byStatus(t.status).length}</span>}
              </TabsTrigger>
            ))}
          </TabsList>
        </Reveal>

        <TabsContent value={current.id}>
          <ContentSwap
            loading={!items && !listings.isError}
            skeleton={
              <ul className="flex flex-col gap-3" aria-label="Loading your listings">
                {[0, 1, 2].map((i) => (
                  <li key={i}>
                    <RowSkeleton />
                  </li>
                ))}
              </ul>
            }
          >
            {listings.isError && !items ? (
              <Reveal>
                <Card className="items-center gap-3 px-6 py-12 text-center">
                  <p className="font-medium">Your listings didn’t load</p>
                  <p className="max-w-xs text-sm text-pretty text-muted-foreground">Check that the API is running, then try again.</p>
                  <Button variant="outline" className="mt-2" loading={listings.isFetching} onClick={() => listings.refetch()}>
                    <RotateCwIcon />
                    Try again
                  </Button>
                </Card>
              </Reveal>
            ) : shown.length === 0 ? (
              <Reveal initial={revealed ? false : undefined}>
                <Card className="items-center gap-3 px-6 py-12 text-center">
                  <current.empty.icon className="size-6 text-muted-foreground" aria-hidden />
                  <p className="font-medium">{current.empty.title}</p>
                  <p className="max-w-xs text-sm text-pretty text-muted-foreground">{current.empty.body}</p>
                  {(current.status === 'Draft' || current.status === 'Active') && (
                    <Button asChild variant="outline" className="mt-2">
                      <Link to="/listings/new">Sell something</Link>
                    </Button>
                  )}
                </Card>
              </Reveal>
            ) : (
              <RevealGroup as="ul" className="flex flex-col gap-3" onAnimationComplete={() => setRevealed(true)}>
                {shown.map((item) => (
                  <Reveal as="li" key={item.id} initial={revealed ? false : undefined}>
                    <ListingRow item={item} now={now} />
                  </Reveal>
                ))}
              </RevealGroup>
            )}
          </ContentSwap>
        </TabsContent>
      </Tabs>
    </PageTransition>
  )
}

/**
 * One of your listings. The title's link covers the row (opens the listing's page); the buttons
 * sit above it. The actions are the ones the API allows in that status.
 */
function ListingRow({ item, now }: { item: MyListingItem; now: number }) {
  const price = moneyParts(item.price, item.currency)
  const details = `${categorySingular[item.category]}, ${conditionLabel[item.condition].toLowerCase()}.`
  const { isLoading, hold, sale } = useReservationState(item, now)

  return (
    <Card interactive className="relative flex-col gap-4 px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex min-w-0 items-center gap-4">
        <RowThumbnail item={item} />
        <div className="flex min-w-0 flex-col gap-1">
          <p className="truncate font-medium">
            <Link to={`/listings/${item.id}`} className="outline-none after:absolute after:inset-0 after:content-['']">
              {item.title}
            </Link>
          </p>
          {item.status === 'Draft' || item.status === 'Active' ? (
            <p className="text-sm text-muted-foreground">
              {details}{' '}
              {item.status === 'Draft' ? 'Saved' : 'Listed'} <time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
            </p>
          ) : isLoading ? (
            <Skeleton className="h-3.5 w-56" aria-label="Loading the reservation" />
          ) : hold ? (
            <HoldNote hold={hold} now={now} />
          ) : sale ? (
            <SaleNote buyerId={sale.buyerId} soldAt={sale.soldAt} />
          ) : (
            <p className="text-sm text-pretty text-muted-foreground">
              {item.status === 'Sold' ? `${details} Sold.` : 'The buyer’s hold ended, so anyone can reserve it again.'}
            </p>
          )}
        </div>
      </div>
      <div className="flex shrink-0 items-center justify-between gap-4 sm:justify-end">
        <p className={item.status === 'Sold' ? 'whitespace-nowrap text-muted-foreground' : 'whitespace-nowrap'}>
          <span className="tabular font-display text-2xl leading-none">{price.amount}</span>
          <span className="ml-1 text-sm text-muted-foreground">{price.currency}</span>
        </p>
        <div className="relative z-10 flex gap-2">
          {item.status === 'Draft' ? (
            <>
              <EditButton id={item.id} />
              <PublishButton item={item} />
            </>
          ) : item.status === 'Active' ? (
            <EditButton id={item.id} />
          ) : item.status === 'Sold' ? (
            <Badge variant={statusBadge.Sold.variant}>{statusBadge.Sold.label}</Badge>
          ) : isLoading ? (
            <Skeleton className="h-8 w-28" />
          ) : hold ? (
            <ConfirmSaleButton listing={item} />
          ) : (
            // A lapsed hold can't be sold, and the API refuses edits until the server releases it.
            <Badge variant={statusBadge.Active.variant}>{statusBadge.Active.label}</Badge>
          )}
        </div>
      </div>
    </Card>
  )
}

/** The cover photo, or the category's icon for a listing without photos. */
function RowThumbnail({ item }: { item: MyListingItem }) {
  const Icon = categoryIcon[item.category]
  return (
    <div className="squircle grid size-14 shrink-0 place-items-center overflow-hidden rounded-md bg-muted">
      {item.coverPhotoUrl ? (
        <img src={item.coverPhotoUrl} alt="" width={56} height={56} loading="lazy" decoding="async" className="size-full object-cover" />
      ) : (
        <Icon className="size-5 text-muted-foreground opacity-60" aria-hidden />
      )}
    </div>
  )
}

/**
 * Reserved and sold listings: the current hold or the completed sale, read from the listing itself
 * (the list item has no reservation details). The server releases a lapsed hold lazily, so a
 * "Reserved" listing past its hold has no hold here: it's really back on sale.
 */
function useReservationState(item: MyListingItem, now: number) {
  const listing = useGetListingById(item.id, {
    query: { enabled: item.status === 'Reserved' || item.status === 'Sold' },
  })
  const reservations = listing.data?.reservations ?? []
  const hold = reservations.find((r) => r.status === 'Active' && Date.parse(r.expiresAt) > now)
  const confirmed = reservations.find((r) => r.status === 'Confirmed')
  const sale = confirmed && { buyerId: confirmed.buyerId, soldAt: listing.data?.soldAt ?? undefined }
  return { isLoading: listing.isPending, hold, sale }
}

function SaleNote({ buyerId, soldAt }: { buyerId: string; soldAt: string | undefined }) {
  const buyer = useBuyer(buyerId)
  if (buyer.isPending) return <Skeleton className="h-3.5 w-48" aria-label="Loading the buyer" />
  return (
    <p className="text-sm text-pretty text-muted-foreground">
      Sold to {buyer.data ? <span className="font-medium text-foreground">{buyer.data.displayName}</span> : 'a student'}
      {soldAt && (
        <>
          {' '}
          on <time dateTime={soldAt}>{formatDate(soldAt)}</time>
        </>
      )}
      .
    </p>
  )
}

function EditButton({ id }: { id: string }) {
  return (
    <Button asChild size="sm" variant="outline">
      <Link to={`/listings/${id}/edit`}>
        <PencilIcon />
        Edit
      </Link>
    </Button>
  )
}

function PublishButton({ item }: { item: MyListingItem }) {
  const navigate = useNavigate()
  const refreshListings = useRefreshListings()

  // Pessimistic: the server decides (it only publishes drafts). Errors use the global toast.
  const publish = usePublishListing({
    mutation: {
      onSuccess: () => {
        toast.success(`Published “${item.title}”`, {
          description: 'It’s on sale now.',
          action: { label: 'View', onClick: () => navigate(`/listings/${item.id}`) },
        })
        return refreshListings()
      },
    },
  })

  return (
    <Button size="sm" loading={publish.isPending} onClick={() => publish.mutate({ id: item.id })}>
      {publish.isPending ? 'Publishing…' : 'Publish'}
    </Button>
  )
}

function RowSkeleton() {
  return (
    <Card className="flex-row items-center justify-between gap-4 px-5 py-4">
      <div className="flex flex-col gap-2">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="h-3.5 w-56" />
      </div>
      <div className="flex items-center gap-4">
        <Skeleton className="h-6 w-16" />
        <Skeleton className="h-8 w-36" />
      </div>
    </Card>
  )
}
