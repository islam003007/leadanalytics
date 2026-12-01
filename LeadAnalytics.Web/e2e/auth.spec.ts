import { expect, test } from '@playwright/test'
import { getCredentials, login, logout } from './support/auth'

test.use({ storageState: { cookies: [], origins: [] } })

test.describe('authentication', () => {
  test('redirects unauthenticated visitors to login', async ({ page }) => {
    await page.goto('/')

    await expect(page).toHaveURL(/\/login$/)
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
  })

  test('rejects an invalid password', async ({ page }) => {
    const { username } = getCredentials()

    await page.goto('/login')
    await page.locator('#username').fill(username)
    await page.locator('#password').fill('definitely-not-the-password')
    await page.getByRole('button', { name: 'Sign in' }).click()

    await expect(page.getByText(/invalid|incorrect|password/i).first()).toBeVisible()
    await expect(page).toHaveURL(/\/login$/)
  })

  test('signs in and signs out', async ({ page }) => {
    await login(page)

    await expect(page.getByText('Total leads')).toBeVisible()
    await logout(page)

    await expect(page).toHaveURL(/\/login$/)
    await expect(page.locator('#username')).toBeVisible()
  })
})
