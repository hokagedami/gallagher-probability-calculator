import { useState } from 'react';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ProbabilityInput } from './ProbabilityInput';

function setup(initial = '') {
  const onChange = vi.fn();
  const onClear = vi.fn();
  render(
    <ProbabilityInput
      id="a"
      label="Probability A"
      value={initial}
      onChange={onChange}
      onClear={onClear}
    />,
  );
  return { onChange, onClear, input: screen.getByLabelText('Probability A') };
}

describe('ProbabilityInput', () => {
  it('blocks the minus sign and warns about negatives', async () => {
    const { onChange, input } = setup();

    await userEvent.type(input, '-');

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent(/negative/i);
  });

  it('blocks letters and warns', async () => {
    const { onChange, input } = setup();

    await userEvent.type(input, 'a');

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent(/digits/i);
  });

  it('blocks a second decimal point', async () => {
    const { onChange } = setup('0.5');

    await userEvent.type(screen.getByLabelText('Probability A'), '.');

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent(/one decimal point/i);
  });

  it('allows typing a valid decimal in [0, 1]', async () => {
    // Stateful wrapper so the value persists across keystrokes, as in real usage.
    function Harness() {
      const [value, setValue] = useState('');
      return (
        <ProbabilityInput
          id="a"
          label="Probability A"
          value={value}
          onChange={setValue}
          onClear={() => setValue('')}
        />
      );
    }
    render(<Harness />);
    const input = screen.getByLabelText('Probability A');

    await userEvent.type(input, '0.5');

    expect(input).toHaveValue('0.5');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('blocks a digit that would push the value above 1', async () => {
    const { onChange, input } = setup('');

    await userEvent.type(input, '2');

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent(/between 0 and 1/i);
  });

  it('blocks extending a valid value past 1', async () => {
    const { onChange, input } = setup('1');

    await userEvent.type(input, '5'); // would become "15"

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent(/between 0 and 1/i);
  });

  it('hides the clear button when empty and shows it when there is a value', () => {
    const { rerender } = render(
      <ProbabilityInput id="a" label="Probability A" value="" onChange={vi.fn()} onClear={vi.fn()} />,
    );
    expect(screen.queryByRole('button', { name: 'Clear Probability A' })).not.toBeInTheDocument();

    rerender(
      <ProbabilityInput id="a" label="Probability A" value="0.5" onChange={vi.fn()} onClear={vi.fn()} />,
    );
    expect(screen.getByRole('button', { name: 'Clear Probability A' })).toBeInTheDocument();
  });

  it('calls onClear when the clear button is clicked', async () => {
    const { onClear } = setup('0.5');

    await userEvent.click(screen.getByRole('button', { name: 'Clear Probability A' }));

    expect(onClear).toHaveBeenCalledTimes(1);
  });
});
