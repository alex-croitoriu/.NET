import { screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

import { emptyListing, type ListingFormValues } from './listing-values'
import { ListingForm } from './ListingForm'
import { Button } from '@/shared/ui/button'
import { renderWithProviders } from '@/test/render'

function renderForm(initialValues: Partial<ListingFormValues> = {}, error: string | null = null) {
  const onSubmit = vi.fn()
  const view = renderWithProviders(
    <ListingForm
      initialValues={{ ...emptyListing, ...initialValues }}
      currency="RON"
      error={error}
      onSubmit={onSubmit}
      actions={
        <>
          <Button type="submit" name="intent" value="publish">
            Publish listing
          </Button>
          <Button type="submit" name="intent" value="draft">
            Save as draft
          </Button>
        </>
      }
    />,
  )
  return { ...view, onSubmit }
}

describe('ListingForm', () => {
  it('a submit with mistakes shows every message, focuses the first field and doesn’t submit', async () => {
    const { user, onSubmit } = renderForm()

    await user.click(screen.getByRole('button', { name: 'Publish listing' }))

    expect(onSubmit).not.toHaveBeenCalled()
    expect(screen.getByText('Add a title.')).toBeInTheDocument()
    expect(screen.getByText('Add a price.')).toBeInTheDocument()
    expect(screen.getByLabelText('Title')).toHaveFocus()
    expect(screen.getByLabelText('Title')).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByLabelText('Title')).toHaveAttribute('aria-describedby', 'title-error')
  })

  it('focuses the topmost invalid field in screen order', async () => {
    const { user } = renderForm({ title: 'Lab coat', originalPrice: '-3' })

    await user.click(screen.getByRole('button', { name: 'Publish listing' }))

    expect(screen.getByLabelText('Original price')).toHaveFocus()
    expect(screen.getByText('The original price must be more than 0, or leave it empty.')).toBeInTheDocument()
  })

  it('shows a field’s message only once it’s left, then updates it live', async () => {
    const { user } = renderForm()
    const price = screen.getByLabelText('Price')

    await user.type(price, '0')
    expect(screen.queryByText('The price must be more than 0.')).not.toBeInTheDocument()

    await user.tab()
    expect(screen.getByText('The price must be more than 0.')).toBeInTheDocument()

    await user.type(price, '.5')
    expect(screen.queryByText('The price must be more than 0.')).not.toBeInTheDocument()
  })

  it('refuses a purchase date in the future', async () => {
    const { user } = renderForm({ title: 'Lab coat', price: '45', purchasedOn: '2999-01-01' })

    await user.click(screen.getByRole('button', { name: 'Publish listing' }))

    expect(screen.getByText('The purchase date can’t be in the future.')).toBeInTheDocument()
    expect(screen.getByLabelText('Bought on')).toHaveFocus()
  })

  it('optional fields point at their hint until they have a mistake', () => {
    renderForm()
    expect(screen.getByLabelText('Original price')).toHaveAttribute('aria-describedby', 'originalPrice-hint')
    expect(screen.getByLabelText('Price')).not.toHaveAttribute('aria-describedby')
  })

  it('passes the values and the pressed button’s intent', async () => {
    const { user, onSubmit } = renderForm({ title: 'Lab coat', price: '45' })

    await user.type(screen.getByLabelText('Description'), 'Size M')
    await user.click(screen.getByRole('button', { name: 'Save as draft' }))

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ title: 'Lab coat', price: '45', description: 'Size M' }), 'draft')
  })

  it('shows the server’s error as an alert', () => {
    renderForm({}, 'Someone else changed this listing.')
    expect(screen.getByRole('alert')).toHaveTextContent('Someone else changed this listing.')
  })
})
