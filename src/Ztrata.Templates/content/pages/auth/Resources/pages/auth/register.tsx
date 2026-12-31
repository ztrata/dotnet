import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field, FormError } from './layout'

export default function Register() {
  const form = useForm({ name: '', email: '', password: '' })

  return (
    <AccountPage title="Create an account">
      <form className="space-y-4" onSubmit={event => {
        event.preventDefault()
        form.post('/register', { onFinish: () => form.reset('password') })
      }}>
        <Field id="name" label="Name" autoComplete="name" required maxLength={100}
          value={form.data.name} onChange={event => form.setData('name', event.target.value)} error={form.errors.name} />
        <Field id="email" label="Email" type="email" autoComplete="email" required maxLength={256}
          value={form.data.email} onChange={event => form.setData('email', event.target.value)} error={form.errors.email} />
        <Field id="password" label="Password" type="password" autoComplete="new-password" required minLength={8}
          value={form.data.password} onChange={event => form.setData('password', event.target.value)} error={form.errors.password} />
        <FormError message={Object.entries(form.errors).find(([field]) => field === '')?.[1]} />
        <AccountButton type="submit" disabled={form.processing}>Create account</AccountButton>
      </form>
      <AccountLink href="/login">Already have an account? Sign in</AccountLink>
    </AccountPage>
  )
}
