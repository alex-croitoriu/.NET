import { AnimatePresence, motion } from 'motion/react'
import type { ReactNode } from 'react'

import { fadeUp } from '@/shared/lib/motion'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { Label } from '@/shared/ui/label'
import { PageTransition, Reveal } from '@/shared/ui/reveal'

/** Frame shared by the sign-in and register forms. */
export function AuthCard({
  title,
  description,
  error,
  children,
  footer,
}: {
  title: string
  description: ReactNode
  error?: string | null
  children: ReactNode
  footer: ReactNode
}) {
  return (
    <PageTransition className="mx-auto flex w-full max-w-sm flex-col gap-6 py-6 sm:py-16">
      <Reveal>
        <Card className="gap-5">
          <CardHeader className="gap-1.5">
            <CardTitle className="font-serif text-2xl font-normal">{title}</CardTitle>
            <CardDescription className="text-pretty">{description}</CardDescription>
          </CardHeader>
          <CardContent className="flex flex-col gap-4">
            <AnimatePresence initial={false}>
              {error && (
                <motion.p
                  key="error"
                  role="alert"
                  variants={fadeUp}
                  initial="hidden"
                  animate="visible"
                  exit="exit"
                  className="squircle rounded-md border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive dark:text-foreground"
                >
                  {error}
                </motion.p>
              )}
            </AnimatePresence>
            {children}
          </CardContent>
        </Card>
      </Reveal>
      <Reveal as="p" blur={false} className="text-center text-sm text-muted-foreground">
        {footer}
      </Reveal>
    </PageTransition>
  )
}

export function Field({ id, label, hint, children }: { id: string; label: string; hint?: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-2">
      <Label htmlFor={id}>{label}</Label>
      {children}
      {hint && (
        <p id={`${id}-hint`} className="text-xs text-muted-foreground">
          {hint}
        </p>
      )}
    </div>
  )
}
