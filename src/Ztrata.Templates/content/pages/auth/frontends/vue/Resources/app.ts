import './app.css';
import { createApp, h, type DefineComponent } from 'vue';
import { createInertiaApp } from '@inertiajs/vue3';
import { initializeAppearance } from '@/lib/appearance';

const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
const pages = import.meta.glob<DefineComponent>('./pages/**/*.vue');

if (typeof window !== 'undefined') initializeAppearance();

createInertiaApp({
  resolve: (name) => {
    const loadPage = pages[`./pages/${name}.vue`];
    if (!loadPage) throw new Error(`Inertia page "${name}" is not registered.`);
    return loadPage();
  },
  title: (title) => title ? `${title} - ${appName}` : appName,
  progress: { color: '#4B5563' },
  setup({ el, App, props, plugin }) {
    createApp({ render: () => h(App, props) }).use(plugin).mount(el);
  },
});
