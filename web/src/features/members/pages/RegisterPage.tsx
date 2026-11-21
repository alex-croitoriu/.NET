import { type FormEvent, useRef, useState } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router'

import { AuthCard } from '../components/AuthCard'
import { safeRedirect } from '../components/safe-redirect'
import { useSession } from '../hooks/use-session'
import { useLogin } from '@/shared/api/generated/auth/auth'
import { useCreateMember } from '@/shared/api/generated/members/members'
import { useIsCurrentPage } from '@/shared/lib/use-is-current-page'
import { problemMessage } from '@/shared/api/problem'
import { Button } from '@/shared/ui/button'
import { Field } from '@/shared/ui/field'
import { Input } from '@/shared/ui/input'

const PASSWORD_MIN = 8 // Domain/Members/Password.cs

export function RegisterPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const redirect = safeRedirect(params.get('redirect'))
  const { isAuthenticated, signIn } = useSession()
  const [error, setError] = useState<string | null>(null)
  // Confirmation is checked here only: the API takes a single password.
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  // Show the mismatch only after the user leaves the field or submits, then keep it live.
  const [confirmTouched, setConfirmTouched] = useState(false)
  const confirmRef = useRef<HTMLInputElement>(null)
  const mismatch = confirmPassword !== password
  const confirmError = confirmTouched && mismatch ? 'Passwords don’t match.' : null
  // While leaving after sign-in this page sees the next URL (no ?redirect): don't redirect from here.
  const isCurrentPage = useIsCurrentPage()

  const createMember = useCreateMember({ mutation: { meta: { errorToast: false } } })
  const login = useLogin({ mutation: { meta: { errorToast: false } } })
  const isPending = createMember.isPending || login.isPending

  if (isAuthenticated && !isPending && isCurrentPage) return <Navigate to={redirect} replace />

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const displayName = String(form.get('displayName')).trim()
    const email = String(form.get('email')).trim()
    setError(null)

    if (mismatch) {
      setConfirmTouched(true)
      confirmRef.current?.focus()
      return
    }

    try {
      // The API's register endpoint returns the member, not a token: sign in right after.
      await createMember.mutateAsync({ data: { displayName, email, password } })
      signIn(await login.mutateAsync({ data: { email, password } }))
      navigate(redirect, { replace: true })
    } catch (err) {
      setError(problemMessage(err))
    }
  }

  return (
    <AuthCard
      title="Create an account"
      description="Use your campus email so buyers and sellers know who they’re meeting."
      error={error}
      footer={
        <>
          Already have an account?{' '}
          <Link
            to={`/login${params.size ? `?${params}` : ''}`}
            className="font-medium text-foreground underline underline-offset-4 hover:text-primary"
          >
            Sign in
          </Link>
        </>
      }
    >
      <form onSubmit={onSubmit} className="flex flex-col gap-4">
        <Field id="displayName" label="Name">
          <Input id="displayName" name="displayName" autoComplete="name" required autoFocus />
        </Field>
        <Field id="email" label="Email">
          <Input id="email" name="email" type="email" autoComplete="email" required />
        </Field>
        <Field id="password" label="Password" hint={`At least ${PASSWORD_MIN} characters.`}>
          <Input
            id="password"
            name="password"
            type="password"
            autoComplete="new-password"
            minLength={PASSWORD_MIN}
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            aria-describedby="password-hint"
          />
        </Field>
        <Field id="confirmPassword" label="Confirm password" error={confirmError}>
          <Input
            ref={confirmRef}
            id="confirmPassword"
            name="confirmPassword"
            type="password"
            autoComplete="new-password"
            required
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            onBlur={() => confirmPassword && setConfirmTouched(true)}
            aria-invalid={confirmError ? true : undefined}
            aria-describedby={confirmError ? 'confirmPassword-error' : undefined}
          />
        </Field>
        <Button type="submit" loading={isPending} className="mt-1 w-full">
          {isPending ? 'Creating account…' : 'Create account'}
        </Button>
      </form>
    </AuthCard>
  )
}
