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
