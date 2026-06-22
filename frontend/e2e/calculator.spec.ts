import { test, expect } from '@playwright/test';
import { CalculatorPage } from './CalculatorPage';

test.describe('Calculations (full stack, real API)', () => {
  test.beforeEach(async ({ page }) => {
    await new CalculatorPage(page).goto();
  });

  // Worked examples, both boundaries (0 and 1), and a case that proves the backend uses
  // `decimal` (0.1 * 0.2 = exactly 0.02, not the 0.020000000000000004 of binary floats).
  const cases = [
    { op: 'combinedWith', a: '0.5', b: '0.5', expected: '0.25' },
    { op: 'combinedWith', a: '0', b: '1', expected: '0' },
    { op: 'combinedWith', a: '1', b: '1', expected: '1' },
    { op: 'combinedWith', a: '0.1', b: '0.2', expected: '0.02' },
    { op: 'either', a: '0.5', b: '0.5', expected: '0.75' },
    { op: 'either', a: '0', b: '0', expected: '0' },
    { op: 'either', a: '1', b: '0', expected: '1' },
    { op: 'either', a: '0.1', b: '0.2', expected: '0.28' },
  ] as const;

  for (const { op, a, b, expected } of cases) {
    test(`${op}: ${a} & ${b} => ${expected}`, async ({ page }) => {
      const calc = new CalculatorPage(page);
      await calc.compute(a, b, op);
      await expect(calc.result).toHaveText(`Result: ${expected}`);
      await expect(calc.error).toHaveCount(0);
    });
  }
});

test.describe('Operation selection', () => {
  test.beforeEach(async ({ page }) => {
    await new CalculatorPage(page).goto();
  });

  test('populates the dropdown from the API and defaults to the first option', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await expect(calc.operation.getByRole('option')).toHaveCount(2);
    await expect(calc.operation).toHaveValue('combinedWith');
  });

  test('recomputes when the operation changes', async ({ page }) => {
    const calc = new CalculatorPage(page);

    await calc.compute('0.5', '0.5', 'either');
    await expect(calc.result).toHaveText('Result: 0.75');

    await calc.operation.selectOption('combinedWith');
    await calc.calculateButton.click();
    await expect(calc.result).toHaveText('Result: 0.25');
  });
});

test.describe('Validation & input guarding', () => {
  test.beforeEach(async ({ page }) => {
    await new CalculatorPage(page).goto();
  });

  test('blocks values greater than 1 while typing', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityA.fill('');

    // A single digit that exceeds 1 is rejected outright.
    await calc.probabilityA.pressSequentially('2');
    await expect(calc.fieldWarning('a')).toContainText(/between 0 and 1/i);
    await expect(calc.probabilityA).toHaveValue('');

    // Extending a valid value past 1 is also rejected, keeping the last valid value.
    await calc.probabilityA.pressSequentially('1');
    await calc.probabilityA.pressSequentially('5');
    await expect(calc.probabilityA).toHaveValue('1');
    await expect(calc.fieldWarning('a')).toContainText(/between 0 and 1/i);
  });

  test('requires both fields', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityA.fill('');
    await calc.probabilityB.fill('0.5');
    await calc.calculateButton.click();

    await expect(calc.error).toContainText(/required/i);
    await expect(calc.result).toHaveCount(0);
  });

  test('blocks the minus key, warns, and clears the warning on a valid key', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityA.fill('');

    await calc.probabilityA.press('-');
    await expect(calc.fieldWarning('a')).toContainText(/negative/i);
    await expect(calc.probabilityA).toHaveValue('');

    // '0' is a valid in-range digit, so it's accepted and clears the warning.
    await calc.probabilityA.press('0');
    await expect(calc.probabilityA).toHaveValue('0');
    await expect(calc.fieldWarning('a')).toHaveCount(0);
  });

  test('blocks letters with a warning', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityB.fill('');
    await calc.probabilityB.press('a');

    await expect(calc.fieldWarning('b')).toContainText(/digits/i);
    await expect(calc.probabilityB).toHaveValue('');
  });

  test('blocks a second decimal point', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityA.fill('0.5');
    await calc.probabilityA.press('.');

    await expect(calc.fieldWarning('a')).toContainText(/one decimal point/i);
    await expect(calc.probabilityA).toHaveValue('0.5');
  });

  test('blocks pasting an invalid value', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.probabilityA.fill('');
    await page.locator('#a').evaluate((el: HTMLInputElement) => {
      const data = new DataTransfer();
      data.setData('text', '-5abc');
      el.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
    });

    await expect(calc.fieldWarning('a')).toBeVisible();
    await expect(calc.probabilityA).toHaveValue('');
  });

  test('clears a previous error after a corrected, successful calculation', async ({ page }) => {
    const calc = new CalculatorPage(page);

    // Trigger a reachable submit-time error: an empty field.
    await calc.probabilityA.fill('');
    await calc.probabilityB.fill('0.5');
    await calc.calculateButton.click();
    await expect(calc.error).toBeVisible();

    await calc.compute('0.5', '0.5', 'combinedWith');
    await expect(calc.result).toHaveText('Result: 0.25');
    await expect(calc.error).toHaveCount(0);
  });
});

test.describe('Clear button', () => {
  test.beforeEach(async ({ page }) => {
    await new CalculatorPage(page).goto();
  });

  test('clears its own input and the result, leaving the other input intact', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.compute('0.5', '0.5', 'combinedWith');
    await expect(calc.result).toHaveText('Result: 0.25');

    await calc.clearButton('a').click();

    await expect(calc.probabilityA).toHaveValue('');
    await expect(calc.probabilityB).toHaveValue('0.5');
    await expect(calc.result).toHaveCount(0);
  });

  test('is hidden when the input is empty', async ({ page }) => {
    const calc = new CalculatorPage(page);

    await calc.clearButton('a').click();
    await expect(calc.clearButton('a')).toHaveCount(0);
  });
});

test.describe('Server error surfacing', () => {
  test('shows a field error from the response envelope when the API rejects the request', async ({ page }) => {
    const calc = new CalculatorPage(page);
    await calc.goto();

    // Inputs are valid client-side, so the request is actually sent; intercept it to return
    // the uniform error envelope and assert the UI surfaces error.fields.
    await page.route('**/api/v1/calculations', (route) =>
      route.fulfill({
        status: 400,
        contentType: 'application/json',
        body: JSON.stringify({
          success: false,
          data: null,
          error: { message: 'Rejected', fields: { A: ['Server says A is invalid.'] } },
        }),
      }),
    );

    await calc.compute('0.5', '0.5', 'either');

    await expect(calc.error).toContainText(/server says a is invalid/i);
    await expect(calc.result).toHaveCount(0);
  });
});

test.describe('Backend connectivity', () => {
  test('shows the red banner and disables controls with a tooltip when unreachable', async ({ page }) => {
    await page.route('**/api/v1/operations', (route) => route.abort());

    const calc = new CalculatorPage(page);
    await page.goto('/');

    await expect(calc.connectionBanner).toBeVisible();
    await expect(calc.operation).toBeDisabled();
    await expect(calc.calculateButton).toBeDisabled();
    await expect(calc.calculateButton).toHaveAttribute('title', 'Backend server is unreachable');
  });

  test('recovers automatically when the backend comes back', async ({ page }) => {
    let blocked = true;
    await page.route('**/api/v1/operations', (route) =>
      blocked ? route.abort() : route.continue(),
    );

    const calc = new CalculatorPage(page);
    await page.goto('/');
    await expect(calc.connectionBanner).toBeVisible();

    // Stop blocking; the next poll (≤5s) should restore connectivity on its own.
    blocked = false;
    await expect(calc.connectionBanner).toHaveCount(0, { timeout: 8000 });
    await expect(calc.operation).toBeEnabled();
    await expect(page.getByRole('option', { name: 'Either' })).toBeAttached();
  });
});
