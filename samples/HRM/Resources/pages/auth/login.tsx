import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field, FormError, Status } from './layout'

export default function Login({ status }: { status?: string }) {
  const form = useForm({ email: '', password: '', remember: false })

  return (
    <AccountPage title="Sign in">
      <Status>{status === 'password-reset' ? 'Your password was reset. Sign in with your new password.'
        : status === 'email-confirmed' ? 'Your email is confirmed.' : undefined}</Status>
      <form className="space-y-4" onSubmit={event => {
        event.preventDefault()
        form.post('/login', { onFinish: () => form.reset('password') })
      }}>
        <Field id="email" label="Email" type="email" autoComplete="username" required maxLength={256}
          value={form.data.email} onChange={event => form.setData('email', event.target.value)} error={form.errors.email} />
        <Field id="password" label="Password" type="password" autoComplete="current-password" required
          value={form.data.password} onChange={event => form.setData('password', event.target.value)} error={form.errors.password} />
        <label className="flex w-fit items-center gap-2">
          <input name="remember" type="checkbox" checked={form.data.remember}
            onChange={event => form.setData('remember', event.target.checked)} />
          Remember me
        </label>
        <FormError message={Object.entries(form.errors).find(([field]) => field === '')?.[1]} />
        <AccountButton type="submit" disabled={form.processing}>Sign in</AccountButton>
      </form>
      <nav aria-label="Account help" className="flex flex-wrap gap-4 text-sm">
        <AccountLink href="/forgot-password">Forgot password?</AccountLink>
        <AccountLink href="/register">Create an account</AccountLink>
      </nav>
    </AccountPage>
  )
}
