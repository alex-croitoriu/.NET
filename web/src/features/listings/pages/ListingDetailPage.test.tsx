import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { ListingDetailPage } from './ListingDetailPage'
import type { GetListingByIdResponse } from '@/shared/api/generated/model'
import { fakeApi, problem } from '@/test/fake-api'
import { aListing, aMember, aReservation } from '@/test/fixtures'
import { renderWithProviders } from '@/test/render'
import { signInAs } from '@/test/session'

const seller = aMember({ id: 'seller-1', displayName: 'Ana Pop' })
const buyer = aMember({ id: 'buyer-1', displayName: 'Ion Rusu', email: 'ion.rusu@campus.ro' })
const visitor = aMember({ id: 'visitor-1', displayName: 'Dana Ilie' })
const inHours = (hours: number) => new Date(Date.now() + hours * 3_600_000).toISOString()

function serve(listing: GetListingByIdResponse) {
  fakeApi.on('GET', '/v1/listings/:id', () => ({ body: listing }))
  fakeApi.on('GET', '/v1/members/:id', (req) => (req.pathParams.id === buyer.id ? { body: buyer } : problem(404)))
}

function renderPage() {
  return renderWithProviders(<ListingDetailPage />, { url: '/listings/l-1', path: '/listings/:id' })
}

const listing = (overrides: Partial<GetListingByIdResponse> = {}) =>
  aListing({ id: 'l-1', sellerId: seller.id, title: 'ThinkPad X1', price: 1500, ...overrides })

const held = (hours: number, buyerId = buyer.id) =>
  listing({ status: 'Reserved', reservations: [aReservation({ buyerId, expiresAt: inHours(hours) })] })

/** The side panel with the price and the actions. */
async function pricePanel() {
  const price = await screen.findByText('1,500')
  return price.closest('[data-slot="card"]') as HTMLElement
}

describe('ListingDetailPage', () => {
  describe('what a visitor or buyer can do', () => {
    it('a signed-out visitor is asked to sign in before reserving', async () => {
      serve(listing({ status: 'Active', originalPrice: 4200 }))
      renderPage()

      const panel = await pricePanel()
      expect(within(panel).getByText('RON 4,200', { exact: false })).toBeInTheDocument()
      expect(within(panel).getByText(/when bought new/)).toBeInTheDocument()
      expect(within(panel).getByRole('link', { name: 'Sign in to reserve' })).toHaveAttribute(
        'href',
        '/login?redirect=%2Flistings%2Fl-1',
      )
      expect(within(panel).getByText(/holds it for you for 48 hours/)).toBeInTheDocument()
    })

    it('a signed-in student can reserve a listing on sale', async () => {
      signInAs(visitor)
      serve(listing({ status: 'Active' }))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByRole('button', { name: 'Reserve' })).toBeInTheDocument()
    })

    it('a listing someone else holds says until when, without Reserve', async () => {
      signInAs(visitor)
      serve(held(5))
      renderPage()

      const panel = await pricePanel()
      expect(within(panel).getByText(/Another student reserved this until/)).toBeInTheDocument()
      expect(within(panel).queryByRole('button', { name: 'Reserve' })).not.toBeInTheDocument()
      expect(screen.getAllByText('Reserved').length).toBeGreaterThan(0)
    })

    it('the student holding it sees until when, and a link to their reservations', async () => {
      signInAs(buyer)
      serve(held(5))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByText(/Held for you until/)).toBeInTheDocument()
      expect(within(panel).getByRole('link', { name: 'My reservations' })).toHaveAttribute('href', '/reservations')
    })

    it('a hold that ran out counts as on sale again', async () => {
      signInAs(visitor)
      serve(held(-1))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByRole('button', { name: 'Reserve' })).toBeInTheDocument()
      expect(screen.getByText('Available')).toBeInTheDocument()
    })

    it('a sold listing says so', async () => {
      serve(listing({ status: 'Sold', soldAt: '2026-12-01T12:00:00Z', soldPrice: 1400 }))
      renderPage()

      const panel = await pricePanel()
      expect(within(panel).getByText('This item has been sold.')).toBeInTheDocument()
      expect(screen.getByText(/Dec 1, 2026/)).toBeInTheDocument()
    })

    it('an unpublished listing says so', async () => {
      serve(listing({ status: 'Draft' }))
      renderPage()

      expect(within(await pricePanel()).getByText('This listing isn’t published yet.')).toBeInTheDocument()
    })
  })

  describe('what the seller can do', () => {
    it('edits a listing on sale', async () => {
      signInAs(seller)
      serve(listing({ status: 'Active' }))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByRole('link', { name: 'Edit listing' })).toHaveAttribute('href', '/listings/l-1/edit')
      expect(within(panel).getByText('This is your listing. Changes show up for everyone as soon as you save.')).toBeInTheDocument()
      expect(within(panel).queryByRole('button', { name: 'Reserve' })).not.toBeInTheDocument()
    })

    it('publishes or edits a draft', async () => {
      signInAs(seller)
      serve(listing({ status: 'Draft' }))
      fakeApi.on('POST', '/v1/listings/:id/publish', () => ({ status: 204 }))
      const { user } = renderPage()

      const panel = await pricePanel()
      await user.click(await within(panel).findByRole('button', { name: 'Publish listing' }))
      expect(fakeApi.calls('POST', '/v1/listings/:id/publish')).toHaveLength(1)
      expect(within(panel).getByRole('link', { name: 'Edit listing' })).toBeInTheDocument()
      expect(within(panel).getByText('This is your draft. Nobody else can see it until you publish it.')).toBeInTheDocument()
    })

    it('confirms the sale of a held listing, seeing who holds it', async () => {
      signInAs(seller)
      serve(held(5))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByRole('button', { name: 'Confirm sale' })).toBeInTheDocument()
      expect(await within(panel).findByText('Ion Rusu')).toBeInTheDocument()
      expect(within(panel).queryByRole('link', { name: 'Edit listing' })).not.toBeInTheDocument()
    })

    it('can’t act on a listing whose hold ran out until the server releases it', async () => {
      signInAs(seller)
      serve(held(-1))
      renderPage()

      const panel = await pricePanel()
      expect(await within(panel).findByText('This is your listing. The buyer’s hold ended, so anyone can reserve it again.')).toBeInTheDocument()
      expect(within(panel).queryByRole('link', { name: 'Edit listing' })).not.toBeInTheDocument()
    })

    it('can’t edit a sold listing', async () => {
      signInAs(seller)
      serve(listing({ status: 'Sold' }))
      renderPage()

      expect(await within(await pricePanel()).findByText('This is your listing. It’s sold, so it can’t be edited.')).toBeInTheDocument()
    })
  })

  describe('details and reservations', () => {
    it('lists the facts and says when there’s no description', async () => {
      serve(listing({ description: '', condition: 'Worn', category: 'Laptop', originalPrice: 4200 }))
      renderPage()

      expect(await screen.findByRole('heading', { level: 1, name: 'ThinkPad X1' })).toBeInTheDocument()
      expect(screen.getByText('The seller didn’t add a description.')).toBeInTheDocument()
      const details = screen.getByRole('region', { name: 'Details' })
      expect(details).toHaveTextContent('CategoryLaptop')
      expect(details).toHaveTextContent('ConditionWell used')
      expect(details).toHaveTextContent('Listed')
    })

    it('the seller sees who reserved it; others see “Another student”, and the buyer sees “You”', async () => {
      const reservations = [aReservation({ buyerId: buyer.id, status: 'Expired', expiresAt: inHours(-30) })]

      signInAs(seller)
      serve(listing({ reservations }))
      const first = renderPage()
      const section = () => screen.getByRole('region', { name: 'Reservations' })
      expect(await screen.findByRole('heading', { name: 'Reservations' })).toBeInTheDocument()
      expect(await within(section()).findByText('Ion Rusu')).toBeInTheDocument()
      expect(within(section()).getByText('Expired')).toBeInTheDocument()
      first.unmount()

      signInAs(visitor)
      const second = renderPage()
      await screen.findByRole('heading', { name: 'Reservations' })
      expect(await within(section()).findByText('Another student')).toBeInTheDocument()
      second.unmount()

      signInAs(buyer)
      renderPage()
      await screen.findByRole('heading', { name: 'Reservations' })
      expect(await within(section()).findByText('You')).toBeInTheDocument()
    })
  })

  describe('when the listing isn’t there', () => {
    it('says it doesn’t exist', async () => {
      fakeApi.on('GET', '/v1/listings/:id', () => problem(404))
      renderPage()

      expect(await screen.findByRole('heading', { level: 1, name: 'This listing doesn’t exist' })).toBeInTheDocument()
    })

    it('offers to try again when it didn’t load', async () => {
      fakeApi.on('GET', '/v1/listings/:id', () => problem(500))
      renderPage()

      expect(await screen.findByRole('heading', { level: 1, name: 'This listing didn’t load' })).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    })
  })
})
