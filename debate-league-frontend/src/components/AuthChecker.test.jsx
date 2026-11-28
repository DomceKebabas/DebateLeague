import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { LoginRoute, ProtectedRoute } from './AuthChecker';
import { useAuth } from '../contexts/AuthContext';

vi.mock('../contexts/AuthContext', () => ({ useAuth: vi.fn() }));

const renderAt = (path) =>
  render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/login" element={<LoginRoute><p>login page</p></LoginRoute>} />
        <Route element={<ProtectedRoute />}>
          <Route path="/groups" element={<p>groups page</p>} />
          <Route path="/join/:code" element={<p>join page</p>} />
        </Route>
      </Routes>
    </MemoryRouter>
  );

describe('route guards', () => {
  beforeEach(() => vi.resetAllMocks());

  it('sends anonymous visitors to /login', () => {
    useAuth.mockReturnValue({ isAuthenticated: false, loading: false });
    renderAt('/groups');
    expect(screen.getByText('login page')).toBeInTheDocument();
  });

  it('shows protected pages to signed-in users', () => {
    useAuth.mockReturnValue({ isAuthenticated: true, loading: false });
    renderAt('/join/ABC123');
    expect(screen.getByText('join page')).toBeInTheDocument();
  });

  it('sends signed-in users away from /login', () => {
    useAuth.mockReturnValue({ isAuthenticated: true, loading: false });
    renderAt('/login');
    expect(screen.getByText('groups page')).toBeInTheDocument();
  });

  it('waits while the session is loading', () => {
    useAuth.mockReturnValue({ isAuthenticated: false, loading: true });
    renderAt('/groups');
    expect(screen.getByText('Loading...')).toBeInTheDocument();
  });
});
