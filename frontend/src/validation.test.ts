import { describe, expect, it } from 'vitest';
import { validateProbability } from './validation';

describe('validateProbability', () => {
  it.each([['0'], ['1'], ['0.5'], [' 0.25 ']])(
    'accepts in-range value %s',
    (input) => {
      expect(validateProbability(input, 'Probability A')).toBeNull();
    },
  );

  it.each([['-0.1'], ['1.1'], ['2'], ['-1']])(
    'rejects out-of-range value %s',
    (input) => {
      expect(validateProbability(input, 'Probability A')).toMatch(/between/);
    },
  );

  it('rejects an empty value', () => {
    expect(validateProbability('', 'Probability A')).toMatch(/required/);
  });

  it('rejects a non-numeric value', () => {
    expect(validateProbability('abc', 'Probability A')).toMatch(/number/);
  });
});
