import { mkdirSync } from 'node:fs'
import { dirname } from 'node:path'
import { expect, test as setup } from '@playwright/test'
import { getCredentials } from './support/auth'

const authFile = 'e2e/.auth/user.json'

setup('authenticate', async ({ request }) => {
  const { username, password } = getCredentials()

  const response = await request.post('/api/v1/auth/login', {
    data: { username, password },
  })

  expect(response.ok()).toBeTruthy()
  mkdirSync(dirname(authFile), { recursive: true })
  await request.storageState({ path: authFile })
})
