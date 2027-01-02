import { usePage } from '@inertiajs/react';
import { ChevronsUpDown } from 'lucide-react';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from '@/components/ui/sidebar';
import { useIsMobile } from '@/hooks/use-mobile';
import { UserInfo } from './user-info';
import { UserMenuContent } from './user-menu-content';

export function NavUser() {
  const { auth } = usePage().props;
  const { state } = useSidebar();
  const isMobile = useIsMobile();

  if (!auth.user) {
    return null;
  }

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu
          positioning={{
            placement:
              !isMobile && state === 'collapsed'
                ? 'left-end'
                : 'bottom-end',
          }}
        >
          <DropdownMenuTrigger
            render={
              <SidebarMenuButton
                size="lg"
                className="group text-sidebar-accent-foreground data-open:bg-sidebar-accent [[data-slot='sidebar'][data-collapsible='icon']_&]:p-0!"
                data-test="sidebar-menu-button"
              />
            }
          >
            <UserInfo user={auth.user} />
            <ChevronsUpDown
              aria-hidden="true"
              className="ml-auto size-4 [[data-slot='sidebar'][data-collapsible='icon']_&]:hidden"
            />
          </DropdownMenuTrigger>
          <DropdownMenuContent className="min-w-56 rounded-lg">
            <UserMenuContent user={auth.user} />
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}
