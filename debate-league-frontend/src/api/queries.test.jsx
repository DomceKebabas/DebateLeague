import { describe, it, expect, vi, beforeEach } from 'vitest';
import { renderHook, waitFor, act } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import api from '../services/api';
import { errorMessage, keys, useAcceptInvitation, useGroups } from './queries';

vi.mock('../services/api', () => ({ default: { get: vi.fn(), post: vi.fn() } }));

const wrapper = (client) => ({ children }) => (
  <QueryClientProvider client={client}>{children}</QueryClientProvider>
);
const newClient = () => new QueryClient({ defaultOptions: { queries: { retry: false } } });

describe('errorMessage', () => {
  it('prefers the server message', () => {
    expect(errorMessage({ response: { data: { message: 'Nope' } } }, 'fallback')).toBe('Nope');
  });
  it('falls back when there is none', () => {
    expect(errorMessage(new Error('x'), 'fallback')).toBe('fallback');
  });
});

describe('queries', () => {
  beforeEach(() => vi.resetAllMocks());

  it('loads groups', async () => {
    api.get.mockResolvedValue({ data: [{ id: 1, name: 'Chess club' }] });
    const { result } = renderHook(() => useGroups(), { wrapper: wrapper(newClient()) });
    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(api.get).toHaveBeenCalledWith('/Group');
    expect(result.current.data).toEqual([{ id: 1, name: 'Chess club' }]);
  });

  it('accepting an invitation refreshes groups and invitations', async () => {
    api.post.mockResolvedValue({ data: {} });
    const client = newClient();
    const invalidate = vi.spyOn(client, 'invalidateQueries');
    const { result } = renderHook(() => useAcceptInvitation(), { wrapper: wrapper(client) });
    await act(() => result.current.mutateAsync('ABC 1'));
    expect(api.post).toHaveBeenCalledWith('/Invitation/ABC%201/accept');
    expect(invalidate).toHaveBeenCalledWith({ queryKey: keys.groups });
    expect(invalidate).toHaveBeenCalledWith({ queryKey: keys.myInvitations });
  });
});
