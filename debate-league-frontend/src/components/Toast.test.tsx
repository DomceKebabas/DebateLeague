import { describe, it, expect, vi, afterEach } from 'vitest';
import { act, fireEvent, render, screen } from '@testing-library/react';
import { ToastProvider, useToast } from './Toast';
import ErrorBoundary from './ErrorBoundary';

function Buttons() {
  const toast = useToast();
  return (
    <>
      <button onClick={() => toast.error('Boom')}>fail</button>
      <button onClick={() => toast.success('Saved')}>ok</button>
    </>
  );
}

describe('ToastProvider', () => {
  afterEach(() => vi.useRealTimers());

  it('announces errors as alerts and successes as status', () => {
    render(
      <ToastProvider>
        <Buttons />
      </ToastProvider>
    );
    fireEvent.click(screen.getByText('fail'));
    fireEvent.click(screen.getByText('ok'));
    expect(screen.getByRole('alert')).toHaveTextContent('Boom');
    expect(screen.getByRole('status')).toHaveTextContent('Saved');
  });

  it('can be dismissed and disappears on its own', () => {
    vi.useFakeTimers();
    render(
      <ToastProvider>
        <Buttons />
      </ToastProvider>
    );
    fireEvent.click(screen.getByText('fail'));
    fireEvent.click(screen.getByLabelText('Dismiss notification'));
    expect(screen.queryByText('Boom')).not.toBeInTheDocument();

    fireEvent.click(screen.getByText('ok'));
    act(() => {
      vi.advanceTimersByTime(5100);
    });
    expect(screen.queryByText('Saved')).not.toBeInTheDocument();
  });
});

describe('ErrorBoundary', () => {
  it('replaces a crashed screen with a message', () => {
    const spy = vi.spyOn(console, 'error').mockImplementation(() => {});
    const Crash = () => {
      throw new Error('render failed');
    };
    render(
      <ErrorBoundary>
        <Crash />
      </ErrorBoundary>
    );
    expect(screen.getByRole('alert')).toHaveTextContent('Something went wrong');
    spy.mockRestore();
  });
});
