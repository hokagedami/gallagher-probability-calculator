import { render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import App from './App';
import * as api from './api/calculatorApi';

vi.mock('./api/calculatorApi', async (importOriginal) => {
  const actual = await importOriginal<typeof import('./api/calculatorApi')>();
  return { ...actual, getOperations: vi.fn(), calculate: vi.fn() };
});

const getOperations = vi.mocked(api.getOperations);

afterEach(() => vi.clearAllMocks());

describe('App backend connectivity', () => {
  it('shows no banner and enables controls when the backend is reachable', async () => {
    getOperations.mockResolvedValue([
      { key: 'combinedWith', displayName: 'Combined with' },
      { key: 'either', displayName: 'Either' },
    ]);

    render(<App />);

    await waitFor(() => expect(screen.getByRole('button', { name: /calculate/i })).toBeEnabled());
    expect(screen.queryByText(/unreachable/i)).not.toBeInTheDocument();
    expect(screen.getByLabelText('Operation')).not.toHaveAttribute('title');
  });

  it('shows the red banner and disables controls with a tooltip when the backend is unreachable', async () => {
    getOperations.mockRejectedValue(new Error('network down'));

    render(<App />);

    const banner = await screen.findByRole('alert');
    expect(banner).toHaveTextContent(/unreachable/i);
    expect(banner).toHaveClass('connection-banner');

    const select = screen.getByLabelText('Operation');
    const button = screen.getByRole('button', { name: /calculate/i });
    expect(select).toBeDisabled();
    expect(button).toBeDisabled();
    expect(select).toHaveAttribute('title', 'Backend server is unreachable');
  });
});
