import { PencilIcon } from 'lucide-react'
import { Link, useNavigate } from 'react-router'
import { toast } from 'sonner'

import { type RowState, useRowState } from '../hooks/use-row-state'
import { useBuyer } from '../hooks/use-buyer'
import { useRefreshListings } from '../hooks/use-refresh-listings'
import { ConfirmSaleButton } from './ConfirmSaleButton'
import { HoldNote } from './HoldNote'
import { categoryIcon, categorySingular, conditionLabel, statusBadge } from './labels'
import { usePublishListing } from '@/shared/api/generated/listings/listings'
import type { MyListingItem } from '@/shared/api/generated/model'
import { formatDate, moneyParts } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/badge'
import { Button } from '@/shared/ui/button'
import { Card } from '@/shared/ui/card'
import { Skeleton } from '@/shared/ui/skeleton'

/**
 * One of your listings on My listings. The title's link covers the row (opens the listing's page); the
 * buttons sit above it. The note and actions follow the row's state (useRowState): the actions are the
 * ones the API allows in that status.
 */
export function MyListingRow({ item, now }: { item: MyListingItem; now: number }) {
  const price = moneyParts(item.price, item.currency)
  const state = useRowState(item, now)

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
          <RowNote item={item} state={state} now={now} />
        </div>
      </div>
      <div className="flex shrink-0 items-center justify-between gap-4 sm:justify-end">
        <p className={item.status === 'Sold' ? 'whitespace-nowrap text-muted-foreground' : 'whitespace-nowrap'}>
          <span className="tabular font-display text-2xl leading-none">{price.amount}</span>
          <span className="ml-1 text-sm text-muted-foreground">{price.currency}</span>
        </p>
        <div className="relative z-10 flex gap-2">
          <RowActions item={item} state={state} />
        </div>
      </div>
    </Card>
  )
}

export function MyListingRowSkeleton() {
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

/** "Textbook, good condition." */
const details = (item: MyListingItem) =>
  `${categorySingular[item.category]}, ${conditionLabel[item.condition].toLowerCase()}.`

/** The line under the title: when it was saved or listed, who holds or bought it, or that the hold ended. */
function RowNote({ item, state, now }: { item: MyListingItem; state: RowState; now: number }) {
  switch (state.kind) {
    case 'draft':
    case 'active':
      return (
        <p className="text-sm text-muted-foreground">
          {details(item)} {state.kind === 'draft' ? 'Saved' : 'Listed'}{' '}
          <time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
        </p>
      )
    case 'loading':
      return <Skeleton className="h-3.5 w-56" aria-label="Loading the reservation" />
    case 'held':
      return <HoldNote hold={state.hold} now={now} />
    case 'sold-to':
      return <SaleNote buyerId={state.buyerId} soldAt={state.soldAt} />
    case 'sold':
      return <p className="text-sm text-pretty text-muted-foreground">{details(item)} Sold.</p>
    case 'lapsed':
      return <p className="text-sm text-pretty text-muted-foreground">The buyer’s hold ended, so anyone can reserve it again.</p>
  }
}

/** Edit and Publish for drafts, Edit on sale, Confirm sale during a hold; otherwise just the status. */
function RowActions({ item, state }: { item: MyListingItem; state: RowState }) {
  if (item.status === 'Sold') return <Badge variant={statusBadge.Sold.variant}>{statusBadge.Sold.label}</Badge>
  switch (state.kind) {
    case 'draft':
      return (
        <>
          <EditButton id={item.id} />
          <PublishButton item={item} />
        </>
      )
    case 'active':
      return <EditButton id={item.id} />
    case 'loading':
      return <Skeleton className="h-8 w-28" />
    case 'held':
      return <ConfirmSaleButton listing={item} />
    default:
      // A lapsed hold can't be sold, and the API refuses edits until the server releases it.
      return <Badge variant={statusBadge.Active.variant}>{statusBadge.Active.label}</Badge>
  }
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
