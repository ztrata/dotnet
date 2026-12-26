import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import type { AddressInfo } from 'node:net'
import { join } from 'node:path'
import type { Plugin } from 'vite'

export default function bridge(): Plugin {
  return {
    name: 'ztrata',
    apply: 'serve',
    config: () => ({
      clearScreen: false,
      server: { watch: { ignored: ['**/bin/**', '**/obj/**'] } },
    }),
    configureServer(server) {
      const { root, server: options } = server.config
      const folder = join(root, 'node_modules', '.ztrata')
      const file = join(folder, 'vite.json')
      const wait = process.env.ZTRATA_STOP_AFTER

      server.httpServer?.once('listening', () => {
        const { port } = server.httpServer!.address() as AddressInfo
        options.origin ??= `${options.https ? 'https' : 'http'}://localhost:${port}`
        mkdirSync(folder, { recursive: true })
        writeFileSync(file, JSON.stringify({ url: options.origin, pid: process.pid, stopsWithApp: Boolean(wait) }))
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
