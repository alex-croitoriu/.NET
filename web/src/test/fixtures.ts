/**
 * API responses for tests, shaped by the generated models: override only what a test is about.
 *
 *   fakeApi.on('GET', '/v1/listings', () => ({ body: aListingsPage([aListingSummary({ title: 'Lab coat' })]) }))
 */
import type {
  GetCurrentMemberResponse,
  GetListingByIdResponse,
  GetListingsResponse,
  ListingSummary,
  MyListingItem,
  ReservationResponse,
  SuggestPriceResponse,
} from '@/shared/api/generated/model'

let nextId = 1

export function aListingSummary(overrides: Partial<ListingSummary> = {}): ListingSummary {
  const id = `listing-${nextId++}`
  return {
    id,
    sellerId: 'seller-1',
    title: `Listing ${id}`,
    category: 'Textbook',
    condition: 'Good',
    price: 50,
    currency: 'RON',
    status: 'Active',
    coverPhotoUrl: null,
    ...overrides,
  }
}

/** One page of GET /v1/listings. `totalCount` defaults to the number of items. */
export function aListingsPage(
  items: ListingSummary[],
  { page = 1, pageSize = 12, totalCount = items.length }: Partial<Omit<GetListingsResponse, 'items'>> = {},
): GetListingsResponse {
  return { items, page, pageSize, totalCount }
}

export function aSuggestion(overrides: Partial<SuggestPriceResponse> = {}): SuggestPriceResponse {
  return {
    suggestedPrice: 120,
    minPrice: 90,
    maxPrice: 150,
    currency: 'RON',
    basis: 'Model',
    warning: null,
    modelDataSource: 'synthetic',
    modelTrainedAt: '2026-12-01T00:00:00Z',
    note: '',
    ...overrides,
  }
}

export function aMember(overrides: Partial<GetCurrentMemberResponse> = {}): GetCurrentMemberResponse {
  const id = `member-${nextId++}`
  return {
    id,
    displayName: `Student ${id}`,
    email: `${id}@campus.ro`,
    createdAt: '2026-09-01T10:00:00Z',
    ...overrides,
  }
}

/** One row of GET /v1/members/{id}/listings. */
export function aMyListingItem(overrides: Partial<MyListingItem> = {}): MyListingItem {
  const id = `listing-${nextId++}`
  return {
    id,
    title: `Listing ${id}`,
    category: 'Textbook',
    condition: 'Good',
    price: 50,
    currency: 'RON',
    status: 'Active',
    createdAt: '2026-11-20T10:00:00Z',
    coverPhotoUrl: null,
    ...overrides,
  }
}

/** GET /v1/listings/{id}. */
export function aListing(overrides: Partial<GetListingByIdResponse> = {}): GetListingByIdResponse {
  const id = `listing-${nextId++}`
  return {
    id,
    sellerId: 'seller-1',
    title: `Listing ${id}`,
    description: '',
    category: 'Textbook',
    condition: 'Good',
    price: 50,
    currency: 'RON',
    status: 'Active',
    version: 1,
    createdAt: '2026-11-20T10:00:00Z',
    reservations: [],
    originalPrice: null,
    purchasedOn: null,
    soldPrice: null,
    soldAt: null,
    photos: [],
    ...overrides,
  }
}

export function aReservation(overrides: Partial<ReservationResponse> = {}): ReservationResponse {
  return {
    id: `reservation-${nextId++}`,
    buyerId: 'buyer-1',
    status: 'Active',
    createdAt: '2026-12-11T10:00:00Z',
    expiresAt: '2026-12-13T10:00:00Z',
    ...overrides,
  }
}
