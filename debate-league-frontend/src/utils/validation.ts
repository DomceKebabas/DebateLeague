// These mirror the server's DataAnnotations on UserCreateDto, so mistakes show before a request.
// The server stays the authority: it validates again and answers with a `message`.

export const USERNAME_MIN = 3;
export const USERNAME_MAX = 30;
export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 128;
export const EMAIL_MAX = 254;

/** Returns an error message, or null when the value is acceptable. */
export type Validator = (value: string) => string | null;

export const validateUsername: Validator = (value) => {
  const v = value.trim();
  if (!v) return 'Username is required';
  if (v.length < USERNAME_MIN) return `Username must be at least ${USERNAME_MIN} characters`;
  if (v.length > USERNAME_MAX) return `Username must be at most ${USERNAME_MAX} characters`;
  return null;
};

export const validateEmail: Validator = (value) => {
  const v = value.trim();
  if (!v) return 'Email is required';
  if (v.length > EMAIL_MAX) return `Email must be at most ${EMAIL_MAX} characters`;
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) return 'Enter a valid email address';
  return null;
};

/** Only registration checks the length: an existing account may predate the rule. */
export const validateNewPassword: Validator = (value) => {
  if (!value) return 'Password is required';
  if (value.length < PASSWORD_MIN) return `Password must be at least ${PASSWORD_MIN} characters`;
  if (value.length > PASSWORD_MAX) return `Password must be at most ${PASSWORD_MAX} characters`;
  return null;
};

export const validateRequired =
  (label: string): Validator =>
  (value) =>
    value ? null : `${label} is required`;
