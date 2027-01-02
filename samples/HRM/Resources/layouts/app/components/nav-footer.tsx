import type { ComponentPropsWithoutRef } from 'react';
import {
  SidebarGroup,
  SidebarGroupContent,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from '@/components/ui/sidebar';
import { cn, toUrl } from '@/lib/utils';
import type { NavItem } from '@/types';

export function NavFooter({
  items,
  className,
  ...props
}: ComponentPropsWithoutRef<typeof SidebarGroup> & {
  items: NavItem[];
}) {
  return (
    <SidebarGroup
      {...props}
      className={cn("[[data-slot='sidebar'][data-collapsible='icon']_&]:p-0", className)}
    >
      <SidebarGroupContent>
        <SidebarMenu>
          {items.map((item) => (
            <SidebarMenuItem key={item.title}>
              <SidebarMenuButton
                className="text-neutral-600 hover:text-neutral-800 dark:text-neutral-300 dark:hover:text-neutral-100 [[data-slot='sidebar'][data-collapsible='icon']_&]:justify-center"
                render={
                  <a
                    href={toUrl(item.href)}
                    target="_blank"
                    rel="noopener noreferrer"
                  />
                }
              >
                {item.icon && (
                  <item.icon className="h-5 w-5" aria-hidden="true" />
                )}
                <span className="[[data-slot='sidebar'][data-collapsible='icon']_&]:sr-only">
                  {item.title}
                </span>
              </SidebarMenuButton>
            </SidebarMenuItem>
          ))}
        </SidebarMenu>
      </SidebarGroupContent>
    </SidebarGroup>
  );
}
