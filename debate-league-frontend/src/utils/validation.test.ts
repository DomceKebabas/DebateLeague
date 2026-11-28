import { describe, it, expect } from 'vitest';
import { validateEmail, validateNewPassword, validateRequired, validateUsername } from './validation';

describe('validateUsername', () => {
  it('requires 3 to 30 characters', () => {
    expect(validateUsername('')).toMatch(/required/);
    expect(validateUsername('ab')).toMatch(/at least 3/);
    expect(validateUsername('abc')).toBeNull();
    expect(validateUsername('a'.repeat(30))).toBeNull();
    expect(validateUsername('a'.repeat(31))).toMatch(/at most 30/);
  });
  it('ignores surrounding spaces', () => {
    expect(validateUsername('  ab  ')).toMatch(/at least 3/);
  });
});

describe('validateNewPassword', () => {
  it('requires 8 to 128 characters', () => {
    expect(validateNewPassword('')).toMatch(/required/);
    expect(validateNewPassword('1234567')).toMatch(/at least 8/);
    expect(validateNewPassword('12345678')).toBeNull();
    expect(validateNewPassword('a'.repeat(129))).toMatch(/at most 128/);
  });
});

describe('validateEmail', () => {
  it('accepts normal addresses and rejects obvious mistakes', () => {
    expect(validateEmail('a@b.co')).toBeNull();
    expect(validateEmail('')).toMatch(/required/);
    expect(validateEmail('not-an-email')).toMatch(/valid/);
    expect(validateEmail('a@b')).toMatch(/valid/);
  });
});

describe('validateRequired', () => {
  it('names the field', () => {
    expect(validateRequired('Password')('')).toBe('Password is required');
    expect(validateRequired('Password')('x')).toBeNull();
  });
});
