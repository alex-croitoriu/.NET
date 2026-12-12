import { runningHold } from '../components/holds'
import { useGetListingById } from '@/shared/api/generated/listings/listings'
import type { GetListingByIdResponse, MyListingItem, ReservationResponse } from '@/shared/api/generated/model'

/**
 * What a row on My listings shows. Drafts and listings on sale need nothing more than the list item;
 * reserved and sold ones need the listing itself (the list item has no reservation details).
 */
export type RowState =
  | { kind: 'draft' }
  | { kind: 'active' }
  | { kind: 'loading' }
  /** A buyer's hold is running: who and until when, and the seller can confirm the sale. */
  | { kind: 'held'; hold: ReservationResponse }
  /** A completed sale with its buyer. */
  | { kind: 'sold-to'; buyerId: string; soldAt: string | undefined }
  /** Sold, with no buyer on record. */
  | { kind: 'sold' }
  /**
   * Still "Reserved" but the hold has run out: the server releases a lapsed hold lazily, so it's really
   * back on sale (and can't be sold or edited until the server catches up).
   */
  | { kind: 'lapsed' }

export function rowState(
  item: MyListingItem,
  listing: Pick<GetListingByIdResponse, 'reservations' | 'soldAt'> | undefined,
  loading: boolean,
  now: number,
): RowState {
  if (item.status === 'Draft') return { kind: 'draft' }
  if (item.status === 'Active') return { kind: 'active' }
  if (loading) return { kind: 'loading' }
  const reservations = listing?.reservations ?? []
  const hold = runningHold(reservations, now)
  if (hold) return { kind: 'held', hold }
  const confirmed = reservations.find((r) => r.status === 'Confirmed')
  if (confirmed) return { kind: 'sold-to', buyerId: confirmed.buyerId, soldAt: listing?.soldAt ?? undefined }
  return item.status === 'Sold' ? { kind: 'sold' } : { kind: 'lapsed' }
}

/** The row's state, loading the listing (GET /v1/listings/{id}) only for reserved and sold rows. */
export function useRowState(item: MyListingItem, now: number): RowState {
  const listing = useGetListingById(item.id, {
    query: { enabled: item.status === 'Reserved' || item.status === 'Sold' },
  })
  return rowState(item, listing.data, listing.isPending, now)
}
