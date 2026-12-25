import { createInertiaApp } from '@inertiajs/svelte'

createInertiaApp({
  resolve: name => import.meta.glob('./Pages/**/*.svelte')[`./Pages/${name}.svelte`](),
})
