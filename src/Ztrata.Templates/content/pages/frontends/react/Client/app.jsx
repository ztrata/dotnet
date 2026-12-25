import { createRoot } from 'react-dom/client'
import { createInertiaApp } from '@inertiajs/react'

createInertiaApp({
  resolve: name => import.meta.glob('./Pages/**/*.jsx')[`./Pages/${name}.jsx`](),
  setup({ el, App, props }) {
    createRoot(el).render(<App {...props} />)
  },
})
