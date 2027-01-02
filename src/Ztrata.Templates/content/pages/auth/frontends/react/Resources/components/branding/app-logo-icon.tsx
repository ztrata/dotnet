import type { ComponentPropsWithoutRef } from 'react';
import ztrata from '@/assets/ztrata.svg';
import { cn } from 'cn';

export function AppLogoIcon({ className, style, ...props }: ComponentPropsWithoutRef<'span'>) {
  return (
    <span
      {...props}
      aria-hidden="true"
      className={cn('inline-block aspect-[615/564] bg-current mask-contain mask-center mask-no-repeat', className)}
      style={{ maskImage: `url("${ztrata}")`, ...style }}
    />
  );
}
