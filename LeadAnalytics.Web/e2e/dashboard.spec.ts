import { expect, test } from '@playwright/test'

test.describe('dashboard', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
  })

  test('shows all required metrics and chart sections', async ({ page }) => {
    for (const label of ['Total leads', 'New leads', 'Top source', 'Top representative']) {
      await expect(page.getByText(label, { exact: true })).toBeVisible()
    }

    for (const title of [
      'Leads over time',
      'Leads by source',
      'Leads by status',
      'Performance by representative',
    ]) {
      await expect(page.getByRole('heading', { name: title })).toBeVisible()
    }
  })

  test('changes period presets and applies a custom range', async ({ page }) => {
    await page.getByRole('button', { name: 'Today' }).click()
    await expect(page).toHaveURL(/period=Today/)

    await page.getByRole('button', { name: 'Custom' }).click()
    const today = new Date().toISOString().slice(0, 10)
    await page.getByLabel('Custom range start').fill(today)
    await page.getByLabel('Custom range end').fill(today)
    await page.getByRole('button', { name: 'Apply' }).click()

    await expect(page).toHaveURL(/period=Custom/)
    await expect(page).toHaveURL(new RegExp(`from=${today}`))
    await expect(page.getByText('Total leads', { exact: true })).toBeVisible()
  })

  test('triggers a sync from the sidebar', async ({ page }) => {
    const response = page.waitForResponse(
      (candidate) =>
        candidate.url().includes('/api/v1/integrations/bitrix24/sync-now') &&
        [200, 409].includes(candidate.status()),
      { timeout: 30_000 },
    )

    await page.getByTitle('Sync now').click()
    const syncResponse = await response

    expect([200, 409]).toContain(syncResponse.status())
    await expect(page.getByText(/Synced|Sync attention/).first()).toBeVisible()
  })

  test('refreshes the aggregate data', async ({ page }) => {
    const response = page.waitForResponse(
      (candidate) => candidate.url().includes('/api/v1/dashboard') && candidate.status() === 200,
    )

    await page.getByRole('button', { name: 'Refresh', exact: true }).click()

    await response
    await expect(page.getByText('Total leads', { exact: true })).toBeVisible()
  })
})
