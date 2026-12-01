import { expect, test } from '@playwright/test'
import { logout } from './support/auth'

test.use({ viewport: { width: 390, height: 844 } })

test.describe('mobile layout', () => {
  test('navigates dashboard and leads with cards and drawer', async ({ page }) => {
    await page.goto('/')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    await expect(page.getByText('Total leads', { exact: true })).toBeVisible()

    await page.getByTitle('Leads').click()
    await expect(page.getByRole('heading', { name: 'Leads', exact: true })).toBeVisible()

    const table = page.getByRole('table')
    await expect(table).toBeHidden()

    const card = page.locator('button:has(p)').first()
    const leadName = await card.locator('p').first().innerText()
    await card.click()

    const dialog = page.getByRole('dialog', { name: 'Lead details' })
    await expect(dialog).toBeVisible()
    await expect(dialog).toContainText(leadName)

    await page.getByLabel('Close lead details').click()
    await expect(dialog).toBeHidden()

    await logout(page)
    await expect(page).toHaveURL(/\/login$/)
  })
})
