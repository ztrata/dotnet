import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field, FormError, Status } from './layout'

const messages: Record<string, string> = {
  'profile-updated': 'Your profile was updated.',
  'profile-error': 'Your profile could not be saved. Review your profile and try again.',
  'email-confirmed': 'Your email is confirmed.',
  'email-change-sent': 'Check your new inbox to confirm the change.',
  'password-changed': 'Your password was changed.',
}

export default function Profile({ name, email, emailConfirmed, status }: {
  name: string; email: string; emailConfirmed: boolean; status?: string
}) {
  const logout = useForm({})

  return (
    <AccountPage title="Your profile">
      <AccountLink href="/employees">Employee directory</AccountLink>
      <Status>{status && Object.hasOwn(messages, status) ? messages[status] : undefined}</Status>
      <ProfileDetails key={name} name={name} />
      <EmailAddress key={email} email={email} emailConfirmed={emailConfirmed} />
      <ChangePassword />
      <form className="border-t border-border pt-5" onSubmit={event => {
        event.preventDefault()
        logout.post('/logout')
      }}>
        <AccountButton type="submit" disabled={logout.processing}>Sign out</AccountButton>
      </form>
    </AccountPage>
  )
}

function ProfileDetails({ name }: { name: string }) {
  const form = useForm({ name })

  return (
    <form className="space-y-4" aria-labelledby="details-heading" onSubmit={event => {
      event.preventDefault()
      form.put('/profile')
    }}>
      <h2 id="details-heading" className="text-lg font-semibold">Profile details</h2>
      <Field id="name" label="Name" autoComplete="name" required maxLength={100}
        value={form.data.name} onChange={event => form.setData('name', event.target.value)} error={form.errors.name} />
      <AccountButton type="submit" disabled={form.processing}>Save profile</AccountButton>
    </form>
  )
}

function EmailAddress({ email, emailConfirmed }: { email: string; emailConfirmed: boolean }) {
  const form = useForm({ email, currentPassword: '' })

  return (
    <form className="space-y-4 border-t border-border pt-5" aria-labelledby="email-heading" onSubmit={event => {
      event.preventDefault()
      form.put('/profile/email', { onFinish: () => form.reset('currentPassword') })
    }}>
      <h2 id="email-heading" className="text-lg font-semibold">Email address</h2>
      {!emailConfirmed && <p><AccountLink href="/confirm-email">Confirm your email address</AccountLink></p>}
      <Field id="email" label="New email" type="email" autoComplete="email" required maxLength={256}
        value={form.data.email} onChange={event => form.setData('email', event.target.value)} error={form.errors.email} />
      <Field id="email-current-password" label="Current password" type="password" autoComplete="current-password" required
        value={form.data.currentPassword} onChange={event => form.setData('currentPassword', event.target.value)} error={form.errors.currentPassword} />
      <AccountButton type="submit" disabled={form.processing || form.data.email === email}>Change email</AccountButton>
    </form>
  )
}

function ChangePassword() {
  const form = useForm({ currentPassword: '', newPassword: '' })

  return (
    <form className="space-y-4 border-t border-border pt-5" aria-labelledby="password-heading" onSubmit={event => {
      event.preventDefault()
      form.put('/profile/password', { onFinish: () => form.reset() })
    }}>
      <h2 id="password-heading" className="text-lg font-semibold">Password</h2>
      <Field id="current-password" label="Current password" type="password" autoComplete="current-password" required
        value={form.data.currentPassword} onChange={event => form.setData('currentPassword', event.target.value)} error={form.errors.currentPassword} />
      <Field id="new-password" label="New password" type="password" autoComplete="new-password" required minLength={8}
        value={form.data.newPassword} onChange={event => form.setData('newPassword', event.target.value)} error={form.errors.newPassword} />
      <FormError message={Object.entries(form.errors).find(([field]) => field === '')?.[1]} />
      <AccountButton type="submit" disabled={form.processing}>Change password</AccountButton>
    </form>
  )
}
