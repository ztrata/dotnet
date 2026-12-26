import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import type { AddressInfo } from 'node:net'
import { join } from 'node:path'
import type { Plugin } from 'vite'

const inertia = /import\s*\{[^}]*\bcreateInertiaApp\b[^}]*\}\s*from\s*['"](@inertiajs\/[\w-]+)['"]/

export default function bridge(): Plugin {
  return {
    name: 'ztrata',
    apply: 'serve',
    enforce: 'pre',
    config: () => ({
      clearScreen: false,
      server: { watch: { ignored: ['**/bin/**', '**/obj/**'] } },
    }),
    // Hot Data Reload: when the app's code changes, the page fetches its props again and keeps its state.
    transform(code, id, options) {
      const adapter = !options?.ssr && !id.includes('/node_modules/') && inertia.exec(code)?.[1]
      if (adapter) {
        return { code: code + listen(adapter), map: null }
      }
    },
    configureServer(server) {
      const { base, root, server: options } = server.config

      // The app calls this after a hot reload, and once it is running again after a restart.
      let reload: NodeJS.Timeout | undefined
      server.middlewares.use(`${base}@ztrata/reload`, (request, response) => {
        if (request.method === 'POST') {
          clearTimeout(reload)
          reload = setTimeout(() => server.ws.send('ztrata:reload'), 100)
        }
        response.statusCode = request.method === 'POST' ? 204 : 405
        response.end()
      })

      const folder = join(root, 'node_modules', '.ztrata')
      const file = join(folder, 'vite.json')
      const wait = process.env.ZTRATA_STOP_AFTER

      server.httpServer?.once('listening', () => {
        const { port } = server.httpServer!.address() as AddressInfo
        options.origin ??= `${options.https ? 'https' : 'http'}://localhost:${port}`
        mkdirSync(folder, { recursive: true })
        writeFileSync(file, JSON.stringify({ url: options.origin + base, pid: process.pid, stopsWithApp: Boolean(wait) }))
      })

      process.once('exit', () => {
        if (readPid(file, text => JSON.parse(text).pid) === process.pid) {
          rmSync(file, { force: true })
        }
      })

      if (wait) {
        let lastSeen = Date.now()
        const timer = setInterval(() => {
          if (isRunning(readPid(join(folder, 'app.pid'), Number))) {
            lastSeen = Date.now()
          } else if (Date.now() - lastSeen >= Number(wait) * 1000) {
            process.exit()
          }
        }, 1000)
        server.httpServer?.once('close', () => clearInterval(timer))
      }
    },
  }
}

function listen(adapter: string) {
  return `
import { router as ztrataRouter } from '${adapter}'
if (import.meta.hot) {
  import.meta.hot.on('ztrata:reload', () => ztrataRouter.reload({
    preserveErrors: true,
    // The page's own route may have been renamed, or the app may be restarting again.
    onHttpException: response => response.status !== 404,
    onNetworkError: () => false,
  }))
}
`
}

function readPid(file: string, parse: (text: string) => number) {
  try {
    return parse(readFileSync(file, 'utf8'))
  } catch {
    return undefined
  }
}

function isRunning(pid: number | undefined) {
  try {
    return pid !== undefined && process.kill(pid, 0)
  } catch (error) {
    return (error as NodeJS.ErrnoException).code === 'EPERM'
  }
}
