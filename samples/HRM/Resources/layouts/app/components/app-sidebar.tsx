import { Link } from '@inertiajs/react';
import { BookOpen, FolderGit2, Settings, UserRound } from 'lucide-react';
import { AppLogo } from '@/components/branding/app-logo';
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from '@/components/ui/sidebar';
import { NavFooter } from './nav-footer';
import { NavMain } from './nav-main';
import { NavUser } from './nav-user';
import type { NavItem } from '@/types';

const mainNavItems: NavItem[] = [
  {
    title: 'Settings',
    href: '/settings/general',
    icon: Settings,
  },
];

const footerNavItems: NavItem[] = [
  {
    title: 'Repository',
    href: 'https://github.com/ztrata/dotnet',
    icon: FolderGit2,
  },
  {
    title: 'Documentation',
    href: 'https://ztrata.org/dotnet',
    icon: BookOpen,
  },
];

export function AppSidebar() {
  return (
    <Sidebar collapsible="icon" variant="inset">
      <SidebarHeader>
        <SidebarMenu className="min-h-12 justify-center">
          <SidebarMenuItem>
            <SidebarMenuButton
              size="lg"
              className="[[data-slot='sidebar'][data-collapsible='icon']_&]:p-0!"
              render={<Link href="/" prefetch />}
            >
              <AppLogo />
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarHeader>

      <SidebarContent className="pt-1">
        <NavMain items={mainNavItems} />
      </SidebarContent>

      <SidebarFooter>
        <NavFooter items={footerNavItems} className="mt-auto" />
        <NavUser />
      </SidebarFooter>
    </Sidebar>
  );
}
