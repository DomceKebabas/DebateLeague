import { describe, it, expect, vi, beforeEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import LoginScreen from './LoginScreen';
import { useAuth } from '../contexts/AuthContext';

vi.mock('../contexts/AuthContext', () => ({ useAuth: vi.fn() }));

const login = vi.fn();
const register = vi.fn();

const fill = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } });

describe('LoginScreen', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(useAuth).mockReturnValue({ login, register } as unknown as ReturnType<typeof useAuth>);
  });

  it('asks for email and password before signing in', async () => {
    render(<LoginScreen />);
    fireEvent.click(screen.getByRole('button', { name: 'Login' }));
    expect(await screen.findByText('Email is required')).toBeInTheDocument();
    expect(screen.getByText('Password is required')).toBeInTheDocument();
    expect(login).not.toHaveBeenCalled();
  });

  it('shows the registration rules before sending anything', async () => {
    render(<LoginScreen />);
    fireEvent.click(screen.getByRole('button', { name: /Register/ }));
    fill('Username', 'ab');
    fill('Email', 'a@b.co');
    fill('Password', 'short');
    fireEvent.click(screen.getByRole('button', { name: 'Register' }));

    expect(await screen.findByText(/Username must be at least 3/)).toBeInTheDocument();
    expect(screen.getByText(/Password must be at least 8/)).toBeInTheDocument();
    expect(screen.getByLabelText('Password')).toHaveAttribute('aria-invalid', 'true');
    expect(register).not.toHaveBeenCalled();
  });

  it('registers once the input is valid', async () => {
    register.mockResolvedValue({ success: true });
    render(<LoginScreen />);
    fireEvent.click(screen.getByRole('button', { name: /Register/ }));
    fill('Username', ' newuser ');
    fill('Email', 'a@b.co');
    fill('Password', 'long-enough-1');
    fireEvent.click(screen.getByRole('button', { name: 'Register' }));

    await waitFor(() => expect(register).toHaveBeenCalledWith('newuser', 'a@b.co', 'long-enough-1'));
  });

  it('shows the server message when sign-in fails', async () => {
    login.mockResolvedValue({ success: false, error: 'Invalid email or password' });
    render(<LoginScreen />);
    fill('Email', 'a@b.co');
    fill('Password', 'whatever');
    fireEvent.click(screen.getByRole('button', { name: 'Login' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password');
  });

  it('does not apply the new-password length rule to existing accounts', async () => {
    login.mockResolvedValue({ success: true });
    render(<LoginScreen />);
    fill('Email', 'a@b.co');
    fill('Password', 'old');
    fireEvent.click(screen.getByRole('button', { name: 'Login' }));

    await waitFor(() => expect(login).toHaveBeenCalledWith('a@b.co', 'old'));
  });
});
