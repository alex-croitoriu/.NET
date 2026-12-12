import { type ChangeEvent, type FormEvent, useRef, useState } from 'react'

import { type ListingFormValues, today } from '../components/listing-values'

export type FieldName = 'title' | 'price' | 'originalPrice' | 'purchasedOn'

// The same rules as the domain (Listing.SetDetails), so most mistakes never reach the API.
export function validate(values: ListingFormValues): Partial<Record<FieldName, string>> {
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
 * The listing form's values and validation. A field's message shows once it has been left (`touch`) or
 * the form submitted, then updates live; a submit with errors focuses the first invalid field and never
 * calls `onSubmit`. `control(name)` gives an input its value, handlers, ref and ARIA wiring.
 */
export function useListingForm(initialValues: ListingFormValues, onSubmit: (values: ListingFormValues, intent: string) => void) {
  const [values, setValues] = useState(initialValues)
  const [touched, setTouched] = useState<Partial<Record<FieldName, boolean>>>({})
  const refs = useRef<Partial<Record<FieldName, HTMLInputElement | null>>>({})
  const errors = validate(values)
  const shown = (name: FieldName) => (touched[name] ? errors[name] : undefined)

  function set<K extends keyof ListingFormValues>(name: K, value: ListingFormValues[K]) {
    setValues((current) => ({ ...current, [name]: value }))
  }

  function touch(name: FieldName) {
    setTouched((t) => ({ ...t, [name]: true }))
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
      onBlur: () => touch(name),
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

  return { values, set, touch, shown, control, handleSubmit }
}
