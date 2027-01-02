import './app.css';
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte';
import { initializeAppearance } from '@/lib/appearance';

const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
const pages = import.meta.glob<ResolvedComponent>('./pages/**/*.svelte');

if (typeof window !== 'undefined') initializeAppearance();

createInertiaApp({
  resolve: (name) => {
    const loadPage = pages[`./pages/${name}.svelte`];
    if (!loadPage) throw new Error(`Inertia page "${name}" is not registered.`);
    return loadPage();
  },
  title: (title) => title ? `${title} - ${appName}` : appName,
  progress: { color: '#4B5563' },
});
