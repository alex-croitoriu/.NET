import type { GetListingByIdResponse } from '@/shared/api/generated/model'
import { problemMessage, problemStatus } from '@/shared/api/problem'

/** What Edit listing shows once the listing and the session have loaded. */
export type EditGate =
  | { kind: 'editable'; listing: GetListingByIdResponse }
  | { kind: 'not-yours' }
  /** Reserved and sold listings can't change: a buyer saw (or paid) this price. The API refuses edits too. */
  | { kind: 'locked'; status: 'Reserved' | 'Sold' }
  | { kind: 'not-found' }
  | { kind: 'failed'; message: string }
  /** Still loading, or nothing to show yet. */
  | { kind: 'none' }

export function editGate(
  listing: GetListingByIdResponse | undefined,
  memberId: string | undefined,
  error: unknown,
): EditGate {
  if (listing && memberId) {
    if (listing.sellerId !== memberId) return { kind: 'not-yours' }
    if (listing.status === 'Reserved' || listing.status === 'Sold') return { kind: 'locked', status: listing.status }
    return { kind: 'editable', listing }
  }
  if (problemStatus(error) === 404) return { kind: 'not-found' }
  if (error != null) return { kind: 'failed', message: problemMessage(error) }
  return { kind: 'none' }
}

/** Where Back and Cancel lead: a draft came from My listings, a listing on sale from its own page. */
export function editBackLink(listing: Pick<GetListingByIdResponse, 'id' | 'status'> | undefined, id: string) {
  return listing?.status === 'Draft'
    ? { to: '/my-listings?tab=drafts', label: 'My listings' }
    : { to: `/listings/${listing?.id ?? id}`, label: 'Back to listing' }
}

/** The step of saving an edit that failed: the listing itself, its photos, or publishing it afterwards. */
export type SaveStage = 'details' | 'photos' | 'publish'

/** The form's alert after a failed save. After the details saved, it says so: they aren't lost. */
export function saveErrorMessage(stage: SaveStage, error: unknown): string {
  const detail = problemMessage(error)
  switch (stage) {
    case 'details':
      return detail
    case 'photos':
      return `Saved your changes, but a photo couldn’t be saved: ${detail} Try again; photos that already saved won’t be sent twice.`
    case 'publish':
      return `Saved your changes, but the listing couldn’t be published: ${detail}`
  }
}
