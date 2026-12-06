import { expect, test } from '@playwright/test';

test('Home page loads', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('link', { name: 'Ekenform ana sayfa' })).toBeVisible();
});

test('Product list shows products', async ({ page }) => {
  await page.goto('/products');

  const productLinks = page.locator('a[href^="/product/"]');
  await expect(productLinks).not.toHaveCount(0, { timeout: 15_000 });
  await expect(productLinks.first()).toBeVisible();
});

test('Product detail opens', async ({ page }) => {
  await page.goto('/products');
  await page.locator('a[href^="/product/"]').first().click();

  await expect(page).toHaveURL(/\/product\//);
  await expect(page.locator('h1')).toBeVisible();
});

test('Add to cart updates the cart badge', async ({ page }) => {
  await page.goto('/products');
  await page.locator('a[href^="/product/"]').first().click();
  await page.getByRole('main').getByRole('button', { name: 'Sepete ekle', exact: true }).click();

  await expect(page.getByRole('button', { name: /^Sepet,\s*1$/ })).toBeVisible();
});
