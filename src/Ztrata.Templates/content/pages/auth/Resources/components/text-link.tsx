import { Link } from '@inertiajs/react';
import { cn } from 'cn';
import type { ComponentProps } from 'react';

type Props = ComponentProps<typeof Link>;

export function TextLink({
  className = '',
  children,
  ...props
}: Props) {
  return (
    <Link
      className={cn(
        'text-foreground underline decoration-neutral-300 underline-offset-4 transition-colors duration-300 ease-out hover:decoration-current! dark:decoration-neutral-500',
        className,
      )}
      {...props}
    >
      {children}
    </Link>
  );
}
