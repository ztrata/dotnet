import { Link, router } from '@inertiajs/react';
import { LogOut, Settings } from 'lucide-react';
import {
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
} from '@/components/ui/dropdown-menu';
import { useMobileNavigation } from '@/hooks/use-mobile-navigation';
import { UserInfo } from './user-info';
import type { User } from '@/types';

type Props = {
  user: User;
};

export function UserMenuContent({ user }: Props) {
  const cleanup = useMobileNavigation();

  const handleLogout = () => {
    cleanup();
    router.flushAll();
  };

  return (
    <>
      <DropdownMenuGroup>
        <DropdownMenuLabel className="p-0 font-normal">
          <div className="flex items-center gap-2 px-1 py-1.5 text-left text-sm">
            <UserInfo user={user} showEmail={true} />
          </div>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem
          value="settings"
          className="cursor-pointer"
          render={
            <Link href="/settings/general" prefetch onClick={cleanup} />
          }
        >
          <Settings />
          Settings
        </DropdownMenuItem>
      </DropdownMenuGroup>
      <DropdownMenuSeparator />
      <DropdownMenuItem
        value="logout"
        className="cursor-pointer"
        render={
          <Link
            href="/logout"
            method="post"
            as="button"
            onClick={handleLogout}
            data-test="logout-button"
          />
        }
      >
        <LogOut />
        Log out
      </DropdownMenuItem>
    </>
  );
}
