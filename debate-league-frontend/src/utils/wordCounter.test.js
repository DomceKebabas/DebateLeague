import { describe, it, expect } from 'vitest';
import { countWords, validateWordLimit } from './wordCounter';

describe('countWords', () => {
  it('counts words and ignores extra whitespace', () => {
    expect(countWords('  hello   big world ')).toBe(3);
  });
  it('returns 0 for empty input', () => {
    expect(countWords('')).toBe(0);
    expect(countWords('   ')).toBe(0);
  });
});

describe('validateWordLimit', () => {
  it('rejects text over the personal limit', () => {
    expect(validateWordLimit('a b c', 2, 0, 10).isValid).toBe(false);
  });
  it('rejects text over the remaining team budget', () => {
    expect(validateWordLimit('a b c', 5, 8, 10).isValid).toBe(false);
  });
  it('accepts text within both limits', () => {
    expect(validateWordLimit('a b c', 5, 0, 10).isValid).toBe(true);
  });
});
