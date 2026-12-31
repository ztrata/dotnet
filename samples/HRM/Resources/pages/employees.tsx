import { useForm } from '@inertiajs/react'
import { AccountButton, AccountLink, AccountPage, Field } from './auth/layout'

type Employee = { id: number; name: string; department: string; workEmail: string }

export default function Employees({ employees }: { employees: Employee[] }) {
  const form = useForm({ name: '', department: '', workEmail: '' })

  return (
    <AccountPage title="Employee directory">
      <AccountLink href="/profile">Your profile</AccountLink>
      <section aria-labelledby="directory-heading" className="space-y-3">
        <h2 id="directory-heading" className="text-lg font-semibold">Employees</h2>
        {employees.length === 0 ? <p>No employees added yet.</p> : (
          <ul className="divide-y divide-border" aria-label="Employees">
            {employees.map(employee => (
              <li key={employee.id} className="space-y-1 py-3">
                <p className="font-medium">{employee.name}</p>
                <p className="text-sm text-muted-foreground">{employee.department}</p>
                <p className="break-all text-sm">{employee.workEmail}</p>
              </li>
            ))}
          </ul>
        )}
      </section>
      <form className="space-y-4 border-t border-border pt-5" aria-labelledby="add-heading" onSubmit={event => {
        event.preventDefault()
        form.post('/employees', { onSuccess: () => form.reset() })
      }}>
        <h2 id="add-heading" className="text-lg font-semibold">Add employee</h2>
        <Field id="name" label="Full name" required maxLength={120}
          value={form.data.name} onChange={event => form.setData('name', event.target.value)} error={form.errors.name} />
        <Field id="department" label="Department" required maxLength={120}
          value={form.data.department} onChange={event => form.setData('department', event.target.value)} error={form.errors.department} />
        <Field id="workEmail" label="Work email" type="email" required maxLength={256}
          value={form.data.workEmail} onChange={event => form.setData('workEmail', event.target.value)} error={form.errors.workEmail} />
        <AccountButton type="submit" disabled={form.processing}>Add employee</AccountButton>
      </form>
    </AccountPage>
  )
}
