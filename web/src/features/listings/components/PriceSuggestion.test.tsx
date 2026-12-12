import { screen } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { emptyListing, type ListingFormValues } from './listing-values'
import { PriceSuggestion } from './PriceSuggestion'
import { deferred, fakeApi, problem } from '@/test/fake-api'
import { aSuggestion } from '@/test/fixtures'
import { renderWithProviders } from '@/test/render'

const SUGGEST = '/v1/listings/price-suggestion'

/** The "Use RON 120" button's name: Intl puts a no-break space after the currency code. */
const useButton = (amount: string) => ({ name: new RegExp(`^Use RON\\s${amount}$`) })

const filled: ListingFormValues = {
  ...emptyListing,
  title: 'ThinkPad X1',
  category: 'Laptop',
  condition: 'Worn',
  originalPrice: '3000',
  purchasedOn: '2024-12-12',
}

/** The bits of ListingForm the panel depends on: the fields it reads and the Price it fills. */
function FormHarness({ initial, onSale }: { initial: ListingFormValues; onSale?: boolean }) {
  const [values, setValues] = useState(initial)
  return (
    <>
      <label>
        Original price
        <input value={values.originalPrice} onChange={(e) => setValues({ ...values, originalPrice: e.target.value })} />
      </label>
      <label>
        Price
        <input value={values.price} onChange={(e) => setValues({ ...values, price: e.target.value })} />
      </label>
      <PriceSuggestion values={values} onSale={onSale} onUse={(price) => setValues({ ...values, price: String(price) })} />
    </>
  )
}

function renderPanel(initial: ListingFormValues = filled, onSale?: boolean) {
  return renderWithProviders(<FormHarness initial={initial} onSale={onSale} />)
}

beforeEach(() => {
  // Only the date: "Bought on" is compared with today. Real timers keep React Query and user-event going.
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 11, 12, 12))
})
afterEach(() => vi.useRealTimers())

describe('PriceSuggestion', () => {
  it('says what is missing and stays disabled until both optional fields are filled', () => {
    renderPanel({ ...filled, originalPrice: '', purchasedOn: '' })

    expect(screen.getByRole('heading', { name: 'Not sure what to ask?' })).toBeInTheDocument()
    expect(screen.getByText('Add the original price and when you bought it to get a suggested price.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Suggest a price' })).toBeDisabled()
    expect(fakeApi.calls()).toHaveLength(0)
  })

  it('asks the API with the form’s details and shows the price in whole RON, range rounded outwards', async () => {
    const answer = deferred({ body: aSuggestion({ suggestedPrice: 1849.6, minPrice: 1500.2, maxPrice: 2199.1 }) })
    fakeApi.on('POST', SUGGEST, answer.handler)
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByRole('button', { name: 'Suggesting…' })).toBeDisabled()
    expect(fakeApi.calls('POST', SUGGEST)[0].body).toEqual({
      category: 'Laptop',
      condition: 'Worn',
      ageInMonths: 24,
      listPrice: { amount: 3000, currency: 'RON' },
    })

    answer.resolve()

    expect(await screen.findByText('1,850')).toBeInTheDocument()
    expect(screen.getByText('Likely between RON 1,500 and RON 2,200')).toBeInTheDocument()
    expect(screen.getByText('Based on what similar items have sold for. You set the final price.')).toBeInTheDocument()
    expect(screen.queryByText(/rough guess/)).not.toBeInTheDocument()
  })

  it('shows only the top of the range when the low end is the API’s 0.01 floor', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ suggestedPrice: 80, minPrice: 0.01, maxPrice: 299.5 }) }))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByText('Likely up to RON 300')).toBeInTheDocument()
  })

  it('never suggests less than 1 RON', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ suggestedPrice: 0.3, minPrice: 0.01, maxPrice: 4 }) }))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByRole('button', useButton('1'))).toBeInTheDocument()
  })

  it('adds its own caution when the suggestion is a cold start', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ basis: 'ColdStart', warning: 'ColdStart: Laptop/Worn' }) }))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByText('Few items like this have sold so far, so treat it as a rough guess.')).toBeInTheDocument()
    expect(screen.queryByText(/Laptop\/Worn/)).not.toBeInTheDocument()
  })

  it('“Use” fills in the price, then shows that it is set', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ suggestedPrice: 120 }) }))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))
    await user.click(await screen.findByRole('button', useButton('120')))

    expect(screen.getByLabelText('Price')).toHaveValue('120')
    expect(screen.getByRole('button', { name: 'Price set' })).toBeDisabled()
  })

  it('marks the suggestion out of date when the details change, and asks again', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ suggestedPrice: 120 }) }))
    const { user } = renderPanel()
    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))
    await screen.findByRole('button', useButton('120'))

    await user.type(screen.getByLabelText('Original price'), '0')

    expect(screen.getByText('You changed the details since the last suggestion.')).toBeInTheDocument()
    expect(screen.queryByRole('button', useButton('120'))).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Suggest again' }))

    await screen.findByRole('button', useButton('120'))
    expect(fakeApi.calls('POST', SUGGEST).at(-1)?.body).toMatchObject({ listPrice: { amount: 30000 } })
  })

  it('says what is missing again when a field is cleared after a suggestion, offering to ask again', async () => {
    fakeApi.on('POST', SUGGEST, () => ({ body: aSuggestion({ suggestedPrice: 120 }) }))
    const { user } = renderPanel()
    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))
    await screen.findByRole('button', useButton('120'))

    await user.clear(screen.getByLabelText('Original price'))

    expect(screen.getByText('Add the original price to get a suggested price.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Suggest again' })).toBeDisabled()
  })

  it('says suggestions are unavailable when the model isn’t loaded (503)', async () => {
    fakeApi.on('POST', SUGGEST, () => problem(503, 'The price model is not loaded.'))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByText('Price suggestions aren’t available right now. Set your own price.')).toBeInTheDocument()
    expect(screen.queryByText('The price model is not loaded.')).not.toBeInTheDocument()
  })

  it('shows other errors from the API in the panel', async () => {
    fakeApi.on('POST', SUGGEST, () => problem(400, 'The list price must be positive.'))
    const { user } = renderPanel()

    await user.click(screen.getByRole('button', { name: 'Suggest a price' }))

    expect(await screen.findByText('The list price must be positive.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Suggest a price' })).toBeEnabled()
  })

  it('words it as a second look for a listing already on sale', () => {
    renderPanel(filled, true)

    expect(screen.getByRole('heading', { name: 'Is the price right?' })).toBeInTheDocument()
    expect(screen.getByText('Compare it with what similar items have sold for.')).toBeInTheDocument()
  })
})
