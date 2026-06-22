import { type Page, type Locator, expect } from '@playwright/test';

/**
 * Page object for the calculator, so the specs read as intent rather than selectors.
 */
export class CalculatorPage {
  constructor(private readonly page: Page) {}

  get probabilityA(): Locator {
    // exact: true so this doesn't also match the "Clear Probability A" button.
    return this.page.getByLabel('Probability A', { exact: true });
  }

  get probabilityB(): Locator {
    return this.page.getByLabel('Probability B', { exact: true });
  }

  get operation(): Locator {
    return this.page.getByLabel('Operation');
  }

  get calculateButton(): Locator {
    return this.page.getByRole('button', { name: 'Calculate' });
  }

  /** The result line (`<p class="result">`). */
  get result(): Locator {
    return this.page.locator('.result');
  }

  /** The submit-level error line (`<p class="error">`). */
  get error(): Locator {
    return this.page.locator('p.error');
  }

  /** The connection banner shown when the backend is unreachable. */
  get connectionBanner(): Locator {
    return this.page.getByText(/unreachable/i);
  }

  /** The inline warning tooltip for a field ('a' or 'b'). */
  fieldWarning(field: 'a' | 'b'): Locator {
    return this.page.locator(`#${field}-warning`);
  }

  /** The clear (×) button for a field ('a' or 'b'). */
  clearButton(field: 'a' | 'b'): Locator {
    const label = field === 'a' ? 'Probability A' : 'Probability B';
    return this.page.getByRole('button', { name: `Clear ${label}` });
  }

  /** Navigate and wait until operations have loaded from the live API (i.e. online). */
  async goto(): Promise<void> {
    await this.page.goto('/');
    await expect(this.page.getByRole('heading', { name: 'Probability Calculator' })).toBeVisible();
    await expect(this.page.getByRole('option', { name: 'Either' })).toBeAttached();
  }

  /** Fill both inputs, choose an operation, and submit. */
  async compute(a: string, b: string, op: 'combinedWith' | 'either'): Promise<void> {
    await this.probabilityA.fill(a);
    await this.probabilityB.fill(b);
    await this.operation.selectOption(op);
    await this.calculateButton.click();
  }
}
