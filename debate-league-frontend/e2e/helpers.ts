import { expect } from '@playwright/test';
import type { Page } from '@playwright/test';

export const PASSWORD = 'E2e-test-pw-12345';

/** Short random suffix so every run (and every user) is unique. */
export const unique = () => Math.random().toString(36).slice(2, 8);

export interface TestUser {
  username: string;
  email: string;
}

export const newUser = (prefix: string): TestUser => {
  const id = unique();
  return { username: `${prefix}-${id}`, email: `${prefix}-${id}@example.test` };
};

/** Registers through the real form and waits for the groups page. */
export async function register(page: Page, user: TestUser) {
  await page.goto('/login');
  await page.getByRole('button', { name: /Register/ }).click();
  await page.getByLabel('Username').fill(user.username);
  await page.getByLabel('Email').fill(user.email);
  await page.getByLabel('Password').fill(PASSWORD);
  await page.getByRole('button', { name: 'Register' }).click();
  await expect(page).toHaveURL(/\/groups$/);
}

/** Re-clicks Refresh until `assertion` holds. Votes and turns reach other players by refresh. */
export async function refreshUntil(page: Page, assertion: () => Promise<void>) {
  await expect(async () => {
    await page.getByRole('button', { name: 'Refresh' }).click();
    await assertion();
  }).toPass({ timeout: 30_000, intervals: [500, 1000, 2000] });
}
