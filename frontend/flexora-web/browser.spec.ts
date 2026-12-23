import { expect, test } from '@playwright/test';
import { randomUUID } from 'node:crypto';
test('pricing and responsive layout', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.evaluate(() => document.fonts.ready);
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/landing.png' });
  await page.getByText('Explore pricing').click();
  await page.getByLabel('Extended gallery').check();
  await expect(page.getByText('₹248', { exact: true })).toBeVisible();
  await page.setViewportSize({ width: 375, height: 812 });
  await page.evaluate(() => window.scrollTo(0, 0));
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/mobile.png' });
});
test('register, onboard, preview, confirm, log out and sign in', async ({ page }) => {
  const slug = process.env.FLEXORA_E2E_SLUG;
  test.skip(!slug, 'Set a unique FLEXORA_E2E_SLUG on a seeded local test database.');
  const email = slug + '@example.com',
    password = randomUUID() + 'F1!';
  await page.goto('/register');
  await page.getByLabel('First name').fill('Demo');
  const credentials = async () => {
    await page.getByLabel('Email').fill(email);
    await page.getByLabel('Password').fill(password);
  };
  await credentials();
  await page.getByRole('button', { name: /Create account/ }).click();
  await page.getByLabel('Business name').fill('Test Bakery');
  await page.getByLabel('Business category').selectOption({ label: 'Bakery' });
  await page.getByLabel('Website address').fill(slug!);
  await page.getByRole('button', { name: /Create business/ }).click();
  await page.getByLabel('Extended Gallery').check();
  await page.getByRole('button', { name: /Preview price/ }).click();
  await expect(page.getByText('₹248', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: /Confirm demo plan/ }).click();
  await expect(page.getByText(/Plan saved/)).toBeVisible();
  await page.getByRole('button', { name: 'Log out' }).click();
  await page.waitForURL('https://localhost:4200/');
  await page.getByRole('link', { name: 'Log in' }).click();
  await credentials();
  await page.getByRole('button', { name: /Log in/ }).click();
  await expect(page.getByText(/Current plan · Active/)).toBeVisible();
  await expect(page.getByLabel('Extended Gallery')).toBeChecked();
});
