import type { ReactNode } from 'react'

export function Section({ title, description, children }: { title: string; description?: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4 border-t pt-8 first:border-t-0 first:pt-0">
      <div className="flex flex-col gap-1">
        <h3 className="font-display text-2xl">{title}</h3>
        {description && <p className="max-w-prose text-sm text-pretty text-muted-foreground">{description}</p>}
      </div>
      {children}
    </section>
  )
}

/** A labelled cell in a state matrix. */
export function StateCell({ label, onPrimary = false, children }: { label: string; onPrimary?: boolean; children: ReactNode }) {
  return (
    <div className="flex flex-col items-start gap-2">
      <span className={onPrimary ? 'text-xs text-primary-foreground/80' : 'text-xs text-muted-foreground'}>{label}</span>
      {children}
    </div>
  )
}
