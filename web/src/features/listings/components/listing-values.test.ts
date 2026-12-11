import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import {
  ageInMonths,
  emptyListing,
  type ListingFormValues,
  listingToValues,
  MAX_SUGGESTION_AGE_MONTHS,
  suggestionRequest,
  today,
  valuesToRequest,
} from './listing-values'
import type { GetListingByIdResponse } from '@/shared/api/generated/model'

const listing: GetListingByIdResponse = {
  id: 'l-1',
  sellerId: 'm-1',
  title: 'Calculus, 8th edition',
  description: 'A few notes in pencil.',
  category: 'Textbook',
  condition: 'Good',
  price: 80,
  currency: 'RON',
  status: 'Draft',
  version: 1,
  createdAt: '2026-11-01T10:00:00Z',
  reservations: [],
  originalPrice: 200,
  purchasedOn: '2025-09-15',
  soldPrice: null,
  soldAt: null,
  photos: [],
}

describe('listingToValues', () => {
  it('turns a listing into form values', () => {
    expect(listingToValues(listing)).toEqual({
      title: 'Calculus, 8th edition',
      description: 'A few notes in pencil.',
      category: 'Textbook',
      condition: 'Good',
      price: '80',
      originalPrice: '200',
      purchasedOn: '2025-09-15',
    })
  })

  it('leaves the optional fields empty when the listing has none', () => {
    const values = listingToValues({ ...listing, originalPrice: null, purchasedOn: null })
    expect(values.originalPrice).toBe('')
    expect(values.purchasedOn).toBe('')
  })
})

describe('valuesToRequest', () => {
  const values: ListingFormValues = {
    ...emptyListing,
    title: '  Lab coat  ',
    description: '  Size M ',
    category: 'LabEquipment',
    price: '45.5',
    originalPrice: '120',
    purchasedOn: '2026-02-01',
  }

  it('trims text and converts numbers', () => {
    expect(valuesToRequest(values, 'RON')).toEqual({
      title: 'Lab coat',
      description: 'Size M',
      category: 'LabEquipment',
      condition: 'Good',
      price: 45.5,
      currency: 'RON',
      originalPrice: 120,
      purchasedOn: '2026-02-01',
    })
  })

  it('sends empty optional fields as null, so an edit can clear them', () => {
    const request = valuesToRequest({ ...values, description: '   ', originalPrice: '', purchasedOn: '' }, 'RON')
    expect(request.description).toBeNull()
    expect(request.originalPrice).toBeNull()
    expect(request.purchasedOn).toBeNull()
  })
})

describe('ageInMonths', () => {
  // Local time, like the date input it reads.
  const now = new Date(2026, 11, 12)

  it.each([
    ['2026-12-12', 0],
    ['2026-11-12', 1],
    ['2026-11-13', 0],
    ['2025-12-12', 12],
    ['2025-12-13', 11],
    ['2024-01-31', 34],
  ])('bought on %s → %i complete months', (bought, months) => {
    expect(ageInMonths(bought, now)).toBe(months)
  })

  it('never goes below zero', () => {
    expect(ageInMonths('2027-03-01', now)).toBe(0)
  })
})

describe('with the clock at 12 Dec 2026', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date(2026, 11, 12, 15, 30))
  })
  afterEach(() => vi.useRealTimers())

  it('today() is the local calendar date', () => {
    expect(today()).toBe('2026-12-12')
  })

  describe('suggestionRequest', () => {
    const filled: ListingFormValues = {
      ...emptyListing,
      category: 'Laptop',
      condition: 'Worn',
      originalPrice: '3000',
      purchasedOn: '2024-12-12',
    }

    it('builds the request from category, condition, age and original price', () => {
      expect(suggestionRequest(filled)).toEqual({
        request: {
          category: 'Laptop',
          condition: 'Worn',
          ageInMonths: 24,
          listPrice: { amount: 3000, currency: 'RON' },
        },
      })
    })

    it('says both fields are missing', () => {
      expect(suggestionRequest({ ...filled, originalPrice: '', purchasedOn: '' })).toEqual({
        missing: 'Add the original price and when you bought it to get a suggested price.',
      })
    })

    it.each(['', '0', '-5'])('asks for the original price when it is "%s"', (originalPrice) => {
      expect(suggestionRequest({ ...filled, originalPrice }).missing).toBe(
        'Add the original price to get a suggested price.',
      )
    })

    it('asks for the purchase date when it is empty or in the future', () => {
      const message = 'Add when you bought it to get a suggested price.'
      expect(suggestionRequest({ ...filled, purchasedOn: '' }).missing).toBe(message)
      expect(suggestionRequest({ ...filled, purchasedOn: '2026-12-13' }).missing).toBe(message)
    })

    it('accepts an item bought today', () => {
      expect(suggestionRequest({ ...filled, purchasedOn: '2026-12-12' }).request?.ageInMonths).toBe(0)
    })

    it(`covers items up to ${MAX_SUGGESTION_AGE_MONTHS} months old and no older`, () => {
      expect(suggestionRequest({ ...filled, purchasedOn: '2006-12-12' }).request?.ageInMonths).toBe(240)
      expect(suggestionRequest({ ...filled, purchasedOn: '2006-11-12' }).missing).toBe(
        'Suggestions only cover items bought in the last 20 years.',
      )
    })
  })
})
