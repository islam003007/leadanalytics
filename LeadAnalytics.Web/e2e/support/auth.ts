import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { expect, type Page } from '@playwright/test'

function readLocalEnvironment(): Record<string, string> {
  const candidates = [resolve(process.cwd(), '.env'), resolve(process.cwd(), '..', '.env')]

  for (const file of candidates) {
    try {
      const content = readFileSync(file, 'utf8')
      const env: Record<string, string> = {}

      for (const line of content.split(/\r?\n/)) {
        const trimmed = line.trim()
        if (!trimmed || trimmed.startsWith('#') || !trimmed.includes('=')) continue

        const [key, ...rest] = trimmed.split('=')
        let value = rest.join('=').trim()
        if (
          value.length >= 2 &&
          ((value.startsWith("'") && value.endsWith("'")) ||
            (value.startsWith('"') && value.endsWith('"')))
        ) {
          value = value.slice(1, -1)
        }

        env[key.trim()] = value
      }

      return env
    } catch {
      // Try the next candidate.
    }
  }

  return {}
}

export function getCredentials() {
  const local = readLocalEnvironment()
  const username = process.env.E2E_USERNAME ?? local.ADMIN_USERNAME
  const password = process.env.E2E_PASSWORD ?? local.ADMIN_PASSWORD

  if (!username || !password) {
    throw new Error(
      'E2E credentials are missing. Set E2E_USERNAME/E2E_PASSWORD or provide ADMIN_USERNAME/ADMIN_PASSWORD in the root .env.',
    )
  }

  return { username, password }
}

export async function login(page: Page) {
  const { username, password } = getCredentials()

  await page.goto('/login')
  await page.locator('#username').fill(username)
  await page.locator('#password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.waitForURL((url) => url.pathname === '/', { timeout: 15_000 })
  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
}

export async function logout(page: Page) {
  await page.locator('button[title="Sign out"]:visible').first().click()
  await page.waitForURL((url) => url.pathname === '/login', { timeout: 10_000 })
}
