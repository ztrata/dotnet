import './app.css'
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte'

createInertiaApp({
  resolve: name => import.meta.glob<ResolvedComponent>('./pages/**/*.svelte')[`./pages/${name}.svelte`](),
})
