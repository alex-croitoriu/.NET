import { describe, expect, it } from 'vitest'

import { ALL_CATEGORIES, nextParams, readFilters } from './use-listing-filters'

const params = (query: string) => new URLSearchParams(query)
const asObject = (result: URLSearchParams) => Object.fromEntries(result)

describe('readFilters', () => {
  it('reads search, category and page', () => {
    expect(readFilters(params('q=calculus&category=Textbook&page=3'))).toEqual({
      query: 'calculus',
      category: 'Textbook',
      page: 3,
    })
  })

  it('defaults to no search, every category and page 1', () => {
    expect(readFilters(params(''))).toEqual({ query: '', category: undefined, page: 1 })
  })

  it('trims the search', () => {
    expect(readFilters(params('q=%20%20lab%20coat%20')).query).toBe('lab coat')
  })

  it('ignores a category the API doesn’t have', () => {
    expect(readFilters(params('category=Spaceships')).category).toBeUndefined()
    expect(readFilters(params('category=textbook')).category).toBeUndefined()
  })

  it.each(['0', '-3', 'two', ''])('reads page "%s" as 1', (page) => {
    expect(readFilters(params(`page=${page}`)).page).toBe(1)
  })
})

describe('nextParams', () => {
  it('a new search keeps the category and goes back to page 1', () => {
    expect(asObject(nextParams(params('category=Laptop&page=4'), { q: 'thinkpad' }))).toEqual({
      category: 'Laptop',
      q: 'thinkpad',
    })
  })

  it('clearing the search removes it', () => {
    expect(asObject(nextParams(params('q=thinkpad&page=2'), { q: '' }))).toEqual({})
  })

  it('a category keeps the search and goes back to page 1', () => {
    expect(asObject(nextParams(params('q=notes&page=3'), { category: 'ProblemSet' }))).toEqual({
      q: 'notes',
      category: 'ProblemSet',
    })
  })

  it('"Everything" removes the category', () => {
    expect(asObject(nextParams(params('q=notes&category=Laptop'), { category: ALL_CATEGORIES }))).toEqual({ q: 'notes' })
  })

  it('a page keeps search and category', () => {
    expect(asObject(nextParams(params('q=notes&category=Laptop'), { page: 2 }))).toEqual({
      q: 'notes',
      category: 'Laptop',
      page: '2',
    })
  })

  it('page 1 leaves ?page= out', () => {
    expect(asObject(nextParams(params('q=notes&page=2'), { page: 1 }))).toEqual({ q: 'notes' })
  })

  it('keeps parameters it doesn’t manage', () => {
    expect(asObject(nextParams(params('ref=landing'), { q: 'lab' }))).toEqual({ ref: 'landing', q: 'lab' })
  })

  it('doesn’t change the parameters it was given', () => {
    const current = params('q=notes&page=2')
    nextParams(current, { q: 'lab' })
    expect(current.toString()).toBe('q=notes&page=2')
  })
})
