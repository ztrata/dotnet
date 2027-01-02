import { Head, Link } from '@inertiajs/react';
import bg from '@/assets/bg.webp';
import dotnet from '@/assets/dotnet.svg';
import inertia from '@/assets/inertia.svg';
import react from '@/assets/react.svg';
import ztrata from '@/assets/ztrata.svg';
import {
  Hero,
  HeroBackground,
  HeroHeader,
  HeroTitle,
} from '@/components/sections/hero';
import { buttonVariants } from '@/components/ui/button';

const technologies = [
  { name: '.NET', src: dotnet },
  { name: 'Ztrata', src: ztrata, className: 'dark:invert' },
  { name: 'React', src: react },
  { name: 'Inertia', src: inertia },
];

const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';

export default function Welcome({ signedIn }: { signedIn: boolean }) {
  return (
    <main className="relative">
      <Head title="Welcome" />
      <nav aria-label="Account" className="absolute inset-x-0 top-0 z-10 flex flex-wrap justify-end gap-2 p-4 sm:p-6">
        {signedIn ? (
          <Link href="/settings/general" className={buttonVariants()}>Settings</Link>
        ) : (
          <>
            <Link href="/register" className={buttonVariants()}>Register</Link>
            <Link href="/login" className={buttonVariants({ variant: 'outline' })}>Login</Link>
          </>
        )}
      </nav>
      <Hero className="flex min-h-svh flex-col justify-center">
        <HeroBackground>
          <img
            src={bg}
            width={1280}
            height={853}
            className="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden"
          />
          <div className="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent" />
        </HeroBackground>
        <HeroHeader className="max-w-sm!">
          <HeroTitle className="text-3xl!">{appName}</HeroTitle>
          <div className="mt-4 flex flex-col items-center gap-3">
            <p className="text-sm text-muted-foreground">Built with</p>
            <ul className="flex items-center justify-center gap-6">
              {technologies.map(({ name, src, className }) => (
                <li key={name}>
                  <img
                    src={src}
                    alt={name}
                    className={`pointer-events-none h-7 w-auto select-none ${className ?? ''}`}
                  />
                </li>
              ))}
            </ul>
          </div>
        </HeroHeader>
      </Hero>
    </main>
  );
}
