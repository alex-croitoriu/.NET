import type { CreateListingRequest, GetListingByIdResponse } from '@/shared/api/generated/model'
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
