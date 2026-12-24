import { render, screen } from '@testing-library/react';
import { expect, test } from 'vitest';
import { App } from './App';

test('zeigt die Verwaltungsstartseite', () => {
  render(<App />);
  expect(screen.getByRole('heading', { name: 'Savary Verwaltung' })).toBeTruthy();
});
