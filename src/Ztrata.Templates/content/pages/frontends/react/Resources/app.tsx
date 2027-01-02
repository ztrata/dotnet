import "./app.css"
import { createRoot } from 'react-dom/client'
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/react'

const pages = import.meta.glob<ResolvedComponent>('./pages/**/*.tsx')

createInertiaApp({
  resolve(name) {
    const loadPage = pages[`./pages/${name}.tsx`]
    if (!loadPage) throw new Error(`Inertia page "${name}" is not registered.`)
    return loadPage()
  },
  setup({ el, App, props }) {
    createRoot(el).render(<App {...props} />)
  },
})
