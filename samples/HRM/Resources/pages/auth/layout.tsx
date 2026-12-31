import { Head, Link } from '@inertiajs/react'
import type { ComponentProps, ReactNode } from 'react'

export function AccountPage({ title, children }: { title: string; children: ReactNode }) {
  return (
    <>
      <Head title={title} />
      <main className="mx-auto flex min-h-svh w-full max-w-lg flex-col justify-center gap-5 px-5 py-12 text-foreground">
        <AccountLink href="/">Home</AccountLink>
        <div className="space-y-5 rounded-xl border border-border bg-card p-6 text-card-foreground shadow-sm sm:p-8">
          <h1 className="text-2xl font-semibold">{title}</h1>
          {children}
        </div>
      </main>
    </>
  )
}

export function AccountLink(props: ComponentProps<typeof Link>) {
  return <Link className="w-fit rounded-sm underline underline-offset-4 focus-visible:outline-2 focus-visible:outline-offset-4" {...props} />
}

export function AccountButton({ children, ...props }: ComponentProps<'button'>) {
  return (
    <button className="w-fit rounded-md bg-primary px-4 py-2 font-medium text-primary-foreground focus-visible:outline-2 focus-visible:outline-offset-4 disabled:opacity-60" {...props}>
      {children}
    </button>
  )
}

export function Field({ label, id, error, ...props }: ComponentProps<'input'> & {
  label: string; id: string; error?: string
}) {
  return (
    <div className="space-y-1">
      <label htmlFor={id} className="block font-medium">{label}</label>
      <input
        {...props}
        id={id}
        name={id}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${id}-error` : undefined}
        className="block w-full rounded-md border border-input bg-background px-3 py-2 text-foreground focus-visible:outline-2 focus-visible:outline-offset-2"
      />
      <FormError id={`${id}-error`} message={error} />
    </div>
  )
}

export function FormError({ id, message }: { id?: string; message?: string }) {
  if (!message) return null
  return <p id={id} role="alert" className="text-sm text-destructive">{message}</p>
}

export function Status({ children }: { children?: ReactNode }) {
  if (!children) return null
  return <p role="status" className="rounded-md bg-muted px-3 py-2 text-foreground">{children}</p>
}
