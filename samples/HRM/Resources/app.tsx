import './app.css';
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/react';
import { Toaster } from '@/components/ui/toast';
import { TooltipProvider } from '@/components/ui/tooltip';
import { initializeTheme } from '@/hooks/use-appearance';
import { AppLayout } from '@/layouts/app/app-layout';
import { AuthLayout } from '@/layouts/auth/auth-layout';
import { SettingsLayout } from '@/layouts/settings/settings-layout';

const appName = import.meta.env.VITE_APP_NAME || 'HRM';
const pages = import.meta.glob<ResolvedComponent>([
  './pages/auth/{confirm-password,forgot-password,login,register,reset-password,two-factor-challenge,verify-email}.tsx',
  './pages/settings/{general,security}.tsx',
  './pages/welcome.tsx',
]);

initializeTheme();

createInertiaApp({
  resolve: (name) => {
    const loadPage = pages[`./pages/${name}.tsx`];
    if (!loadPage) {
      throw new Error(`Inertia page "${name}" is not registered in HRM.`);
    }
    return loadPage();
  },
  title: (title) => (title ? `${title} - ${appName}` : appName),
  layout: (name) => {
    if (name === 'welcome') return null;
    if (name.startsWith('auth/')) return AuthLayout;
    if (name.startsWith('settings/')) return [AppLayout, SettingsLayout];
    return AppLayout;
  },
  strictMode: true,
  withApp(app) {
    return (
      <TooltipProvider delayDuration={0}>
        {app}
        <Toaster />
      </TooltipProvider>
    );
  },
  progress: {
    color: '#4B5563',
  },
});
