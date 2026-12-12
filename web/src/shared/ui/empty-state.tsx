import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'

import { cn } from '@/shared/lib/utils'
import { Card } from '@/shared/ui/card'

/**
 * The card shown in place of content that isn't there: an empty list, no search results, a listing
 * that doesn't exist or didn't load. It says what happened and offers the next step, nothing more.
 *
 * - `icon`: a muted lucide icon above the title (optional; error cards usually go without).
 * - `titleAs`: `h1` when the card is the page's only content (a missing listing), otherwise a `p`.
 * - `actions`: buttons or links, centred under the text and wrapping on narrow screens.
 *
 * Static, like every card that isn't clickable as a whole. Wrap it in <Reveal> where it appears.
 */
export function EmptyState({
  icon: Icon,
  title,
  titleAs: Title = 'p',
  description,
  actions,
  className,
}: {
  icon?: LucideIcon
  title: ReactNode
  titleAs?: 'p' | 'h1' | 'h2'
  description?: ReactNode
  actions?: ReactNode
  className?: string
}) {
  return (
    <Card className={cn('items-center gap-3 px-6 py-12 text-center', className)}>
      {Icon && <Icon className="size-6 text-muted-foreground" aria-hidden />}
      <Title className="font-medium">{title}</Title>
      {description && <p className="max-w-xs text-sm text-pretty text-muted-foreground">{description}</p>}
      {actions && <div className="mt-2 flex flex-wrap justify-center gap-2">{actions}</div>}
    </Card>
  )
}
