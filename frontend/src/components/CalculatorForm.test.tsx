import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CalculatorForm } from './CalculatorForm';
import * as api from '../api/calculatorApi';

vi.mock('../api/calculatorApi', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/calculatorApi')>();
  return { ...actual, calculate: vi.fn() };
});

const calculate = vi.mocked(api.calculate);

const OPERATIONS = [
  { key: 'combinedWith', displayName: 'Combined with' },
  { key: 'either', displayName: 'Either' },
];

afterEach(() => vi.clearAllMocks());

describe('CalculatorForm', () => {
  it('submits and displays the calculated result', async () => {
    calculate.mockResolvedValue({ operation: 'either', a: 0.5, b: 0.5, result: 0.75 });
    const user = userEvent.setup();
    render(<CalculatorForm operations={OPERATIONS} online unreachable={false} />);

    await user.selectOptions(screen.getByLabelText('Operation'), 'either');
    await user.click(screen.getByRole('button', { name: /calculate/i }));

    await waitFor(() => expect(screen.getByText(/result:/i)).toHaveTextContent('0.75'));
    expect(calculate).toHaveBeenCalledWith({ operation: 'either', a: 0.5, b: 0.5 });
  });

  it('clears the input and the result when the clear button is clicked', async () => {
    calculate.mockResolvedValue({ operation: 'either', a: 0.5, b: 0.5, result: 0.75 });
    const user = userEvent.setup();
    render(<CalculatorForm operations={OPERATIONS} online unreachable={false} />);

    await user.selectOptions(screen.getByLabelText('Operation'), 'either');
    await user.click(screen.getByRole('button', { name: /calculate/i }));
    await waitFor(() => expect(screen.getByText(/result:/i)).toHaveTextContent('0.75'));

    await user.click(screen.getByRole('button', { name: 'Clear Probability A' }));

    expect(screen.getByLabelText('Probability A')).toHaveValue('');
    expect(screen.queryByText(/result:/i)).not.toBeInTheDocument();
  });

  it('shows a validation error and does not call the API when a field is empty', async () => {
    const user = userEvent.setup();
    render(<CalculatorForm operations={OPERATIONS} online unreachable={false} />);

    await user.clear(screen.getByLabelText('Probability A'));
    await user.click(screen.getByRole('button', { name: /calculate/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/required/i);
    expect(calculate).not.toHaveBeenCalled();
  });

  it('disables the operation selector and Calculate button with a tooltip when unreachable', () => {
    render(<CalculatorForm operations={OPERATIONS} online={false} unreachable />);

    const select = screen.getByLabelText('Operation');
    const button = screen.getByRole('button', { name: /calculate/i });

    expect(select).toBeDisabled();
    expect(button).toBeDisabled();
    expect(select).toHaveAttribute('title', 'Backend server is unreachable');
    expect(button).toHaveAttribute('title', 'Backend server is unreachable');
  });

  it('clears the tooltip and enables controls when online', () => {
    render(<CalculatorForm operations={OPERATIONS} online unreachable={false} />);

    const select = screen.getByLabelText('Operation');
    const button = screen.getByRole('button', { name: /calculate/i });

    expect(select).toBeEnabled();
    expect(button).toBeEnabled();
    expect(select).not.toHaveAttribute('title');
    expect(button).not.toHaveAttribute('title');
  });
});
