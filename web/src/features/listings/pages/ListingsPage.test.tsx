import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { ListingsPage } from './ListingsPage'
import { fakeApi, problem } from '@/test/fake-api'
import { aListingsPage, aListingSummary } from '@/test/fixtures'
import { renderWithProviders } from '@/test/render'

const LISTINGS = '/v1/listings'

function renderPage(url = '/listings') {
  return renderWithProviders(<ListingsPage />, { url, path: '/listings' })
}

/** The query string the page put in the URL, as an object (order doesn't matter). */
function searchOf(router: ReturnType<typeof renderPage>['router']) {
  return Object.fromEntries(new URLSearchParams(router.state.location.search))
}

const lastRequest = () => fakeApi.calls('GET', LISTINGS).at(-1)?.params

/** "Clear search" on the empty-results card (the search field's × has the same name). */
function clearSearchOnCard() {
  const inField = within(screen.getByRole('search')).queryAllByRole('button')
  return screen.getAllByRole('button', { name: 'Clear search' }).find((button) => !inField.includes(button))!
}

describe('ListingsPage', () => {
  it('shows a card for every listing on the first page', async () => {
    fakeApi.on('GET', LISTINGS, () => ({
      body: aListingsPage([aListingSummary({ title: 'Calculus, 8th edition' }), aListingSummary({ title: 'Lab coat' })]),
    }))
    renderPage()

    const cards = await screen.findAllByRole('article')
    expect(cards.map((card) => within(card).getByRole('heading').textContent)).toEqual(['Calculus, 8th edition', 'Lab coat'])
    expect(lastRequest()).toEqual({ page: 1, pageSize: 12 })
    // One page only: no pagination.
    expect(screen.queryByRole('navigation', { name: 'Pages' })).not.toBeInTheDocument()
  })

  it('reads search, category and page from the URL', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary()], { page: 2, totalCount: 30 }) }))
    renderPage('/listings?q=calculus&category=Textbook&page=2')

    expect(await screen.findByRole('article')).toBeInTheDocument()
    expect(lastRequest()).toEqual({ search: 'calculus', category: 'Textbook', page: 2, pageSize: 12 })
    expect(screen.getByRole('tab', { name: 'Textbooks' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByRole('searchbox', { name: 'Search listings' })).toHaveValue('calculus')
  })

  it('ignores an unknown category and a bad page number', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary()]) }))
    renderPage('/listings?category=Spaceships&page=-3')

    expect(await screen.findByRole('article')).toBeInTheDocument()
    expect(lastRequest()).toEqual({ page: 1, pageSize: 12 })
    expect(screen.getByRole('tab', { name: 'Everything' })).toHaveAttribute('aria-selected', 'true')
  })

  it('says how many listings match a search', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary()], { totalCount: 3 }) }))
    renderPage('/listings?q=book&category=Textbook')

    expect(await screen.findByText('3 listings match “book” in textbooks.')).toBeInTheDocument()
  })

  it('searches as you type, puts the search in the URL and starts again from page 1', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary()], { totalCount: 30 }) }))
    const { user, router } = renderPage('/listings?category=Laptop&page=2')
    await screen.findByRole('article')

    await user.type(screen.getByRole('searchbox', { name: 'Search listings' }), 'thinkpad')

    await waitFor(() => expect(searchOf(router)).toEqual({ category: 'Laptop', q: 'thinkpad' }))
    await waitFor(() => expect(lastRequest()).toEqual({ search: 'thinkpad', category: 'Laptop', page: 1, pageSize: 12 }))
  })

  it('switching category keeps the search and goes back to page 1', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary()], { totalCount: 30 }) }))
    const { user, router } = renderPage('/listings?q=notes&page=3')
    await screen.findByRole('article')

    await user.click(screen.getByRole('tab', { name: 'Problem sets' }))

    expect(searchOf(router)).toEqual({ q: 'notes', category: 'ProblemSet' })
    await waitFor(() => expect(lastRequest()).toEqual({ search: 'notes', category: 'ProblemSet', page: 1, pageSize: 12 }))

    await user.click(screen.getByRole('tab', { name: 'Everything' }))

    expect(searchOf(router)).toEqual({ q: 'notes' })
  })

  it('pages through the results', async () => {
    fakeApi.on('GET', LISTINGS, (req) => ({
      body: aListingsPage([aListingSummary()], { page: Number(req.params.page), totalCount: 30 }),
    }))
    const { user, router } = renderPage()

    const pages = await screen.findByRole('navigation', { name: 'Pages' })
    expect(within(pages).getByText('Page 1 of 3')).toBeInTheDocument()
    expect(within(pages).getByRole('button', { name: 'Previous' })).toBeDisabled()

    await user.click(within(pages).getByRole('button', { name: 'Next' }))

    expect(searchOf(router)).toEqual({ page: '2' })
    expect(await within(pages).findByText('Page 2 of 3')).toBeInTheDocument()
    expect(lastRequest()).toMatchObject({ page: 2 })

    await user.click(within(pages).getByRole('button', { name: 'Next' }))
    expect(await within(pages).findByText('Page 3 of 3')).toBeInTheDocument()
    expect(within(pages).getByRole('button', { name: 'Next' })).toBeDisabled()

    // Back to page 1 drops ?page= from the URL.
    await user.click(within(pages).getByRole('button', { name: 'Previous' }))
    await user.click(within(pages).getByRole('button', { name: 'Previous' }))
    expect(searchOf(router)).toEqual({})
  })

  describe('when nothing matches a search', () => {
    it('offers to search all categories or clear the search', async () => {
      fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([]) }))
      const { user, router } = renderPage('/listings?q=xyz&category=Laptop')

      expect(await screen.findByText('Nothing matches “xyz” in laptops')).toBeInTheDocument()

      await user.click(screen.getByRole('button', { name: 'Search all categories' }))
      expect(searchOf(router)).toEqual({ q: 'xyz' })

      expect(await screen.findByText('Nothing matches “xyz”')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Search all categories' })).not.toBeInTheDocument()

      await user.click(clearSearchOnCard())
      expect(searchOf(router)).toEqual({})
    })
  })

  describe('when there is nothing for sale', () => {
    it('says so for a category, and offers everything', async () => {
      fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([]) }))
      const { user, router } = renderPage('/listings?category=LabEquipment')

      expect(await screen.findByText('No lab equipment right now')).toBeInTheDocument()

      await user.click(screen.getByRole('button', { name: 'Show everything' }))

      expect(searchOf(router)).toEqual({})
      expect(await screen.findByText('Nothing for sale yet')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Show everything' })).not.toBeInTheDocument()
    })
  })

  describe('when the listings don’t load', () => {
    it('shows an error card that tries again', async () => {
      fakeApi.on('GET', LISTINGS, () => problem(500))
      const { user } = renderPage()

      expect(await screen.findByText('Listings didn’t load')).toBeInTheDocument()

      fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([aListingSummary({ title: 'Back again' })]) }))
      await user.click(screen.getByRole('button', { name: 'Try again' }))

      expect(await screen.findByRole('heading', { name: 'Back again' })).toBeInTheDocument()
      expect(screen.queryByText('Listings didn’t load')).not.toBeInTheDocument()
    })
  })

  it('links to selling something', async () => {
    fakeApi.on('GET', LISTINGS, () => ({ body: aListingsPage([]) }))
    renderPage()

    expect(screen.getByRole('link', { name: 'Sell something' })).toHaveAttribute('href', '/listings/new')
  })
})
