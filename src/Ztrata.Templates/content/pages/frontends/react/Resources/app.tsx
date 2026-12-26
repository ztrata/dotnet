import "./app.css"
import { createRoot } from 'react-dom/client'
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/react'

createInertiaApp({
  resolve: name => import.meta.glob<ResolvedComponent>('./pages/**/*.tsx')[`./pages/${name}.tsx`](),
  setup({ el, App, props }) {
    createRoot(el).render(<App {...props} />)
  },
})
