import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field, Status } from './layout'

export default function ForgotPassword({ sent }: { sent: boolean }) {
  const form = useForm({ email: '' })

  return (
    <AccountPage title="Forgot password">
      <Status>{sent && 'If this address belongs to an account with a confirmed email, you’ll receive a password reset link.'}</Status>
      <form className="space-y-4" onSubmit={event => {
        event.preventDefault()
        form.post('/forgot-password')
      }}>
        <Field id="email" label="Email" type="email" autoComplete="email" required maxLength={256}
          value={form.data.email} onChange={event => form.setData('email', event.target.value)} error={form.errors.email} />
        <AccountButton type="submit" disabled={form.processing}>Send reset link</AccountButton>
      </form>
      <AccountLink href="/login">Back to sign in</AccountLink>
    </AccountPage>
  )
}
