import { expect, test, type Page } from '@playwright/test'

async function openLeads(page: Page) {
  await page.goto('/leads')
  await expect(page.getByRole('heading', { name: 'Leads', exact: true })).toBeVisible()
  await expect(page.getByRole('table')).toBeVisible()
}

test.describe('leads table', () => {
  test.beforeEach(async ({ page }) => {
    await openLeads(page)
  })

  test('renders rows and opens the details drawer', async ({ page }) => {
    const table = page.getByRole('table')
    const rows = table.locator('tbody tr')
    await expect(rows.first()).toBeVisible()
    expect(await rows.count()).toBeGreaterThan(0)

    const leadName = (await rows.first().locator('td').first().innerText()).split('\n')[0]
    await rows.first().click()

    const dialog = page.getByRole('dialog', { name: 'Lead details' })
    await expect(dialog).toBeVisible()
    await expect(dialog).toContainText(leadName)
    await expect(dialog).toContainText('Bitrix #')
    await expect(dialog.getByRole('link', { name: /Open in Bitrix24/ })).toBeVisible()

    await page.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
  })

  test('refreshes the table from the header button', async ({ page }) => {
    const response = page.waitForResponse(
      (candidate) =>
        candidate.url().includes('/api/v1/leads?') &&
        candidate.request().method() === 'GET' &&
        candidate.status() === 200,
    )

    await page.getByRole('button', { name: 'Refresh', exact: true }).click()
    await response

    await expect(page.getByRole('table')).toBeVisible()
  })

  test('searches, filters, sorts, and paginates', async ({ page }) => {
    const table = page.getByRole('table')
    const rows = table.locator('tbody tr')
    const leadName = (await rows.first().locator('td').first().innerText()).split('\n')[0]

    await page.getByLabel('Search leads').fill(leadName)
    await expect(page).toHaveURL(/search=/)
    await expect(table).toContainText(leadName)

    await page.getByRole('button', { name: 'Clear' }).click()
    await expect(table).toBeVisible()

    await page.getByLabel('Filter by status').selectOption('IN_PROCESS')
    await expect(page).toHaveURL(/statusId=IN_PROCESS/)

    await page.getByLabel('Filter by sales representative').selectOption('unassigned')
    await expect(page).toHaveURL(/unassigned=true/)
    await expect(page.getByLabel('Filter by sales representative')).toHaveValue('unassigned')

    await page.getByRole('button', { name: 'Clear' }).click()
    await expect(table).toBeVisible()

    await table.getByRole('button', { name: /Source/ }).click()
    await expect(page).toHaveURL(/sortBy=source/)

    await page.getByLabel('Rows per page').selectOption('10')
    await expect(page).toHaveURL(/pageSize=10/)
    await expect(page.getByText(/Page 1 of/)).toBeVisible()
  })
})
