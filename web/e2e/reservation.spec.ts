import { expect, test } from '@playwright/test'

import { aMember, publishListing, registerAndSignIn, unique } from './api.ts'
import { API_URL } from './ports.ts'

test('a new student signs up from a listing, reserves it and finds it in My reservations', async ({ page, request }) => {
  // Arrange: another student has a listing on sale.
  const sellerToken = await registerAndSignIn(request, aMember('Seller'))
  const title = unique('Calculus notes')
  const listingId = await publishListing(request, sellerToken, { title, price: 45 })
  const buyer = aMember('Buyer')

  // A visitor opens the listing and is asked to sign in before reserving.
  await page.goto(`/listings/${listingId}`)
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible()
  await page.getByRole('link', { name: 'Sign in to reserve' }).click()
  await expect(page).toHaveURL(/\/login\?redirect=/)

  // No account yet: create one. Afterwards the app signs in and returns to the listing.
  await page.getByRole('link', { name: 'Create an account' }).click()
  await page.getByLabel('Name').fill(buyer.displayName)
  await page.getByLabel('Email').fill(buyer.email)
  await page.getByLabel('Password', { exact: true }).fill(buyer.password)
  await page.getByLabel('Confirm password').fill(buyer.password)
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page).toHaveURL(new RegExp(`/listings/${listingId}$`))

  // Reserve it: the seller now holds it for this student.
  await page.getByRole('button', { name: 'Reserve', exact: true }).click()
  // The toast confirms it, and the price panel now shows the hold.
  await expect(page.getByRole('region', { name: /Notifications/ }).getByText(`Reserved “${title}”`)).toBeVisible()
  await expect(page.getByRole('main').getByText(/Held for you until/)).toBeVisible()

  // It's listed under My reservations, still held.
  await page.getByRole('link', { name: 'My reservations' }).first().click()
  await expect(page.getByRole('heading', { level: 1, name: 'My reservations' })).toBeVisible()
  const row = page.getByRole('listitem').filter({ hasText: title })
  await expect(row).toBeVisible()
  await expect(row.getByText('Held for you')).toBeVisible()
})

test('a student can’t reserve a listing someone else already holds', async ({ page, request }) => {
  const sellerToken = await registerAndSignIn(request, aMember('Seller'))
  const title = unique('Lab coat')
  const listingId = await publishListing(request, sellerToken, { title, price: 30 })

  // The first buyer reserves it through the API.
  const firstBuyerToken = await registerAndSignIn(request, aMember('First buyer'))
  const reserved = await request.post(`${API_URL}/api/v1/listings/${listingId}/reservations`, {
    headers: { Authorization: `Bearer ${firstBuyerToken}` },
  })
  expect(reserved.ok(), await reserved.text()).toBe(true)

  // A second student sees it's taken, with no Reserve button.
  await page.goto(`/listings/${listingId}`)
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible()
  await expect(page.getByText(/Another student reserved this until/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Reserve', exact: true })).toHaveCount(0)
})
