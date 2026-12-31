import { AccountLink, AccountPage } from './layout'

export default function Welcome({ signedIn }: { signedIn: boolean }) {
  return (
    <AccountPage title="Welcome to HRM">
      <nav aria-label="Account" className="flex flex-wrap gap-4">
        {signedIn ? (
          <>
            <AccountLink href="/employees">Employee directory</AccountLink>
            <AccountLink href="/profile">Your profile</AccountLink>
          </>
        ) : (
          <>
            <AccountLink href="/register">Create an account</AccountLink>
            <AccountLink href="/login">Sign in</AccountLink>
          </>
        )}
      </nav>
    </AccountPage>
  )
}
