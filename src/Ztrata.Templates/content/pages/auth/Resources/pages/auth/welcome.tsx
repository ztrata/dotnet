import { AccountLink, AccountPage } from './layout'

export default function Welcome({ signedIn }: { signedIn: boolean }) {
  return (
    <AccountPage title="Welcome to ZtrataApp">
      <nav aria-label="Account" className="flex flex-wrap gap-4">
        {signedIn ? <AccountLink href="/profile">Your profile</AccountLink> : (
          <>
            <AccountLink href="/register">Create an account</AccountLink>
            <AccountLink href="/login">Sign in</AccountLink>
          </>
        )}
      </nav>
    </AccountPage>
  )
}
