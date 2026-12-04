import { CheckIcon, InfoIcon, LightbulbIcon } from 'lucide-react'
import { motion } from 'motion/react'
import { useState } from 'react'

import { type ListingFormValues, suggestionRequest } from './listing-values'
import { useSuggestPrice } from '@/shared/api/generated/listings/listings'
import { problemMessage, problemStatus } from '@/shared/api/problem'
import { formatMoney, moneyParts } from '@/shared/lib/format'
import { fadeUp } from '@/shared/lib/motion'
import { Button } from '@/shared/ui/button'

/**
 * Under the Price field while a price can still change: Sell something, and Edit listing for drafts and
 * listings on sale (`onSale` words it as a second look at a price already asked). Asks
 * POST /v1/listings/price-suggestion for a price from the item's category, condition, age and what it
 * cost new, and offers to fill it in. Nothing is saved and the seller always sets the price.
 * A suggestion made for other details than the form now shows is marked out of date.
 */
export function PriceSuggestion({
  values,
  onUse,
  onSale = false,
}: {
  values: ListingFormValues
  onUse: (price: number) => void
  /** The listing is already on sale: ask whether its price is right rather than what to ask. */
  onSale?: boolean
}) {
  const ask = suggestionRequest(values)
  // Shown inline in the panel; a failed suggestion never blocks the form.
  const suggest = useSuggestPrice({ mutation: { meta: { errorToast: false } } })
  // The request the shown suggestion was made for, to tell when the form has moved on.
  const [askedFor, setAskedFor] = useState<string | null>(null)
  const current = ask.request ? JSON.stringify(ask.request) : null
  const result = suggest.data && askedFor === current && !suggest.isPending ? suggest.data : null
  const outdated = !!suggest.data && !result && !suggest.isPending

  function run() {
    if (!ask.request) return
    setAskedFor(current)
    suggest.mutate({ data: ask.request })
  }

  const unavailable = problemStatus(suggest.error) === 503
  // Whole RON, the way students price things; the range is widened outwards, not narrowed. The model's
  // error (about ±100 RON) often pushes the low end down to its 0.01 floor: then only the top is shown.
  const price = result ? Math.max(1, Math.round(result.suggestedPrice)) : 0
  const low = result ? Math.floor(result.minPrice) : 0
  const high = result ? Math.ceil(result.maxPrice) : 0
  const used = result !== null && Number(values.price) === price

  return (
    <section
      aria-labelledby="price-suggestion-title"
      className="squircle flex flex-col gap-3 rounded-lg border bg-muted/40 px-4 py-3"
    >
      <div className="flex items-start gap-3">
        <LightbulbIcon className="mt-0.5 size-4 shrink-0 text-muted-foreground" aria-hidden />
        <div className="flex min-w-0 flex-1 flex-col gap-0.5">
          <h3 id="price-suggestion-title" className="text-sm font-medium">
            {onSale ? 'Is the price right?' : 'Not sure what to ask?'}
          </h3>
          <p className="text-sm text-pretty text-muted-foreground" aria-live="polite">
            {ask.missing
              ? ask.missing
              : unavailable && askedFor === current
                ? 'Price suggestions aren’t available right now. Set your own price.'
                : suggest.isError && askedFor === current
                  ? problemMessage(suggest.error)
                  : outdated
                    ? 'You changed the details since the last suggestion.'
                    : result
                      ? 'Based on what similar items have sold for. You set the final price.'
                      : onSale
                        ? 'Compare it with what similar items have sold for.'
                        : 'Get a suggested price from what similar items have sold for.'}
          </p>
        </div>
      </div>

      {/* No crossfade: the button goes at once and only the answer animates in, so the two never overlap.
          Keyed by the request, so a new suggestion arrives the same way. */}
      {result ? (
        <motion.div
          key={askedFor}
          variants={fadeUp}
          initial="hidden"
          animate="visible"
          className="flex flex-col gap-3 pl-7 sm:flex-row sm:items-end sm:justify-between"
        >
          <div className="flex flex-col gap-0.5">
            <p>
              <span className="tabular font-display text-3xl leading-none">
                {moneyParts(price, result.currency).amount}
              </span>
              <span className="ml-1.5 text-sm text-muted-foreground">{result.currency}</span>
            </p>
            <p className="tabular text-sm text-muted-foreground">
              {low >= 1
                ? `Likely between ${formatMoney(low, result.currency)} and ${formatMoney(high, result.currency)}`
                : `Likely up to ${formatMoney(high, result.currency)}`}
            </p>
            {result.basis === 'ColdStart' && (
              <p className="mt-1 flex items-start gap-1.5 text-xs text-pretty text-muted-foreground">
                <InfoIcon className="mt-px size-3.5 shrink-0" aria-hidden />
                Few items like this have sold so far, so treat it as a rough guess.
              </p>
            )}
          </div>
          <Button
            type="button"
            size="sm"
            variant="secondary"
            disabled={used}
            onClick={() => onUse(price)}
            className="self-start sm:self-auto"
          >
            {used ? (
              <>
                <CheckIcon />
                Price set
              </>
            ) : (
              `Use ${formatMoney(price, result.currency)}`
            )}
          </Button>
        </motion.div>
      ) : (
        <div className="pl-7">
          <Button
            type="button"
            size="sm"
            variant="outline"
            disabled={!ask.request}
            loading={suggest.isPending}
            onClick={run}
          >
            {suggest.isPending ? 'Suggesting…' : outdated ? 'Suggest again' : 'Suggest a price'}
          </Button>
        </div>
        )}
    </section>
  )
}
