import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field, FormError } from './layout'

export default function ResetPassword({ token }: { token: string | null }) {
  const form = useForm({ token: token ?? '', password: '' })

  return (
    <AccountPage title="Reset password">
      {token ? (
        <form className="space-y-4" onSubmit={event => {
          event.preventDefault()
          form.transform(data => ({ ...data, token }))
          form.post('/reset-password', { onFinish: () => form.reset('password') })
        }}>
          <Field id="password" label="New password" type="password" autoComplete="new-password" required minLength={8}
            value={form.data.password} onChange={event => form.setData('password', event.target.value)} error={form.errors.password} />
          <FormError message={form.errors.token} />
          <AccountButton type="submit" disabled={form.processing}>Reset password</AccountButton>
        </form>
      ) : <p>Open the link from your password reset email.</p>}
      <AccountLink href="/forgot-password">Request a new link</AccountLink>
    </AccountPage>
  )
}
