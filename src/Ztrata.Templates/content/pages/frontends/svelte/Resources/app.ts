import './app.css'
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/svelte'

const pages = import.meta.glob<ResolvedComponent>('./pages/**/*.svelte')

createInertiaApp({
  resolve(name) {
    const loadPage = pages[`./pages/${name}.svelte`]
    if (!loadPage) throw new Error(`Inertia page "${name}" is not registered.`)
    return loadPage()
  },
})
