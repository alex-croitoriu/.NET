import { describe, expect, it } from 'vitest'

import { editBackLink, editGate, saveErrorMessage } from './edit-listing'
import { apiError } from '@/test/fake-api'
import { aListing } from '@/test/fixtures'

describe('editGate', () => {
  const mine = (status: 'Draft' | 'Active' | 'Reserved' | 'Sold') => aListing({ sellerId: 'me', status })

  it('lets the seller edit drafts and listings on sale', () => {
    const draft = mine('Draft')
    expect(editGate(draft, 'me', null)).toEqual({ kind: 'editable', listing: draft })
    expect(editGate(mine('Active'), 'me', null).kind).toBe('editable')
  })

  it('locks reserved and sold listings', () => {
    expect(editGate(mine('Reserved'), 'me', null)).toEqual({ kind: 'locked', status: 'Reserved' })
    expect(editGate(mine('Sold'), 'me', null)).toEqual({ kind: 'locked', status: 'Sold' })
  })

  it('refuses someone else’s listing before looking at its status', () => {
    expect(editGate(mine('Sold'), 'someone-else', null)).toEqual({ kind: 'not-yours' })
  })

  it('tells a missing listing from one that failed to load', () => {
    expect(editGate(undefined, 'me', apiError(404))).toEqual({ kind: 'not-found' })
    expect(editGate(undefined, 'me', apiError(400, 'The id is not valid.'))).toEqual({
      kind: 'failed',
      message: 'The id is not valid.',
    })
  })

  it('shows nothing while the listing or the member is still missing', () => {
    expect(editGate(undefined, 'me', null)).toEqual({ kind: 'none' })
    expect(editGate(mine('Draft'), undefined, null)).toEqual({ kind: 'none' })
  })
})

describe('editBackLink', () => {
  it('a draft goes back to the Drafts tab', () => {
    expect(editBackLink(aListing({ id: 'l-1', status: 'Draft' }), 'l-1')).toEqual({ to: '/my-listings?tab=drafts', label: 'My listings' })
  })

  it('anything else goes back to the listing, also before it loads', () => {
    expect(editBackLink(aListing({ id: 'l-1', status: 'Active' }), 'l-1')).toEqual({ to: '/listings/l-1', label: 'Back to listing' })
    expect(editBackLink(undefined, 'l-2')).toEqual({ to: '/listings/l-2', label: 'Back to listing' })
  })
})

describe('saveErrorMessage', () => {
  const error = apiError(409, 'Someone else changed it.')

  it('a failed save shows the API’s message as is', () => {
    expect(saveErrorMessage('details', error)).toBe('Someone else changed it.')
  })

  it('after the details saved, says so before what failed', () => {
    expect(saveErrorMessage('photos', error)).toBe(
      'Saved your changes, but a photo couldn’t be saved: Someone else changed it. Try again; photos that already saved won’t be sent twice.',
    )
    expect(saveErrorMessage('publish', error)).toBe('Saved your changes, but the listing couldn’t be published: Someone else changed it.')
  })
})
