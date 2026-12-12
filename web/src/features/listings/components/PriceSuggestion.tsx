import { CheckIcon, InfoIcon, LightbulbIcon } from 'lucide-react'
import { motion } from 'motion/react'

import {
  type RoundedSuggestion,
  suggestionMessage,
  suggestionRange,
  usePriceSuggestion,
} from '../hooks/use-price-suggestion'
import type { ListingFormValues } from './listing-values'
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
  const suggestion = usePriceSuggestion(values)
  const { status } = suggestion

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
            {suggestionMessage(status, onSale)}
          </p>
        </div>
      </div>

      {/* No crossfade: the button goes at once and only the answer animates in, so the two never overlap.
          Keyed by the request, so a new suggestion arrives the same way. */}
      {status.kind === 'ready' ? (
        <SuggestionResult
          key={suggestion.askedFor}
          suggestion={status.suggestion}
          used={Number(values.price) === status.suggestion.price}
          onUse={onUse}
        />
      ) : (
        <div className="pl-7">
          <Button
            type="button"
            size="sm"
            variant="outline"
            disabled={!suggestion.canAsk}
            loading={suggestion.pending}
            onClick={suggestion.run}
          >
            {suggestion.pending ? 'Suggesting…' : suggestion.outdated ? 'Suggest again' : 'Suggest a price'}
          </Button>
        </div>
      )}
    </section>
  )
}

/** The suggested price, its likely range and "Use …", which fills in Price (then reads "Price set"). */
function SuggestionResult({
  suggestion,
  used,
  onUse,
}: {
  suggestion: RoundedSuggestion
  used: boolean
  onUse: (price: number) => void
}) {
  const { price, currency } = suggestion

  return (
    <motion.div
      variants={fadeUp}
      initial="hidden"
      animate="visible"
      className="flex flex-col gap-3 pl-7 sm:flex-row sm:items-end sm:justify-between"
    >
      <div className="flex flex-col gap-0.5">
        <p>
          <span className="tabular font-display text-3xl leading-none">{moneyParts(price, currency).amount}</span>
          <span className="ml-1.5 text-sm text-muted-foreground">{currency}</span>
        </p>
        <p className="tabular text-sm text-muted-foreground">{suggestionRange(suggestion)}</p>
        {suggestion.coldStart && (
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
          `Use ${formatMoney(price, currency)}`
        )}
      </Button>
    </motion.div>
  )
}
