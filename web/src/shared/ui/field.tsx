import { AnimatePresence, motion } from "motion/react"
import type { ReactNode } from "react"

import { fadeUp } from "@/shared/lib/motion"
import { Label } from "@/shared/ui/label"

/**
 * Label + control + optional hint/error. The control should reference them with
 * aria-describedby (`${id}-hint`, `${id}-error`) and set aria-invalid when `error` is shown.
 */
export function Field({
  id,
  label,
  hint,
  error,
  children,
}: {
  id: string
  label: string
  hint?: string
  /** Field-level validation message; replaces the hint while shown. */
  error?: string | null
  children: ReactNode
}) {
  return (
    <div className="flex flex-col gap-2">
      <Label htmlFor={id}>{label}</Label>
      {children}
      <AnimatePresence initial={false} mode="popLayout">
        {error ? (
          <motion.p
            key="error"
            id={`${id}-error`}
            role="alert"
            variants={fadeUp}
            initial="hidden"
            animate="visible"
            exit="exit"
            className="text-xs text-destructive dark:text-foreground"
          >
            {error}
          </motion.p>
        ) : (
          hint && (
            <p key="hint" id={`${id}-hint`} className="text-xs text-muted-foreground">
              {hint}
            </p>
          )
        )}
      </AnimatePresence>
    </div>
  )
}
