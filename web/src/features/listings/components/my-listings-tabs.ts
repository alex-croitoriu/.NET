import { CalendarClockIcon, FilePenLineIcon, HandCoinsIcon, type LucideIcon, StoreIcon } from 'lucide-react'

import type { ListingStatus, MyListingItem } from '@/shared/api/generated/model'

export type MyListingsTab = {
  /** The ?tab= value. */
  id: string
  status: ListingStatus
  label: string
  empty: { icon: LucideIcon; title: string; body: string }
}

/** One tab per status on My listings, in the order a listing moves through them. */
export const myListingsTabs: MyListingsTab[] = [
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

export function listingsIn(items: MyListingItem[] | undefined, status: ListingStatus): MyListingItem[] {
  return items?.filter((item) => item.status === status) ?? []
}

/**
 * The tab to show: the one in ?tab=, otherwise where there's something to do: Reserved when a buyer is
 * waiting, then On sale.
 */
export function openingTab(requested: string | null, items: MyListingItem[] | undefined): MyListingsTab {
  const byId = (id: string) => myListingsTabs.find((t) => t.id === id)
  return (
    (requested ? byId(requested) : undefined) ??
    (listingsIn(items, 'Reserved').length > 0 ? byId('reserved') : undefined) ??
    byId('on-sale')!
  )
}
