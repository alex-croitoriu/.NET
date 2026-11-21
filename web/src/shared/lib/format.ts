const moneyFormatters = new Map<string, Intl.NumberFormat>()

/** 1500 RON → "RON 1,500"; whole amounts drop the decimals. Falls back for unknown currency codes. */
export function formatMoney(amount: number, currency: string): string {
  const key = `${currency}:${Number.isInteger(amount)}`
  let formatter = moneyFormatters.get(key)
  if (!formatter) {
    try {
      formatter = new Intl.NumberFormat('en', {
        style: 'currency',
        currency,
        currencyDisplay: 'code',
        maximumFractionDigits: Number.isInteger(amount) ? 0 : 2,
      })
    } catch {
      return `${amount.toLocaleString('en')} ${currency}`
    }
    moneyFormatters.set(key, formatter)
  }
  return formatter.format(amount)
}

/** Splits a formatted price so the amount can be set larger than the currency code. */
export function moneyParts(amount: number, currency: string): { amount: string; currency: string } {
  const formatted = formatMoney(amount, currency)
  const rest = formatted.replace(currency, '').replace(/ /g, ' ').trim()
  return { amount: rest, currency }
}

const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto' })

/** "in 23 hours", "in 5 minutes", "2 days ago". */
export function formatRelative(iso: string, now = Date.now()): string {
  const seconds = Math.round((Date.parse(iso) - now) / 1000)
  const abs = Math.abs(seconds)
  if (abs < 60) return relative.format(seconds, 'second')
  if (abs < 3600) return relative.format(Math.round(seconds / 60), 'minute')
  if (abs < 86400) return relative.format(Math.round(seconds / 3600), 'hour')
  return relative.format(Math.round(seconds / 86400), 'day')
}

export function formatDateTime(iso: string): string {
  return new Intl.DateTimeFormat('en', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}

/** "15 Jan 2026". For instants (ISO date-time) in the viewer's time zone. */
export function formatDate(iso: string): string {
  return new Intl.DateTimeFormat('en', { dateStyle: 'medium' }).format(new Date(iso))
}

/** "Sep 2025" for a calendar date ("2025-09-01"). Read as UTC so it never shifts a day. */
export function formatMonthYear(dateOnly: string): string {
  return new Intl.DateTimeFormat('en', { month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(dateOnly))
}

/**
 * Time since a calendar date ("2025-09-01") in complete months, the way the API counts an item's age:
 * "under a month", "4 months", "1 year", "2 years 3 months".
 */
export function formatAge(dateOnly: string, now = Date.now()): string {
  const [year, month, day] = dateOnly.split('-').map(Number)
  const today = new Date(now)
  let months = (today.getUTCFullYear() - year) * 12 + today.getUTCMonth() + 1 - month
  if (today.getUTCDate() < day) months--
  if (months < 1) return 'under a month'
  const years = Math.floor(months / 12)
  const rest = months % 12
  const parts = [
    years > 0 && `${years} ${years === 1 ? 'year' : 'years'}`,
    rest > 0 && `${rest} ${rest === 1 ? 'month' : 'months'}`,
  ].filter(Boolean)
  return parts.join(' ')
}
