import { AppLogoIcon } from '@/components/branding/app-logo-icon';

export function AppLogo() {
  const name = import.meta.env.VITE_APP_NAME || 'ZtrataApp';

  return (
    <>
      <div className="flex size-8 shrink-0 items-center justify-center rounded-md bg-sidebar-primary text-sidebar-primary-foreground">
        <AppLogoIcon className="size-5 fill-current text-white dark:text-black" />
      </div>
      <div className="ml-1 grid min-w-0 flex-1 text-left text-sm [[data-slot='sidebar'][data-collapsible='icon']_&]:sr-only">
        <span className="mb-0.5 truncate leading-tight font-semibold">
          {name}
        </span>
      </div>
    </>
  );
}
