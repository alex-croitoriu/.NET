import type { ItemCondition, ListingCategory, ListingStatus } from '@/shared/api/generated/model'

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
