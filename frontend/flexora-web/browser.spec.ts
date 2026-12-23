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
test('owner onboarding, publishing and visitor enquiry lifecycle', async ({ page }) => {
  test.setTimeout(100000);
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
  await page.getByRole('button', { name: 'Subscription', exact: true }).click();
  await expect(page.getByText(/Current plan · Active/)).toBeVisible();
  await expect(page.getByLabel('Extended Gallery')).toBeChecked();
  const button = (name: string) => page.getByRole('button', { name, exact: true });
  await button('Business profile').click();
  await page.getByLabel('Description').fill('Fresh bread every morning');
  await page.getByLabel('Public email').fill('bakery@example.com');
  await page.getByText('Working hours', { exact: true }).click();
  await page.getByLabel('Monday', { exact: true }).selectOption('Open');
  await button('Save profile →').click();
  await expect(page.getByText('Profile saved.')).toBeVisible();
  await button('Media').click();
  const png = {
    name: 'demo.png',
    mimeType: 'image/png',
    buffer: Buffer.from(
      'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=',
      'base64',
    ),
  };
  await page.getByLabel('Upload logo').setInputFiles(png);
  await expect(button('Remove logo')).toBeVisible();
  await page.getByLabel('Add gallery photo').setInputFiles(png);
  await expect(button('Delete photo')).toBeVisible();
  await button('Catalogue').click();
  await button('+ Add item').click();
  await page.getByLabel('Item name').fill('Banana bread');
  await page.getByLabel(/Price in INR/).fill('120');
  await button('Save item').click();
  await expect(button('Edit item')).toBeVisible();
  await page.getByLabel('Cover image').setInputFiles(png);
  await expect(button('Remove cover')).toBeVisible();
  await button('Website').click();
  page.on('dialog', (d) => d.accept());
  await button('Publish website').click();
  await expect(button('Unpublish')).toBeVisible();
  const visitor = await page
    .context()
    .browser()!
    .newPage({ ignoreHTTPSErrors: true, viewport: { width: 375, height: 812 } });
  await visitor.goto('https://localhost:4200/site/' + slug);
  await expect(visitor.getByText('Fresh bread every morning')).toBeVisible();
  await visitor.getByRole('button', { name: 'Enquire →' }).click();
  await visitor.getByLabel('Your name').fill('Demo visitor');
  await visitor.getByLabel('Phone').fill('9000000000');
  await visitor.getByLabel('Message').fill('Is pickup available?');
  await visitor.getByRole('button', { name: 'Send enquiry →' }).click();
  await expect(visitor.getByText(/Enquiry sent/)).toBeVisible();
  expect(await visitor.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  await button('Enquiries').click();
  await expect(page.getByText('Is pickup available?')).toBeVisible();
  await page.getByLabel('Status for Demo visitor').selectOption('Contacted');
  await expect(page.getByText('Enquiry updated.')).toBeVisible();
  await button('Overview').click();
  await expect(page.getByText('Contacted', { exact: true })).toBeVisible();
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/dashboard.png', fullPage: true });
  await page.setViewportSize({ width: 375, height: 812 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({
      path: process.env.FLEXORA_SHOTS + '/dashboard-mobile.png',
      fullPage: true,
    });
  await button('Website').click();
  await button('Unpublish').click();
  await expect(button('Publish website')).toBeVisible();
  await visitor.reload();
  await expect(visitor.getByText('Website unavailable')).toBeVisible();
  await visitor.close();
  await button('Catalogue').click();
  await button('Delete item').click();
  await expect(page.getByText('Removed.')).toBeVisible();
  await button('Media').click();
  await button('Delete photo').click();
  await expect(button('Delete photo')).toHaveCount(0);
  await button('Remove logo').click();
  await expect(button('Remove logo')).toHaveCount(0);
});
