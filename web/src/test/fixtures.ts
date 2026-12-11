/**
 * API responses for tests, shaped by the generated models: override only what a test is about.
 *
 *   fakeApi.on('GET', '/v1/listings', () => ({ body: aListingsPage([aListingSummary({ title: 'Lab coat' })]) }))
 */
import type { GetListingsResponse, ListingSummary, SuggestPriceResponse } from '@/shared/api/generated/model'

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
