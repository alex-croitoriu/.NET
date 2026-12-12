import { screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, expect, it } from 'vitest'

import { MyListingsPage } from './MyListingsPage'
import type { GetListingByIdResponse, MyListingItem } from '@/shared/api/generated/model'
import { fakeApi, problem } from '@/test/fake-api'
import { aListing, aMember, aMyListingItem, aReservation } from '@/test/fixtures'
import { renderWithProviders } from '@/test/render'
import { signInAs } from '@/test/session'

const seller = aMember({ id: 'seller-1', displayName: 'Ana Pop' })
const buyer = aMember({ id: 'buyer-1', displayName: 'Ion Rusu', email: 'ion.rusu@campus.ro' })
const HOUR = 60 * 60_000
const inHours = (hours: number) => new Date(Date.now() + hours * HOUR).toISOString()

/** The seller's listings, and the full listing (with reservations) for those the page looks up. */
function serve(items: MyListingItem[], details: GetListingByIdResponse[] = []) {
  fakeApi.on('GET', '/v1/members/:id/listings', () => ({ body: { items } }))
  fakeApi.on('GET', '/v1/listings/:id', (req) => {
    const listing = details.find((d) => d.id === req.pathParams.id)
    return listing ? { body: listing } : problem(404)
  })
  fakeApi.on('GET', '/v1/members/:id', (req) => (req.pathParams.id === buyer.id ? { body: buyer } : problem(404)))
}

function renderPage(url = '/my-listings') {
  return renderWithProviders(<MyListingsPage />, { url, path: '/my-listings' })
}

/** The row whose title links to the listing. */
async function findRow(title: string) {
  await screen.findByRole('link', { name: title })
  return screen.getAllByRole('listitem').find((li) => within(li).queryByRole('link', { name: title }))!
}

const tab = (name: RegExp) => screen.getByRole('tab', { name })

beforeEach(() => signInAs(seller))

describe('MyListingsPage', () => {
  it('asks for the signed-in member’s listings and counts them per status', async () => {
    serve([
      aMyListingItem({ status: 'Draft' }),
      aMyListingItem({ status: 'Active' }),
      aMyListingItem({ status: 'Active' }),
      aMyListingItem({ status: 'Sold' }),
    ])
    renderPage()

    await waitFor(() => expect(tab(/^On sale/)).toHaveTextContent('On sale2'))
    expect(tab(/^Drafts/)).toHaveTextContent('Drafts1')
    expect(tab(/^Reserved/)).toHaveTextContent('Reserved0')
    expect(tab(/^Sold/)).toHaveTextContent('Sold1')
    expect(fakeApi.calls('GET', '/v1/members/:id/listings')[0].path).toBe('/v1/members/seller-1/listings')
  })

  it('opens on Reserved when a buyer is waiting, otherwise on On sale', async () => {
    serve([aMyListingItem({ status: 'Active' }), aMyListingItem({ status: 'Reserved' })])
    renderPage()
    await waitFor(() => expect(tab(/^Reserved/)).toHaveAttribute('aria-selected', 'true'))
  })

  it('opens on On sale when nothing is reserved', async () => {
    serve([aMyListingItem({ status: 'Draft' }), aMyListingItem({ status: 'Active', title: 'Lab coat' })])
    renderPage()
    await findRow('Lab coat')
    expect(tab(/^On sale/)).toHaveAttribute('aria-selected', 'true')
  })

  it('opens the tab named in ?tab= and switching tabs updates it', async () => {
    serve([aMyListingItem({ status: 'Draft', title: 'Half-written' }), aMyListingItem({ status: 'Active', title: 'Lab coat' })])
    const { user, router } = renderPage('/my-listings?tab=drafts')

    await findRow('Half-written')
    expect(tab(/^Drafts/)).toHaveAttribute('aria-selected', 'true')

    await user.click(tab(/^On sale/))

    expect(router.state.location.search).toBe('?tab=on-sale')
    expect(await findRow('Lab coat')).toBeInTheDocument()
  })

  it('a draft shows when it was saved, with Edit and Publish', async () => {
    const draft = aMyListingItem({ status: 'Draft', title: 'Half-written', category: 'ProblemSet', condition: 'New' })
    serve([draft])
    fakeApi.on('POST', '/v1/listings/:id/publish', () => ({ status: 204 }))
    const { user } = renderPage('/my-listings?tab=drafts')

    const row = await findRow('Half-written')
    expect(row).toHaveTextContent('Problem set, new. Saved Nov 20, 2026')
    expect(within(row).getByRole('link', { name: 'Edit' })).toHaveAttribute('href', `/listings/${draft.id}/edit`)

    await user.click(within(row).getByRole('button', { name: 'Publish' }))

    await waitFor(() => expect(fakeApi.calls('POST', '/v1/listings/:id/publish')[0]?.path).toBe(`/v1/listings/${draft.id}/publish`))
  })

  it('a listing on sale shows when it was listed, with Edit only', async () => {
    serve([aMyListingItem({ status: 'Active', title: 'Lab coat', category: 'LabEquipment', condition: 'Worn' })])
    renderPage()

    const row = await findRow('Lab coat')
    expect(row).toHaveTextContent('Lab equipment, well used. Listed Nov 20, 2026')
    expect(within(row).getByRole('link', { name: 'Edit' })).toBeInTheDocument()
    expect(within(row).queryByRole('button')).not.toBeInTheDocument()
  })

  it('a held listing names the buyer, their email and the hold, with Confirm sale', async () => {
    const item = aMyListingItem({ status: 'Reserved', title: 'ThinkPad X1' })
    serve([item], [aListing({ id: item.id, status: 'Reserved', reservations: [aReservation({ buyerId: buyer.id, expiresAt: inHours(5) })] })])
    renderPage()

    const row = await findRow('ThinkPad X1')
    expect(await within(row).findByText('Ion Rusu')).toBeInTheDocument()
    expect(row).toHaveTextContent(/is holding it until .* \(in 5 hours\)\./)
    expect(within(row).getByRole('link', { name: 'ion.rusu@campus.ro' })).toHaveAttribute('href', 'mailto:ion.rusu@campus.ro')
    expect(within(row).getByRole('button', { name: 'Confirm sale' })).toBeInTheDocument()
  })

  it('a reserved listing whose hold lapsed says it’s back on sale, and can’t be sold', async () => {
    const item = aMyListingItem({ status: 'Reserved', title: 'ThinkPad X1' })
    serve([item], [aListing({ id: item.id, status: 'Reserved', reservations: [aReservation({ expiresAt: inHours(-1) })] })])
    renderPage()

    const row = await findRow('ThinkPad X1')
    expect(await within(row).findByText('The buyer’s hold ended, so anyone can reserve it again.')).toBeInTheDocument()
    expect(within(row).getByText('Available')).toBeInTheDocument()
    expect(within(row).queryByRole('button', { name: 'Confirm sale' })).not.toBeInTheDocument()
  })

  it('a sold listing names the buyer and the day it sold', async () => {
    const item = aMyListingItem({ status: 'Sold', title: 'Calculus I' })
    serve(
      [item],
      [
        aListing({
          id: item.id,
          status: 'Sold',
          soldAt: '2026-12-01T12:00:00Z',
          reservations: [aReservation({ buyerId: buyer.id, status: 'Confirmed' })],
        }),
      ],
    )
    renderPage('/my-listings?tab=sold')

    const row = await findRow('Calculus I')
    await within(row).findByText('Ion Rusu')
    expect(row).toHaveTextContent('Sold to Ion Rusu on Dec 1, 2026.')
    expect(within(row).getByText('Sold')).toBeInTheDocument()
  })

  it('a sold listing without a recorded buyer just says it sold', async () => {
    const item = aMyListingItem({ status: 'Sold', title: 'Calculus I', condition: 'Good' })
    serve([item], [aListing({ id: item.id, status: 'Sold', reservations: [] })])
    renderPage('/my-listings?tab=sold')

    const row = await findRow('Calculus I')
    expect(await within(row).findByText('Textbook, good condition. Sold.')).toBeInTheDocument()
  })

  describe('empty tabs', () => {
    it('drafts and listings on sale offer to sell something', async () => {
      serve([])
      renderPage('/my-listings?tab=drafts')

      expect(await screen.findByText('No drafts')).toBeInTheDocument()
      // The header's link, and the empty card's.
      expect(screen.getAllByRole('link', { name: 'Sell something' })).toHaveLength(2)
    })

    it('reserved and sold explain how listings get there, without the extra link', async () => {
      serve([])
      renderPage('/my-listings?tab=reserved')

      expect(await screen.findByText('No reservations right now')).toBeInTheDocument()
      // Only the header's link.
      expect(screen.getAllByRole('link', { name: 'Sell something' })).toHaveLength(1)
    })
  })

  it('shows an error card that tries again', async () => {
    fakeApi.on('GET', '/v1/members/:id/listings', () => problem(500))
    const { user } = renderPage()

    expect(await screen.findByText('Your listings didn’t load')).toBeInTheDocument()

    serve([aMyListingItem({ status: 'Active', title: 'Back again' })])
    await user.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await findRow('Back again')).toBeInTheDocument()
  })
})
