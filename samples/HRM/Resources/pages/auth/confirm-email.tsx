import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, FormError, Status } from './layout'

export default function ConfirmEmail({ token, sent, canResend }: {
  token: string | null; sent: boolean; canResend: boolean
}) {
  const confirmation = useForm({ token: token ?? '' })
  const resend = useForm<{ email?: string }>({})

  return (
    <AccountPage title="Confirm your email">
      <Status>{sent && 'Check your inbox for a confirmation link.'}</Status>
      {token && (
        <form className="space-y-4" onSubmit={event => {
          event.preventDefault()
          confirmation.transform(data => ({ ...data, token }))
          confirmation.post('/confirm-email')
        }}>
          <FormError message={confirmation.errors.token} />
          <AccountButton type="submit" disabled={confirmation.processing}>Confirm email</AccountButton>
        </form>
      )}
      {canResend ? (
        <form className="space-y-4" onSubmit={event => {
          event.preventDefault()
          resend.post('/resend-confirmation')
        }}>
          <FormError message={resend.errors.email} />
          <AccountButton type="submit" disabled={resend.processing}>Send another link</AccountButton>
        </form>
      ) : !token && <p>Open the confirmation link from your email, or <AccountLink href="/login">sign in</AccountLink> for a new one.</p>}
    </AccountPage>
  )
}
