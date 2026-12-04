import { Loader2Icon, SearchIcon, XIcon } from 'lucide-react'
import { type FormEvent, useEffect, useRef, useState } from 'react'

import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

/** GET /v1/listings rejects a longer `search` with 400 (ListingTextSearch.MaxLength). */
export const MAX_SEARCH = 100
/** Wait this long after the last keystroke before searching. */
const DEBOUNCE_MS = 300

/**
 * The search field on the listings page. It searches as you type (after a short pause), at once on
 * Enter, and clears on Esc or the × button. The page owns the query (it lives in the URL); this field
 * keeps what you're typing and follows the URL when it changes from outside (Back, "Clear search").
 */
export function ListingSearch({
  value,
  onSearch,
  searching,
}: {
  /** The current search, from the URL. */
  value: string
  onSearch: (query: string) => void
  /** A search is loading: shows a spinner in place of the icon. */
  searching: boolean
}) {
  const [draft, setDraft] = useState(value)
  const [seen, setSeen] = useState(value)
  // The URL changed without us (Back, a link, "Clear search"): show it. Our own searches change the URL
  // to the trimmed text, which must not wipe a trailing space you're still typing.
  if (value !== seen) {
    setSeen(value)
    if (value !== draft.trim()) setDraft(value)
  }

  const timer = useRef<number | undefined>(undefined)
  useEffect(() => () => window.clearTimeout(timer.current), [])

  function search(text: string) {
    window.clearTimeout(timer.current)
    if (text.trim() !== value) onSearch(text.trim())
  }

  function onChange(text: string) {
    setDraft(text)
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => search(text), DEBOUNCE_MS)
  }

  function clear() {
    setDraft('')
    search('')
  }

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    search(draft)
  }

  return (
    <form role="search" onSubmit={onSubmit} className="relative w-full sm:max-w-md">
      <label htmlFor="listing-search" className="sr-only">
        Search listings
      </label>
      <span className="pointer-events-none absolute inset-y-0 left-3 grid place-items-center text-muted-foreground" aria-hidden>
        {searching ? <Loader2Icon className="size-4 animate-spin" /> : <SearchIcon className="size-4" />}
      </span>
      <Input
        id="listing-search"
        type="search"
        enterKeyHint="search"
        autoComplete="off"
        spellCheck={false}
        maxLength={MAX_SEARCH}
        placeholder="Search titles and descriptions"
        value={draft}
        onChange={(e) => onChange(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Escape' && draft) {
            e.preventDefault()
            clear()
          }
        }}
        // Our own × replaces the browser's, which looks different in every browser.
        className="pr-10 pl-9 [&::-webkit-search-cancel-button]:appearance-none"
      />
      {draft && (
        <Button
          type="button"
          variant="ghost"
          size="icon-xs"
          aria-label="Clear search"
          onClick={clear}
          className="absolute top-1/2 right-1.5 -translate-y-1/2"
        >
          <XIcon />
        </Button>
      )}
    </form>
  )
}
