import { screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it } from 'vitest'

import { EditListingPage } from './EditListingPage'
import type { GetListingByIdResponse } from '@/shared/api/generated/model'
import { fakeApi, problem } from '@/test/fake-api'
import { aListing, aMember } from '@/test/fixtures'
import { renderWithProviders } from '@/test/render'
import { signInAs } from '@/test/session'

const seller = aMember({ id: 'seller-1' })

function serve(listing: GetListingByIdResponse) {
  fakeApi.on('GET', '/v1/listings/:id', () => ({ body: listing }))
}

function renderPage(id = 'l-1') {
  return renderWithProviders(<EditListingPage />, { url: `/listings/${id}/edit`, path: '/listings/:id/edit' })
}

const mine = (overrides: Partial<GetListingByIdResponse>) =>
  aListing({ id: 'l-1', sellerId: seller.id, title: 'Lab coat', price: 45, ...overrides })

beforeEach(() => signInAs(seller))

describe('EditListingPage', () => {
  describe('who can edit what', () => {
    it('refuses another student’s listing', async () => {
      serve(mine({ sellerId: 'someone-else' }))
      renderPage()

      expect(await screen.findByText('You can only edit your own listings')).toBeInTheDocument()
      expect(screen.getByText('This listing belongs to another student.')).toBeInTheDocument()
      expect(screen.queryByLabelText('Title')).not.toBeInTheDocument()
    })

    it('refuses a reserved listing', async () => {
      serve(mine({ status: 'Reserved' }))
      renderPage()

      expect(await screen.findByText('Reserved listings can’t be edited')).toBeInTheDocument()
      expect(screen.getByText('A buyer is holding it at the price they saw, so the details stay as they are.')).toBeInTheDocument()
    })

    it('refuses a sold listing', async () => {
      serve(mine({ status: 'Sold' }))
      renderPage()

      expect(await screen.findByText('Sold listings can’t be edited')).toBeInTheDocument()
      expect(screen.getByText('The sale is done, so the listing stays as the buyer saw it.')).toBeInTheDocument()
    })

    it('says when the listing doesn’t exist', async () => {
      fakeApi.on('GET', '/v1/listings/:id', () => problem(404))
      renderPage()

      expect(await screen.findByText('This listing doesn’t exist')).toBeInTheDocument()
      expect(screen.getByRole('link', { name: 'Browse listings' })).toHaveAttribute('href', '/listings')
    })

    it('shows the API’s message when the listing doesn’t load', async () => {
      fakeApi.on('GET', '/v1/listings/:id', () => problem(400, 'The id is not valid.'))
      renderPage()

      expect(await screen.findByText('This listing didn’t load')).toBeInTheDocument()
      expect(screen.getByText('The id is not valid.')).toBeInTheDocument()
    })
  })

  describe('a draft', () => {
    it('goes back to My listings and can be saved or published', async () => {
      serve(mine({ status: 'Draft' }))
      renderPage()

      expect(await screen.findByLabelText('Title')).toHaveValue('Lab coat')
      expect(screen.getByRole('link', { name: 'My listings' })).toHaveAttribute('href', '/my-listings?tab=drafts')
      expect(screen.getByText('It’s a draft: save your changes, or publish it so other students can reserve it.')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Publish listing' })).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Save draft' })).toBeInTheDocument()
      expect(screen.getByRole('heading', { name: 'Not sure what to ask?' })).toBeInTheDocument()
    })

    it('publishing saves the changes first, then publishes', async () => {
      serve(mine({ status: 'Draft' }))
      fakeApi.on('PUT', '/v1/listings/:id', (req) => ({ body: { ...mine({ status: 'Draft' }), ...(req.body as object) } }))
      fakeApi.on('POST', '/v1/listings/:id/publish', () => ({ status: 204 }))
      const { user, router } = renderPage()

      await user.click(await screen.findByRole('button', { name: 'Publish listing' }))

      await waitFor(() => expect(router.state.location.pathname).toBe('/listings/l-1'))
      expect(fakeApi.calls().map((c) => `${c.method} ${c.path}`)).toEqual(
        expect.arrayContaining(['PUT /v1/listings/l-1', 'POST /v1/listings/l-1/publish']),
      )
      const order = fakeApi.calls().filter((c) => c.method !== 'GET').map((c) => c.method)
      expect(order).toEqual(['PUT', 'POST'])
    })

    it('says the changes were saved when only publishing failed', async () => {
      serve(mine({ status: 'Draft' }))
      fakeApi.on('PUT', '/v1/listings/:id', () => ({ body: mine({ status: 'Draft' }) }))
      fakeApi.on('POST', '/v1/listings/:id/publish', () => problem(409, 'Only drafts can be published.'))
      const { user } = renderPage()

      await user.click(await screen.findByRole('button', { name: 'Publish listing' }))

      expect(await screen.findByRole('alert')).toHaveTextContent(
        'Saved your changes, but the listing couldn’t be published: Only drafts can be published.',
      )
    })
  })

  describe('a listing on sale', () => {
    it('goes back to the listing and can only be saved', async () => {
      serve(mine({ status: 'Active' }))
      renderPage()

      await screen.findByLabelText('Title')
      expect(screen.getByRole('link', { name: 'Back to listing' })).toHaveAttribute('href', '/listings/l-1')
      expect(screen.getByText('Changes show up for everyone as soon as you save.')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Save changes' })).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Publish listing' })).not.toBeInTheDocument()
      expect(screen.getByRole('heading', { name: 'Is the price right?' })).toBeInTheDocument()
    })

    it('saves the changes and returns to the listing', async () => {
      serve(mine({ status: 'Active' }))
      fakeApi.on('PUT', '/v1/listings/:id', (req) => ({ body: { ...mine({ status: 'Active' }), ...(req.body as object) } }))
      const { user, router } = renderPage()

      const title = await screen.findByLabelText('Title')
      await user.clear(title)
      await user.type(title, 'Lab coat, size M')
      await user.click(screen.getByRole('button', { name: 'Save changes' }))

      await waitFor(() => expect(router.state.location.pathname).toBe('/listings/l-1'))
      expect(fakeApi.calls('PUT', '/v1/listings/:id')[0].body).toMatchObject({ title: 'Lab coat, size M', price: 45 })
    })

    it('shows why saving failed in the form', async () => {
      serve(mine({ status: 'Active' }))
      fakeApi.on('PUT', '/v1/listings/:id', () => problem(409, 'Someone else changed this listing. Reload and try again.'))
      const { user } = renderPage()

      await user.click(await screen.findByRole('button', { name: 'Save changes' }))

      expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this listing. Reload and try again.')
      expect(screen.getByRole('button', { name: 'Save changes' })).toBeEnabled()
    })
  })
})
