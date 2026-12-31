import { test, expect } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { readdir, readFile } from 'node:fs/promises'
import { join } from 'node:path'

const baseUrl = 'http://localhost:5080'
const mailFolder = '.ztrata/mail'

async function openMailLink(page, email, path) {
  let link
  await expect.poll(async () => {
    const files = await readdir(mailFolder).catch(error => {
      if (error.code === 'ENOENT') return []
      throw error
    })
    for (const file of files.filter(name => name.endsWith('.html'))) {
      const html = await readFile(join(mailFolder, file), 'utf8')
      if (!html.includes(email)) continue
      // FileTransport puts the HTML email in an escaped iframe srcdoc.
      link = [...html.matchAll(/href=&quot;([^"]+?)&quot;/g)].map(match => match[1])
        .find(href => href.startsWith(`${baseUrl}${path}?token=`))
      if (link) return true
    }
    return false
  }, { timeout: 15_000 }).toBe(true)
  await page.goto(link)
}

test('the generated app registers a user and resets their password', async ({ page }) => {
  test.setTimeout(60_000)
  const email = `ada-${randomUUID()}@example.test`
  const password = 'original password'
  const newPassword = 'replacement password'

  await page.goto(baseUrl)
  await page.getByRole('link', { name: 'Create an account' }).click()
  await page.getByLabel('Name').fill('Ada')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByRole('status')).toContainText('Check your inbox')

  await openMailLink(page, email, '/confirm-email')
  await page.getByRole('button', { name: 'Confirm email' }).click()
  await expect(page.getByRole('status')).toHaveText('Your email is confirmed.')
  await expect(page.getByLabel('Name')).toHaveValue('Ada')
  await page.getByLabel('Name').fill('Ada Lovelace')
  await page.getByRole('button', { name: 'Save profile' }).click()
  await expect(page.getByRole('status')).toHaveText('Your profile was updated.')
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('link', { name: 'Sign in' })).toBeVisible()

  await page.getByRole('link', { name: 'Sign in' }).click()
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByLabel('Name')).toHaveValue('Ada Lovelace')
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('link', { name: 'Sign in' })).toBeVisible()

  await page.getByRole('link', { name: 'Sign in' }).click()
  await page.getByRole('link', { name: 'Forgot password?' }).click()
  await expect(page.getByRole('heading', { name: 'Forgot password' })).toBeVisible()
  await page.getByLabel('Email').fill(email)
  await page.getByRole('button', { name: 'Send reset link' }).click()
  await expect(page.getByRole('status')).toContainText('you’ll receive a password reset link')

  await openMailLink(page, email, '/reset-password')
  await page.getByLabel('New password').fill(newPassword)
  await page.getByRole('button', { name: 'Reset password' }).click()
  await expect(page.getByRole('status')).toContainText('Your password was reset')

  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByLabel('Email')).toHaveAttribute('aria-invalid', 'true')

  await page.getByLabel('Password').fill(newPassword)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByLabel('Name')).toHaveValue('Ada Lovelace')

  const passwordForm = page.getByRole('form', { name: 'Password', exact: true })
  await passwordForm.getByLabel('Current password').fill(newPassword)
  await passwordForm.getByLabel('New password').fill('updated profile password')
  await passwordForm.getByRole('button', { name: 'Change password' }).click()
  await expect(page.getByRole('status')).toHaveText('Your password was changed.')
})
