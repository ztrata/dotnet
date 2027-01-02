import './app.css'
import { createApp, h, type DefineComponent } from 'vue'
import { createInertiaApp } from '@inertiajs/vue3'

const pages = import.meta.glob<DefineComponent>('./pages/**/*.vue')

createInertiaApp({
  resolve(name) {
    const loadPage = pages[`./pages/${name}.vue`]
    if (!loadPage) throw new Error(`Inertia page "${name}" is not registered.`)
    return loadPage()
  },
  setup({ el, App, props, plugin }) {
    createApp({ render: () => h(App, props) }).use(plugin).mount(el)
  },
})
