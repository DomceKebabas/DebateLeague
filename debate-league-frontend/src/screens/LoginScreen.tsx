import { useState } from 'react';
import type { FormEvent } from 'react';
import { useAuth } from '../contexts/AuthContext';
import {
  PASSWORD_MAX,
  USERNAME_MAX,
  validateEmail,
  validateNewPassword,
  validateRequired,
  validateUsername,
} from '../utils/validation';

type Field = 'username' | 'email' | 'password';
type FieldErrors = Partial<Record<Field, string>>;

const INPUT_CLASS =
  'w-full px-4 py-2 border rounded-lg focus:ring-2 focus:ring-blue-500 focus:border-transparent';

interface FieldProps {
  id: Field;
  label: string;
  type: string;
  value: string;
  autoComplete: string;
  error?: string;
  maxLength?: number;
  onChange: (value: string) => void;
}

function TextField({ id, label, type, value, autoComplete, error, maxLength, onChange }: FieldProps) {
  const errorId = `${id}-error`;
  return (
    <div>
      <label htmlFor={id} className="block text-sm font-medium text-gray-700 mb-1">
        {label}
      </label>
      <input
        id={id}
        type={type}
        value={value}
        autoComplete={autoComplete}
        maxLength={maxLength}
        onChange={(e) => onChange(e.target.value)}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        className={`${INPUT_CLASS} ${error ? 'border-red-500' : 'border-gray-300'}`}
      />
      {error && (
        <p id={errorId} className="mt-1 text-sm text-red-600">
          {error}
        </p>
      )}
    </div>
  );
}

export default function LoginScreen() {
  const [isLogin, setIsLogin] = useState(true);
  const [username, setUsername] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const { login, register } = useAuth();

  const validate = (): FieldErrors => {
    const errors: FieldErrors = {};
    const emailError = validateEmail(email);
    if (emailError) errors.email = emailError;
    // An existing account may predate the length rule, so sign-in only needs a value.
    const passwordError = isLogin ? validateRequired('Password')(password) : validateNewPassword(password);
    if (passwordError) errors.password = passwordError;
    if (!isLogin) {
      const usernameError = validateUsername(username);
      if (usernameError) errors.username = usernameError;
    }
    return errors;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');

    const errors = validate();
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setLoading(true);
    try {
      const result = isLogin
        ? await login(email.trim(), password)
        : await register(username.trim(), email.trim(), password);

      // On success the router redirects (LoginRoute); only failures are shown here.
      if (!result.success) setError(result.error);
    } catch {
      setError('An unexpected error occurred');
    } finally {
      setLoading(false);
    }
  };

  const switchMode = () => {
    setIsLogin(!isLogin);
    setError('');
    setFieldErrors({});
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-blue-500 to-purple-600 flex items-center justify-center p-4">
      <div className="bg-white rounded-lg shadow-2xl p-8 w-full max-w-md">
        <div className="text-center mb-8">
          <h1 className="text-4xl font-bold text-gray-800 mb-2">Debate League</h1>
          <p className="text-gray-600">{isLogin ? 'Welcome back!' : 'Join the debate'}</p>
        </div>

        <form onSubmit={handleSubmit} noValidate className="space-y-4">
          {!isLogin && (
            <TextField
              id="username"
              label="Username"
              type="text"
              value={username}
              autoComplete="username"
              maxLength={USERNAME_MAX}
              error={fieldErrors.username}
              onChange={setUsername}
            />
          )}
          <TextField
            id="email"
            label="Email"
            type="email"
            value={email}
            autoComplete="email"
            error={fieldErrors.email}
            onChange={setEmail}
          />
          <TextField
            id="password"
            label="Password"
            type="password"
            value={password}
            autoComplete={isLogin ? 'current-password' : 'new-password'}
            maxLength={PASSWORD_MAX}
            error={fieldErrors.password}
            onChange={setPassword}
          />

          {error && (
            <div role="alert" className="bg-red-50 text-red-600 px-4 py-3 rounded-lg text-sm">
              {error}
            </div>
          )}

          <button
            type="submit"
            disabled={loading}
            className="w-full bg-blue-500 text-white py-2 px-4 rounded-lg hover:bg-blue-600 transition disabled:bg-gray-400 disabled:cursor-not-allowed font-medium"
          >
            {loading ? 'Processing...' : isLogin ? 'Login' : 'Register'}
          </button>
        </form>

        <div className="mt-6 text-center">
          <button
            type="button"
            onClick={switchMode}
            className="text-blue-500 hover:text-blue-600 text-sm font-medium"
          >
            {isLogin ? "Don't have an account? Register" : 'Already have an account? Login'}
          </button>
        </div>
      </div>
    </div>
  );
}
