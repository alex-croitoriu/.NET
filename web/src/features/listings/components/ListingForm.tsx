import { AnimatePresence, motion } from 'motion/react'
import { type ChangeEvent, type FormEvent, type ReactNode, useRef, useState } from 'react'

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

type FieldName = 'title' | 'price' | 'originalPrice' | 'purchasedOn'

// The same rules as the domain (Listing.SetDetails), so most mistakes never reach the API.
function validate(values: ListingFormValues): Partial<Record<FieldName, string>> {
  const errors: Partial<Record<FieldName, string>> = {}
  if (!values.title.trim()) errors.title = 'Add a title.'
  const price = Number(values.price)
  if (!values.price) errors.price = 'Add a price.'
  else if (!Number.isFinite(price) || price <= 0) errors.price = 'The price must be more than 0.'
  if (values.originalPrice && !(Number(values.originalPrice) > 0))
    errors.originalPrice = 'The original price must be more than 0, or leave it empty.'
  if (values.purchasedOn && values.purchasedOn > today()) errors.purchasedOn = 'The purchase date can’t be in the future.'
  return errors
}

// Matches the order on screen, so a failed submit focuses the topmost invalid field.
const order: FieldName[] = ['title', 'originalPrice', 'purchasedOn', 'price']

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
  const [values, setValues] = useState(initialValues)
  const [touched, setTouched] = useState<Partial<Record<FieldName, boolean>>>({})
  const refs = useRef<Partial<Record<FieldName, HTMLInputElement | null>>>({})
  const errors = validate(values)
  const shown = (name: FieldName) => (touched[name] ? errors[name] : undefined)

  function set<K extends keyof ListingFormValues>(name: K, value: ListingFormValues[K]) {
    setValues((current) => ({ ...current, [name]: value }))
  }

  function control(name: FieldName, hint?: boolean) {
    const message = shown(name)
    return {
      id: name,
      name,
      ref: (el: HTMLInputElement | null) => {
        refs.current[name] = el
      },
      value: values[name],
      onChange: (e: ChangeEvent<HTMLInputElement>) => set(name, e.target.value),
      onBlur: () => setTouched((t) => ({ ...t, [name]: true })),
      'aria-invalid': message ? true : undefined,
      'aria-describedby': message ? `${name}-error` : hint ? `${name}-hint` : undefined,
    }
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const submitter = (event.nativeEvent as SubmitEvent).submitter as HTMLButtonElement | null
    const intent = submitter?.value ?? ''
    const invalid = order.find((name) => errors[name])
    if (invalid) {
      setTouched({ title: true, price: true, originalPrice: true, purchasedOn: true })
      refs.current[invalid]?.focus()
      return
    }
    onSubmit(values, intent)
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-5">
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

      <div className="grid gap-5 sm:grid-cols-2">
        <Field id="category" label="Category">
          <Select value={values.category} onValueChange={(v) => set('category', v as ListingCategory)}>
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
          <Select value={values.condition} onValueChange={(v) => set('condition', v as ItemCondition)}>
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
              setTouched((t) => ({ ...t, price: true }))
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
