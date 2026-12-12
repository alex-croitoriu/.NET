import { AnimatePresence, motion } from 'motion/react'
import type { ReactNode } from 'react'

import { useListingForm } from '../hooks/use-listing-form'
import { categorySingular, conditionLabel } from './labels'
import { type ListingFormValues, today } from './listing-values'
import { PriceSuggestion } from './PriceSuggestion'
import { ItemCondition, ListingCategory } from '@/shared/api/generated/model'
import { fadeUp } from '@/shared/lib/motion'
import { Field } from '@/shared/ui/field'
import { Input } from '@/shared/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select'
import { Textarea } from '@/shared/ui/textarea'

// Domain/Listings/Listing.cs
const MAX_TITLE = 120
const MAX_DESCRIPTION = 2000

/**
 * The fields of a listing, shared by "Sell something" and "Edit listing". The page supplies the submit
 * buttons; each one carries an `intent` value (`name="intent"`), passed back to `onSubmit`, and
 * the Photos field (`photos`, a <PhotoPicker>), shown first.
 * Field errors appear once a field is left or the form is submitted, then update live; a submit with
 * errors focuses the first invalid field and never calls the API. Server errors go in `error`.
 */
export function ListingForm({
  initialValues,
  currency,
  error,
  autoFocus = false,
  onSubmit,
  actions,
  photos,
  suggestPrice,
}: {
  initialValues: ListingFormValues
  currency: string
  error: string | null
  autoFocus?: boolean
  onSubmit: (values: ListingFormValues, intent: string) => void
  actions: ReactNode
  photos?: ReactNode
  /**
   * Offer a price suggestion under the Price field: `new` on Sell something and for drafts, `on-sale` for
   * a published listing (worded as a second look). Never for reserved or sold listings (not editable).
   */
  suggestPrice?: 'new' | 'on-sale'
}) {
  const { values, set, touch, shown, control, handleSubmit } = useListingForm(initialValues, onSubmit)

  return (
    <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-5">
      <FormAlert error={error} />

      {photos}

      <Field id="title" label="Title" error={shown('title')}>
        <Input {...control('title')} maxLength={MAX_TITLE} placeholder="Calculus I, 3rd edition" autoFocus={autoFocus} />
      </Field>

      <Field id="description" label="Description">
        <Textarea
          id="description"
          name="description"
          value={values.description}
          onChange={(e) => set('description', e.target.value)}
          maxLength={MAX_DESCRIPTION}
          rows={4}
          placeholder="Barely used, no notes inside. Pick up near the library."
        />
      </Field>

      <ItemFields
        category={values.category}
        condition={values.condition}
        onCategory={(v) => set('category', v)}
        onCondition={(v) => set('condition', v)}
      />

      <div className="grid gap-5 sm:grid-cols-2">
        <Field id="originalPrice" label="Original price" hint="Optional. What you paid new." error={shown('originalPrice')}>
          <MoneyInput currency={currency}>
            <Input
              {...control('originalPrice', true)}
              type="number"
              inputMode="decimal"
              min="0.01"
              step="0.01"
              placeholder="120"
              className="tabular pr-14"
            />
          </MoneyInput>
        </Field>
        <Field id="purchasedOn" label="Bought on" hint="Optional. Shows buyers how old it is." error={shown('purchasedOn')}>
          <Input {...control('purchasedOn', true)} type="date" max={today()} className="tabular" />
        </Field>
      </div>

      {/* Price comes last: what the item is and what it cost new come first, so the price (and the
          suggestion, on Sell something) can build on them. */}
      <div className="flex flex-col gap-3">
        <Field id="price" label="Price" error={shown('price')}>
          <MoneyInput currency={currency}>
            <Input {...control('price')} type="number" inputMode="decimal" min="0.01" step="0.01" placeholder="45" className="tabular pr-14" />
          </MoneyInput>
        </Field>
        {suggestPrice && (
          <PriceSuggestion
            values={values}
            onSale={suggestPrice === 'on-sale'}
            onUse={(price) => {
              set('price', String(price))
              touch('price')
            }}
          />
        )}
      </div>

      <div className="flex flex-col gap-3 pt-1 sm:flex-row-reverse sm:justify-start">{actions}</div>
    </form>
  )
}

function MoneyInput({ currency, children }: { currency: string; children: ReactNode }) {
  return (
    <div className="relative">
      {children}
      <span className="pointer-events-none absolute inset-y-0 right-3 grid place-items-center text-sm text-muted-foreground">
        {currency}
      </span>
    </div>
  )
}

/** Server errors (ProblemDetails) above the fields. */
function FormAlert({ error }: { error: string | null }) {
  return (
    <AnimatePresence initial={false}>
      {error && (
        <motion.p
          key="error"
          role="alert"
          variants={fadeUp}
          initial="hidden"
          animate="visible"
          exit="exit"
          className="squircle rounded-md border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive dark:text-foreground"
        >
          {error}
        </motion.p>
      )}
    </AnimatePresence>
  )
}

/** What the item is: category and condition. */
function ItemFields({
  category,
  condition,
  onCategory,
  onCondition,
}: {
  category: ListingCategory
  condition: ItemCondition
  onCategory: (category: ListingCategory) => void
  onCondition: (condition: ItemCondition) => void
}) {
  return (
    <div className="grid gap-5 sm:grid-cols-2">
      <Field id="category" label="Category">
        <Select value={category} onValueChange={(v) => onCategory(v as ListingCategory)}>
          <SelectTrigger id="category" className="w-full">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {Object.values(ListingCategory).map((c) => (
              <SelectItem key={c} value={c}>
                {categorySingular[c]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </Field>
      <Field id="condition" label="Condition">
        <Select value={condition} onValueChange={(v) => onCondition(v as ItemCondition)}>
          <SelectTrigger id="condition" className="w-full">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {Object.values(ItemCondition).map((c) => (
              <SelectItem key={c} value={c}>
                {conditionLabel[c]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </Field>
    </div>
  )
}
