import { BookOpenIcon, FileTextIcon, FlaskConicalIcon, LaptopIcon, type LucideIcon, PackageIcon } from 'lucide-react'

import type { ItemCondition, ListingCategory, ListingStatus, ReservationStatus } from '@/shared/api/generated/model'

export const categoryLabel: Record<ListingCategory, string> = {
  Textbook: 'Textbooks',
  ProblemSet: 'Problem sets',
  Laptop: 'Laptops',
  LabEquipment: 'Lab equipment',
  Other: 'Other',
}

export const categorySingular: Record<ListingCategory, string> = {
  Textbook: 'Textbook',
  ProblemSet: 'Problem set',
  Laptop: 'Laptop',
  LabEquipment: 'Lab equipment',
  Other: 'Other',
}

export const conditionLabel: Record<ItemCondition, string> = {
  New: 'New',
  Good: 'Good condition',
  Worn: 'Well used',
}

export const statusBadge: Record<ListingStatus, { label: string; variant: 'default' | 'secondary' | 'outline' }> = {
  Active: { label: 'Available', variant: 'secondary' },
  Reserved: { label: 'Reserved', variant: 'outline' },
  Sold: { label: 'Sold', variant: 'outline' },
  Draft: { label: 'Draft', variant: 'outline' },
}

/** A reservation as seen on a listing's page (the buyer's own view lives in My reservations). */
export const reservationBadge: Record<ReservationStatus, { label: string; variant: 'default' | 'secondary' | 'outline' }> = {
  Active: { label: 'Held', variant: 'default' },
  Confirmed: { label: 'Bought', variant: 'secondary' },
  Expired: { label: 'Expired', variant: 'outline' },
  Cancelled: { label: 'Cancelled', variant: 'outline' },
}

/** Stands in for the photo of a listing that has none yet. */
export const categoryIcon: Record<ListingCategory, LucideIcon> = {
  Textbook: BookOpenIcon,
  ProblemSet: FileTextIcon,
  Laptop: LaptopIcon,
  LabEquipment: FlaskConicalIcon,
  Other: PackageIcon,
}
