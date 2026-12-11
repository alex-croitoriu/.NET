/**
 * Arrange steps that go straight to the e2e API, so each test sets up its own data in a few calls and
 * spends the browser time on what it's about. Names are unique per call: tests never share data and
 * can run again on the same database.
 */
import { expect, type APIRequestContext } from '@playwright/test'

import { API_URL } from './ports.ts'

export const PASSWORD = 'e2e-pass-123'

let counter = 0
/** A name no other test or earlier run has used. */
export function unique(prefix: string) {
  return `${prefix}-${Date.now().toString(36)}-${process.pid}-${counter++}`
}

export type Member = { displayName: string; email: string; password: string }

export function aMember(name: string): Member {
  return { displayName: name, email: `${unique(name.toLowerCase().replace(/\W+/g, '-'))}@campus.ro`, password: PASSWORD }
}

/** POST /v1/members, then POST /v1/auth/login. Returns the access token. */
export async function registerAndSignIn(request: APIRequestContext, member: Member): Promise<string> {
  const created = await request.post(`${API_URL}/api/v1/members`, { data: member })
  expect(created.status(), await created.text()).toBe(201)
  const login = await request.post(`${API_URL}/api/v1/auth/login`, {
    data: { email: member.email, password: member.password },
  })
  expect(login.status(), await login.text()).toBe(200)
  return ((await login.json()) as { accessToken: string }).accessToken
}

/** A listing on sale: POST /v1/listings, then POST /v1/listings/{id}/publish. Returns its id. */
export async function publishListing(
  request: APIRequestContext,
  token: string,
  listing: { title: string; price: number },
): Promise<string> {
  const headers = { Authorization: `Bearer ${token}` }
  const created = await request.post(`${API_URL}/api/v1/listings`, {
    headers,
    data: {
      title: listing.title,
      description: 'Created by the e2e tests.',
      category: 'Textbook',
      condition: 'Good',
      price: listing.price,
      currency: 'RON',
    },
  })
  expect(created.status(), await created.text()).toBe(201)
  const { id } = (await created.json()) as { id: string }
  const published = await request.post(`${API_URL}/api/v1/listings/${id}/publish`, { headers })
  expect(published.ok(), await published.text()).toBe(true)
  return id
}
