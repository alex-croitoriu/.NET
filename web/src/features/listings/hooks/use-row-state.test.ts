import { describe, expect, it } from 'vitest'

import { openingTab } from '../components/my-listings-tabs'
import { rowState } from './use-row-state'
import { aMyListingItem, aReservation } from '@/test/fixtures'

const NOW = Date.parse('2026-12-12T12:00:00Z')
const at = (hoursFromNow: number) => new Date(NOW + hoursFromNow * 3_600_000).toISOString()

describe('rowState', () => {
  it('drafts and listings on sale need nothing else, even while the listing would load', () => {
    expect(rowState(aMyListingItem({ status: 'Draft' }), undefined, true, NOW)).toEqual({ kind: 'draft' })
    expect(rowState(aMyListingItem({ status: 'Active' }), undefined, true, NOW)).toEqual({ kind: 'active' })
  })

  it('reserved and sold rows wait for the listing', () => {
    expect(rowState(aMyListingItem({ status: 'Reserved' }), undefined, true, NOW)).toEqual({ kind: 'loading' })
    expect(rowState(aMyListingItem({ status: 'Sold' }), undefined, true, NOW)).toEqual({ kind: 'loading' })
  })

  it('a running hold is held', () => {
    const hold = aReservation({ status: 'Active', expiresAt: at(2) })
    const others = [aReservation({ status: 'Expired', expiresAt: at(-30) }), aReservation({ status: 'Cancelled' })]
    expect(rowState(aMyListingItem({ status: 'Reserved' }), { reservations: [...others, hold], soldAt: null }, false, NOW)).toEqual({
      kind: 'held',
      hold,
    })
  })

  it('a hold that ran out is lapsed, even before the server releases it', () => {
    const lapsed = aReservation({ status: 'Active', expiresAt: at(-1) })
    expect(rowState(aMyListingItem({ status: 'Reserved' }), { reservations: [lapsed], soldAt: null }, false, NOW)).toEqual({
      kind: 'lapsed',
    })
  })

  it('a hold ending exactly now has ended', () => {
    const endingNow = aReservation({ status: 'Active', expiresAt: at(0) })
    expect(rowState(aMyListingItem({ status: 'Reserved' }), { reservations: [endingNow], soldAt: null }, false, NOW).kind).toBe('lapsed')
  })

  it('a confirmed reservation is a sale to that buyer', () => {
    const sale = aReservation({ status: 'Confirmed', buyerId: 'buyer-7' })
    expect(rowState(aMyListingItem({ status: 'Sold' }), { reservations: [sale], soldAt: '2026-12-01T12:00:00Z' }, false, NOW)).toEqual({
      kind: 'sold-to',
      buyerId: 'buyer-7',
      soldAt: '2026-12-01T12:00:00Z',
    })
  })

  it('a sale without a sold date leaves it out', () => {
    const sale = aReservation({ status: 'Confirmed' })
    expect(rowState(aMyListingItem({ status: 'Sold' }), { reservations: [sale], soldAt: null }, false, NOW)).toMatchObject({
      kind: 'sold-to',
      soldAt: undefined,
    })
  })

  it('a sold listing with no buyer on record is just sold', () => {
    expect(rowState(aMyListingItem({ status: 'Sold' }), { reservations: [], soldAt: null }, false, NOW)).toEqual({ kind: 'sold' })
  })

  it('a listing that failed to load counts as having no reservations', () => {
    expect(rowState(aMyListingItem({ status: 'Reserved' }), undefined, false, NOW)).toEqual({ kind: 'lapsed' })
    expect(rowState(aMyListingItem({ status: 'Sold' }), undefined, false, NOW)).toEqual({ kind: 'sold' })
  })
})

describe('openingTab', () => {
  const items = (...statuses: ('Draft' | 'Active' | 'Reserved' | 'Sold')[]) => statuses.map((status) => aMyListingItem({ status }))

  it('opens the tab in ?tab=', () => {
    expect(openingTab('sold', items('Reserved')).id).toBe('sold')
  })

  it('ignores an unknown ?tab=', () => {
    expect(openingTab('archive', items('Active')).id).toBe('on-sale')
  })

  it('otherwise opens Reserved when a buyer is waiting', () => {
    expect(openingTab(null, items('Draft', 'Active', 'Reserved')).id).toBe('reserved')
  })

  it('otherwise opens On sale, also before the listings load', () => {
    expect(openingTab(null, items('Draft', 'Sold')).id).toBe('on-sale')
    expect(openingTab(null, undefined).id).toBe('on-sale')
  })
})
