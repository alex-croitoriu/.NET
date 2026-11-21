import { type FormEvent, useState } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router'

import { safeRedirect } from '../components/safe-redirect'
import { AuthCard } from '../components/AuthCard'
import { useSession } from '../hooks/use-session'
import { useLogin } from '@/shared/api/generated/auth/auth'
import { useIsCurrentPage } from '@/shared/lib/use-is-current-page'
import { problemMessage, problemStatus } from '@/shared/api/problem'
import { Button } from '@/shared/ui/button'
import { Field } from '@/shared/ui/field'
import { Input } from '@/shared/ui/input'

export function LoginPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const redirect = safeRedirect(params.get('redirect'))
  const { isAuthenticated, signIn } = useSession()
  const [error, setError] = useState<string | null>(null)
  // While leaving after sign-in this page sees the next URL (no ?redirect): don't redirect from here.
  const isCurrentPage = useIsCurrentPage()

  const login = useLogin({ mutation: { meta: { errorToast: false } } })

  if (isAuthenticated && !login.isPending && isCurrentPage) return <Navigate to={redirect} replace />

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError(null)
    login.mutate(
      { data: { email: String(form.get('email')), password: String(form.get('password')) } },
      {
        onSuccess: (response) => {
          signIn(response)
          navigate(redirect, { replace: true })
        },
        onError: (err) =>
          setError(problemStatus(err) === 401 ? 'That email and password don’t match an account.' : problemMessage(err)),
      },
    )
  }

  return (
    <AuthCard
      title="Sign in"
      description="Reserve listings and keep track of what you’re picking up."
      error={error}
      footer={
        <>
          New to CampusMarket?{' '}
          <Link
            to={`/register${params.size ? `?${params}` : ''}`}
            className="font-medium text-foreground underline underline-offset-4 hover:text-primary"
          >
            Create an account
          </Link>
        </>
      }
    >
      <form onSubmit={onSubmit} className="flex flex-col gap-4">
        <Field id="email" label="Email">
          <Input id="email" name="email" type="email" autoComplete="email" required autoFocus aria-invalid={!!error || undefined} />
        </Field>
        <Field id="password" label="Password">
          <Input
            id="password"
            name="password"
            type="password"
            autoComplete="current-password"
            required
            aria-invalid={!!error || undefined}
          />
        </Field>
        <Button type="submit" loading={login.isPending} className="mt-1 w-full">
          {login.isPending ? 'Signing in…' : 'Sign in'}
        </Button>
        {import.meta.env.DEV && (
          <p className="text-xs text-muted-foreground">
            Seeded accounts: <span className="font-mono">ana.pop@campus.ro</span> (seller) or{' '}
            <span className="font-mono">ion.rusu@campus.ro</span>, password <span className="font-mono">campus-pass-123</span>.
          </p>
        )}
      </form>
    </AuthCard>
  )
}
