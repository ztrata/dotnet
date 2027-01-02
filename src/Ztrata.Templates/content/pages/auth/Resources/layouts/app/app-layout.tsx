import { AppSidebarLayout } from './app-sidebar-layout';
import type { BreadcrumbItem } from '@/types';

export function AppLayout({
  breadcrumbs = [],
  children,
}: {
  breadcrumbs?: BreadcrumbItem[];
  children: React.ReactNode;
}) {
  return (
    <AppSidebarLayout breadcrumbs={breadcrumbs}>
      {children}
    </AppSidebarLayout>
  );
}
