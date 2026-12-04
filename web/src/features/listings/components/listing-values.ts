import type { CreateListingRequest, GetListingByIdResponse, SuggestPriceRequest } from '@/shared/api/generated/model'
import { ItemCondition, ListingCategory } from '@/shared/api/generated/model'

// Values and conversions for ListingForm (kept out of the component file for fast refresh).
export const DEFAULT_CURRENCY = 'RON' // Money.DefaultCurrency

export type ListingFormValues = {
  title: string
  description: string
  category: ListingCategory
  condition: ItemCondition
  price: string
  originalPrice: string
  purchasedOn: string
}

export const emptyListing: ListingFormValues = {
  title: '',
  description: '',
  category: ListingCategory.Textbook,
  condition: ItemCondition.Good,
  price: '',
  originalPrice: '',
  purchasedOn: '',
}

/** The form's starting values for a listing loaded from the API (the edit page). */
export function listingToValues(listing: GetListingByIdResponse): ListingFormValues {
  return {
    title: listing.title,
    description: listing.description,
    category: listing.category,
    condition: listing.condition,
    price: String(listing.price),
    originalPrice: listing.originalPrice == null ? '' : String(listing.originalPrice),
    purchasedOn: listing.purchasedOn ?? '',
  }
}

/** Create and update take the same body. Optional fields are sent as null so an edit can clear them. */
export function valuesToRequest(values: ListingFormValues, currency: string): CreateListingRequest {
  return {
    title: values.title.trim(),
    description: values.description.trim() || null,
    category: values.category,
    condition: values.condition,
    price: Number(values.price),
    currency,
    originalPrice: values.originalPrice ? Number(values.originalPrice) : null,
    purchasedOn: values.purchasedOn || null,
  }
}

export function today() {
  const now = new Date()
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}

// Domain/Pricing/PricingFeatures.cs (MaxAgeInMonths).
export const MAX_SUGGESTION_AGE_MONTHS = 240

/**
 * Complete months between a calendar date ("2025-09-15") and today, counted like the API
 * (Listing.AgeInMonthsAt): a month only counts once its day of the month has come round again.
 */
export function ageInMonths(dateOnly: string, now = new Date()): number {
  const [year, month, day] = dateOnly.split('-').map(Number)
  let months = (now.getFullYear() - year) * 12 + now.getMonth() + 1 - month
  if (now.getDate() < day) months--
  return Math.max(0, months)
}

/**
 * The price-suggestion request for what's in the form, or what's still missing for one.
 * The model prices an item from its category, condition, age and what it cost new.
 */
export function suggestionRequest(
  values: ListingFormValues,
): { request: SuggestPriceRequest; missing?: never } | { request?: never; missing: string } {
  const listPrice = Number(values.originalPrice)
  const hasPrice = !!values.originalPrice && listPrice > 0
  const hasDate = !!values.purchasedOn && values.purchasedOn <= today()
  if (!hasPrice && !hasDate) return { missing: 'Add the original price and when you bought it to get a suggested price.' }
  if (!hasPrice) return { missing: 'Add the original price to get a suggested price.' }
  if (!hasDate) return { missing: 'Add when you bought it to get a suggested price.' }
  const age = ageInMonths(values.purchasedOn)
  if (age > MAX_SUGGESTION_AGE_MONTHS) return { missing: 'Suggestions only cover items bought in the last 20 years.' }
  return {
    request: {
      category: values.category,
      condition: values.condition,
      ageInMonths: age,
      listPrice: { amount: listPrice, currency: DEFAULT_CURRENCY },
    },
  }
}
