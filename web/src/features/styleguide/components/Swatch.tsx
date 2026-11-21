import { useLayoutEffect, useRef, useState } from 'react'

/** Shows a token's colour and its resolved value inside the current theme scope. */
export function Swatch({ token }: { token: string }) {
  const ref = useRef<HTMLDivElement>(null)
  const [value, setValue] = useState('')

  useLayoutEffect(() => {
    if (ref.current) setValue(getComputedStyle(ref.current).getPropertyValue(`--${token}`).trim())
  }, [token])

  return (
    <div ref={ref} className="flex min-w-0 items-center gap-3">
      {/* Theme tokens only: the swatch paints var(--token) itself. */}
      <div
        className="squircle size-10 shrink-0 rounded-md border shadow-2xs"
        style={{ background: `var(--${token})` }}
        aria-hidden
      />
      <div className="min-w-0">
        <p className="truncate text-sm font-medium">{token}</p>
        <p className="truncate font-mono text-[0.6875rem] text-muted-foreground" title={value}>
          {value}
        </p>
      </div>
    </div>
  )
}
