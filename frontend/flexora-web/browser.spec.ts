import { expect, test } from '@playwright/test';
import { randomUUID } from 'node:crypto';
test('pricing and responsive layout', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.evaluate(() => document.fonts.ready);
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/landing.png' });
  await page.getByText('Explore pricing').click();
  await page.getByLabel('Online payments').check();
  await expect(page.getByText('₹298', { exact: true })).toBeVisible();
  await page.getByRole('button', {name: 'Reset estimate'}).click();
  await expect(page.getByLabel('Online payments')).not.toBeChecked();
  await expect(page.locator('#pricing .amount')).toHaveText('₹199');
  await page.setViewportSize({ width: 375, height: 812 });
  await page.evaluate(() => window.scrollTo(0, 0));
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  if (process.env.FLEXORA_SHOTS)
    await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/mobile.png' });
});
test('owner onboarding, publishing and visitor enquiry lifecycle', async ({ page }) => {
  test.setTimeout(180000);
  page.setDefaultTimeout(45000);
  // Optional isolated Release API while the developer keeps the Debug API running.
  const useRelease = async (target: typeof page) => {
    if (process.env.FLEXORA_RELEASE_TEST === '1') {
      await target.route('**/api/**', async route => {
        const url = new URL(route.request().url());
        url.port = '7144';
        await route.fulfill({ response: await route.fetch({ url: url.href }) });
      });
    }
  };
  await useRelease(page);
  const measure = async (target: typeof page, paths: string[]) => {
    if (!process.env.FLEXORA_PERF || process.env.FLEXORA_RELEASE_TEST !== '1') return;
    const times: number[] = [];
    for (let round = 0; round < 12; round++) {
      const start = performance.now();
      await Promise.all(paths.map(async path => {
        const response = await target.request.get('https://localhost:7144/api/v1/' + path);
        expect(response.ok()).toBeTruthy();
        await response.body();
        await response.dispose();
      }));
      if (round >= 3) times.push(performance.now() - start);
    }
    console.log('API median ms', times.sort((a,b) => a-b)[4].toFixed(1), 'requests per group', paths.length);
  };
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
  await expect(page).toHaveURL(/\/dashboard$/, { timeout: 45000 });
  await page.reload();
  await expect(page).toHaveURL(/\/dashboard$/);
  await page.getByLabel('Business name').fill('Test Bakery', { timeout: 45000 });
  await page.getByLabel('Business category').selectOption({ label: 'Bakery' });
  await page.getByLabel('Website address').fill(slug!);
  const creation = page.waitForResponse(r => r.url().endsWith('/api/v1/business') && r.request().method() === 'POST');
  await page.getByRole('button', { name: /Create business/ }).click();
  const ownerRoot = 'business/' + (await (await creation).json()).id;
  await page.getByLabel('Payment Integration').check();
  await page.getByRole('button', { name: /Preview price/ }).click();
  await expect(page.getByText('₹298', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: /Confirm demo plan/ }).click();
  await expect(page.getByText(/Plan saved/)).toBeVisible();
  await page.getByRole('button', { name: 'Log out' }).click();
  await page.waitForURL('/');
  await page.goto('/dashboard');
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByLabel('Business name')).toHaveCount(0);
  await credentials();
  await page.getByRole('button', { name: /Log in/ }).click();
  await page.getByRole('button', { name: 'Subscription', exact: true }).click();
  await expect(page.getByText(/Current plan · Active/)).toBeVisible();
  await expect(page.getByLabel('Payment Integration')).toBeChecked();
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
      await page.evaluate(() => {
        const canvas = document.createElement('canvas');
        canvas.width = canvas.height = 256;
        const ctx = canvas.getContext('2d')!;
        ctx.fillStyle = '#893957';
        ctx.fillRect(0, 0, 256, 256);
        ctx.fillStyle = '#fff6e7';
        ctx.font = 'bold 108px Georgia';
        ctx.textAlign = 'center';
        ctx.fillText('TB', 128, 165);
        return canvas.toDataURL().split(',')[1];
      }),
      'base64',
    ),
  };
  await page.getByLabel('Upload logo').setInputFiles(png);
  await expect(button('Remove logo')).toBeVisible();
  const illustration = await page.evaluate(async () => {
    const image = new Image();
    image.src = '/shop.svg';
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = 960;
    canvas.height = 900;
    const ctx = canvas.getContext('2d')!;
    ctx.fillStyle = '#fff6e7';
    ctx.fillRect(0, 0, 960, 900);
    ctx.drawImage(image, 0, 59, 960, 782);
    return canvas.toDataURL().split(',')[1];
  });
  await page
    .getByLabel('Add gallery photo')
    .setInputFiles({ ...png, buffer: Buffer.from(illustration, 'base64') });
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
  let dismissNext = false;
  page.on('dialog', d => dismissNext ? d.dismiss() : d.accept());
  await page.getByRole('button', { name: /Market/ }).click();
  await expect(page.locator('.store')).toHaveAttribute('data-layout', 'Market');
  await page.getByRole('button', { name: /Studio/ }).click();
  await button('Colour #893957').click();
  await page.getByLabel('Heading font').selectOption('Traditional');
  await page.getByLabel('Hero headline').fill('Fresh from our ovens');
  await page.getByText(/Tamil content/).click();
  await page.getByLabel('Tamil headline').fill('தினமும் புதிதாய்');
  await page.getByLabel('Tamil introduction').fill('எங்கள் பேக்கரிக்கு வரவேற்கிறோம்');
  await button('Banner photo 1').click();
  await button('Mobile').click();
  await expect(page.locator('.frame.phone .banner')).toBeVisible();
  await expect(button('Publish website')).toBeDisabled();
  await button('Save design').click();
  await expect(page.getByText('Design saved.')).toBeVisible();
  await page.getByText(/Tamil content/).click();
  await button('Full width').click();
  if (process.env.FLEXORA_SHOTS)
    await page.locator('.design').screenshot({ path: process.env.FLEXORA_SHOTS + '/designer.png' });
  await measure(page, [ownerRoot + '/profile', ownerRoot + '/catalogue']);
  await measure(page, [ownerRoot + '/profile?includeCatalogue=true']);
  await button('Publish website').click();
  await expect(button('Unpublish')).toBeVisible();
  const visitor = await page
    .context()
    .browser()!
    .newPage({ ignoreHTTPSErrors: process.env.FLEXORA_PACKAGED_DEMO !== '1', viewport: { width: 375, height: 812 } });
  await useRelease(visitor);
  await visitor.goto(new URL('/site/' + slug, page.url()).href);
  await expect(visitor.locator('.store')).toHaveAttribute('data-layout', 'Studio');
  await expect(visitor.locator('.store')).toHaveAttribute('data-font', 'Traditional');
  await expect(visitor.locator('img.banner')).toBeVisible();
  await visitor.getByLabel('Open chat').click();
  await visitor.locator('.quick button').first().click();
  await expect(visitor.getByRole('log')).toContainText('Banana bread');
  await visitor.getByLabel('Close chat').click();
  await measure(visitor, ['public/' + slug, 'public/' + slug + '/catalogue']);
  await measure(visitor, ['public/' + slug + '?includeCatalogue=true']);
  await visitor.getByRole('button', { name: 'தமிழ்' }).click();
  await expect(visitor.getByText('தினமும் புதிதாய்')).toBeVisible();
  await expect(visitor.getByText('எங்கள் பேக்கரிக்கு வரவேற்கிறோம்')).toBeVisible();
  expect(await visitor.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  if (process.env.FLEXORA_SHOTS)
    await visitor.screenshot({ path: process.env.FLEXORA_SHOTS + '/tamil.png' });
  await visitor.getByRole('button', { name: 'English' }).click();
  await expect(visitor.getByText('Fresh bread every morning')).toBeVisible();
  await visitor.getByRole('button', { name: 'Enquire →' }).click();
  await visitor.getByLabel('Your name').fill('Demo visitor');
  await visitor.getByLabel('Phone').fill('9000000000');
  await visitor.getByLabel('Message').fill('Is pickup available?');
  await visitor.getByRole('button', { name: 'Send enquiry →' }).click();
  await expect(visitor.getByText(/Enquiry sent/)).toBeVisible();
  expect(await visitor.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  await button('Enquiries').click();
  await expect(page.getByText('1 enquiry', { exact: true })).toBeVisible();
  await expect(page.getByText(/Plan saved/)).toHaveCount(0);
  await expect(page.getByText('Is pickup available?')).toBeVisible();
  await page.getByLabel('Status for Demo visitor').selectOption('Contacted');
  await expect(page.getByText('Enquiry updated.')).toBeVisible();
  await button('Overview').click();
  await expect(page.locator('b').filter({ hasText: /^Contacted$/ })).toBeVisible();
  await button('Subscription').click();
  dismissNext = true;
  await button('Cancel subscription').click();
  await expect(page.getByText(/Current plan · Active/)).toBeVisible();
  dismissNext = false;
  await button('Cancel subscription').click();
  await expect(page.getByText(/Current plan · Cancelled/)).toBeVisible();
  await visitor.reload();
  await expect(visitor.getByText('Website unavailable')).toBeVisible();
  await page.reload();
  await expect(page.getByText(/Current plan · Cancelled/)).toBeVisible();
  await button('Export data').click();
  for (const filename of ['profile.json', 'catalogue.csv', 'enquiries.csv']) {
    const pending = page.waitForEvent('download');
    await page.getByRole('button', { name: 'Download ' + filename }).click();
    const download = await pending;
    expect(download.suggestedFilename()).toBe(filename);
    expect(await download.failure()).toBeNull();
    const chunks: Buffer[] = [];
    for await (const chunk of await download.createReadStream()) chunks.push(chunk);
    const text = Buffer.concat(chunks).toString('utf8');
    if (filename === 'profile.json') expect(JSON.parse(text).content.slug).toBe(slug);
    if (filename === 'catalogue.csv') expect(text).toContain('PriceINR');
    if (filename === 'enquiries.csv') expect(text).toContain('Is pickup available?');
  }
  await button('Subscription').click();
  await page.getByRole('button', { name: /Preview price/ }).click();
  await button('Confirm re-subscription').click();
  await expect(page.getByText(/Plan saved/)).toBeVisible();
  await visitor.reload();
  await expect(visitor.locator('.store')).toBeVisible();
  await button('Enquiries').click();
  await expect(page.getByText('1 enquiry', { exact: true })).toBeVisible();
  await expect(page.getByText(/Plan saved/)).toHaveCount(0);
  await expect(page.getByText('Is pickup available?')).toBeVisible();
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
  await visitor.locator('.request').click();
  await visitor.getByLabel('Pickup date').fill('2032-01-02');
  await visitor.getByLabel('Quantity').fill('3');
  await visitor.getByLabel('Flavour or dietary needs').fill('Vanilla');
  await visitor.getByLabel('Your name').fill('Pickup visitor');
  await visitor.getByLabel('Phone').fill('9000000001');
  await visitor.getByRole('button', { name: 'Send enquiry →' }).click();
  await expect(visitor.getByText(/Enquiry sent/)).toBeVisible();
  await button('Enquiries').click();
  await expect(page.getByText(/Quantity · 3/)).toBeVisible();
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

test('platform controls with simulated admin responses', async ({ page }) => {
  let status = 'Active';
  await page.route('**/api/v1/auth/me', r => r.fulfill({ json: { email: 'admin@example.com', platformAdmin: true } }));
  await page.route('**/api/v1/auth/csrf', r => r.fulfill({ json: { token: 'mock' } }));
  await page.route('**/api/v1/platform**', r => {
    if (r.request().method() === 'POST') {
      const action = r.request().url().split('/').pop();
      status = action === 'suspend' ? 'Suspended' : action === 'deactivate' ? 'Deactivated' : 'Active';
      return r.fulfill({ status: 204 });
    }
    return r.fulfill({ json: {
      users: 3, total: 1, plans: 1, monthly: 199, usage: [{ name: 'Website', count: 1 }],
      businesses: [{ id: 'demo', name: 'Demo Bakery', slug: 'demo', status }]
    } });
  });
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto('/platform');
  await expect(page.getByText('₹199')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
  if (process.env.FLEXORA_SHOTS) await page.screenshot({ path: process.env.FLEXORA_SHOTS + '/admin.png' });
  page.once('dialog', d => d.dismiss());
  await page.getByRole('button', { name: 'Suspend' }).click();
  expect(status).toBe('Active');
  page.on('dialog', d => d.accept());
  await page.getByRole('button', { name: 'Suspend' }).click();
  await expect(page.getByText('Suspended', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Reactivate' }).click();
  await expect(page.getByText('Active', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Deactivate', exact: true }).click();
  await expect(page.getByText('Deactivated', { exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Deactivate', exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Reactivate' }).click();
  await expect(page.getByText('Active', { exact: true })).toBeVisible();
});
test('mobile account validation and password visibility', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 760 });
  await page.goto('/register');
  await page.getByRole('button', {name: /Create account/}).click();
  await expect(page.getByRole('alert')).toHaveText('Enter your first name.');
  await page.getByLabel('First name').fill('Demo');
  await page.getByRole('button', {name: /Create account/}).click();
  await expect(page.getByRole('alert')).toHaveText('Enter a valid email address.');
  await page.getByRole('button', {name: 'Show password'}).click();
  await expect(page.getByLabel('Password', { exact: true })).toHaveAttribute('type', 'text');
  await page.getByRole('button', {name: 'Hide password'}).click();
  await expect(page.getByLabel('Password', { exact: true })).toHaveAttribute('type', 'password');
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
  await page.goto('/login');
  await expect(page.getByRole('heading', { name: 'Log in to Flexora' })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
});

test('industry gallery offers 360 combinations on mobile', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/');
  await expect(page.locator('.industries')).toHaveCSS('display', 'grid');
  expect(await page.locator('.industries svg').first().evaluate(e => e.clientWidth)).toBeLessThan(80);
  const store = page.locator('.sample .store');
  const options = page.locator('.sample .design-options');
  const categories = ['BAKERY','BRIDAL','RENTAL','TRAVEL','BIKE','FINANCE','ICE','DOCTOR','THERAPY','PHYSIO','JEWEL','OTHER'];
  for (const [i, code] of categories.entries()) {
    await page.locator('.industries button').nth(i).click();
    await page.locator('.sample-bar button').click();
    await expect(store).toHaveAttribute('data-sector', code);
    for (const [j, layout] of ['Classic','Studio','Market'].entries()) {
      await options.first().locator('button').nth(j).click();
      await expect(store).toHaveAttribute('data-layout', layout);
      if (code === 'BAKERY' && j === 0) {
        await expect(store.locator('.bake-logo')).toContainText('maavu');
        await expect(store.locator('.pastry')).toHaveCount(4);
        await expect(store.locator('.pastry').first()).toHaveJSProperty('complete',true);
      }
      if (code === 'BAKERY' && j === 1) {
        await expect(store.locator('.sweet-price')).toHaveText('₹125');
        const search = store.getByLabel('Search bake menu');
        await search.fill('CROISSANT');
        await search.press('Enter');
        await expect(store.locator('.cards article')).toHaveCount(1);
        await expect(store.locator('.cards article')).toContainText('Butter croissant');
        await store.getByRole('button', {name:'Show all'}).click();
        await expect(store.locator('.cards article')).toHaveCount(3);
      }
      if (code === 'BAKERY' && j === 2) {
        const selected = store.locator('.crumb-caption');
        await expect(selected).toContainText('Fudge brownie');
        await store.getByLabel('Previous pastry').click();
        await expect(selected).toContainText('Cheesecake');
        await store.locator('.crumb-rows button').nth(2).click();
        await expect(selected).toContainText('Fruit tart');
        await expect(store.locator('.crumb-film > img')).toHaveAttribute('src', /g_tarts/);
      }
      for (let k = 0; k < 10; k++) {
        await options.last().locator('button').nth(k).click();
        await expect(store).toHaveAttribute('data-theme', String(k));
        if (code === 'BAKERY' && j === 0) {
          const hero = store.locator('.bake-hero');
          await expect.poll(() => hero.evaluate(el => getComputedStyle(el, '::before').backgroundColor === getComputedStyle(el.parentElement!.querySelector('.bake-band')!).backgroundColor)).toBe(true);
        }
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
      }
    }
  }
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.locator('.industries button').first().click();
  await page.locator('.sample-bar button').click();
  await options.first().locator('button').nth(1).click();
  await options.last().locator('button').nth(2).click();
  if (process.env.FLEXORA_SHOTS)
    await page.locator('.sample').screenshot({ path: process.env.FLEXORA_SHOTS + '/gallery.png' });
});

test('homepage preview and live discovery', async ({page}) => {
  await page.goto('/');
  await expect(page.locator('.atlas-grid button')).toHaveCount(12);
  await page.getByRole('button',{name:'Preview Bridal makeup designs'}).click();
  await expect(page.locator('.sample .store')).toHaveAttribute('data-sector','BRIDAL');
  await page.locator('.industries button').first().click();
  const search = page.getByLabel('Find a business',{exact:true});
  const request = page.waitForRequest(r=>r.url().includes('search=nevermatch123'));
  await search.fill('nevermatch123');
  const query = new URL((await request).url());
  expect(query.searchParams.get('category')).toBe('BAKERY');
  await page.getByRole('button',{name:'Clear filters'}).click();
  await expect(search).toHaveValue('');
});

test('bridal artist confirms, records an advance and completes a demo booking', async ({page})=>{
  await page.setViewportSize({width:375,height:812});
  await page.goto('/demo/BRIDAL');
  await page.getByLabel('Available start time').selectOption('0');
  await page.getByPlaceholder('Chennai').fill('Chennai');
  await page.getByPlaceholder('Wedding · 8 am').fill('Wedding 8am');
  await page.getByText('Request booking',{exact:true}).click();
  await page.getByText('Owner dashboard',{exact:true}).click();
  await page.getByText('Confirm booking').click();
  await page.getByLabel('Advance or balance').fill('3000');
  await page.getByText('Record demo receipt').click();
  await expect(page.getByText(/Balance ₹9000/)).toBeVisible();
  expect(await page.evaluate(()=>document.documentElement.scrollWidth)).toBe(375);
  await expect(page.getByTestId('completed-appointments')).toHaveText('0');
  await page.getByText('Complete appointment').click();
  await expect(page.getByTestId('completed-appointments')).toHaveText('1');
  await expect(page.getByText(/Customer update preview.*Completed/)).toBeVisible();
});
