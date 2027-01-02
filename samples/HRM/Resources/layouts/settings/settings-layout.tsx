import { Link } from '@inertiajs/react';
import { Shield, UserRound } from 'lucide-react';
import type { PropsWithChildren } from 'react';
import { Button } from '@/components/ui/button';
import { useCurrentUrl } from '@/hooks/use-current-url';
import { cn } from 'cn';

const sidebarNavItems = [
  {
    title: 'General',
    href: '/settings/general',
    icon: UserRound,
  },
  {
    title: 'Security',
    href: '/settings/security',
    icon: Shield,
  },
];

export function SettingsLayout({ children }: PropsWithChildren) {
  const { isCurrentUrl } = useCurrentUrl();

  return (
    <div className="@container/settings mx-auto w-full max-w-4xl px-4 py-8 sm:px-6 sm:py-10">
      <header className="mb-8">
        <h1 className="text-xl font-semibold tracking-tight">Settings</h1>
        <p className="mt-1 text-sm text-muted-foreground">Manage your preferences and security.</p>
      </header>

      <div className="grid gap-5 @3xl/settings:grid-cols-[9rem_minmax(0,1fr)] @3xl/settings:gap-7">
        <nav className="flex flex-wrap gap-1 @3xl/settings:flex-col" aria-label="Account settings">
          {sidebarNavItems.map(({ title, href, icon: Icon }) => {
            const active = isCurrentUrl(href);
            return (
              <Button
                key={href}
                variant="ghost"
                className={cn('justify-start gap-2 px-3 text-sm', active ? 'bg-muted' : 'text-muted-foreground')}
                render={<Link href={href} aria-current={active ? 'page' : undefined} />}
              >
                <Icon aria-hidden="true" />
                {title}
              </Button>
            );
          })}
        </nav>

        <div className="min-w-0">{children}</div>
      </div>
    </div>
  );
}
