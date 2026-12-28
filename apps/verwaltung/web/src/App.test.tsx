import { cleanup, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { App } from './App';

const fetchMock = vi.fn<typeof fetch>();

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock);
  window.history.replaceState({}, '', '/');
  fetchMock.mockReset();
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

test('zeigt die Anmeldung bei einer nicht angemeldeten Sitzung', async () => {
  fetchMock.mockResolvedValue(new Response(null, { status: 401 }));

  render(<App />);

  expect(await screen.findByText('Sie sind nicht angemeldet.')).toBeTruthy();
  expect(screen.getByRole('link', { name: 'Anmelden' }).getAttribute('href')).toBe('/auth/login');
  expect(fetchMock).toHaveBeenCalledWith(
    '/auth/session',
    expect.objectContaining({ cache: 'no-store' }),
  );
});

test('stellt Abmelden als natives Formular mit Anti-Forgery-Token bereit', async () => {
  fetchMock.mockImplementation(async (input) => {
    if (input === '/auth/session') {
      return new Response(null, { status: 200 });
    }

    if (input === '/auth/antiforgery-token') {
      return new Response(JSON.stringify({ requestToken: 'synthetic-request-token' }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      });
    }

    throw new Error(`Unexpected request: ${String(input)}`);
  });

  render(<App />);

  const button = await screen.findByRole('button', { name: 'Abmelden' });
  const form = button.closest('form');
  expect(form?.method).toBe('post');
  expect(form?.getAttribute('action')).toBe('/auth/logout');
  expect(form?.querySelector('input[name="__RequestVerificationToken"]')?.getAttribute('value'))
    .toBe('synthetic-request-token');
  expect(fetchMock).not.toHaveBeenCalledWith('/auth/logout', expect.anything());
});

test('zeigt einen verständlichen Callback-Fehler ohne Provider-Text', async () => {
  window.history.replaceState({}, '', '/?authError=callback&error_description=private-text');
  fetchMock.mockResolvedValue(new Response(null, { status: 401 }));

  render(<App />);

  expect(await screen.findByRole('alert')).toHaveProperty(
    'textContent',
    'Die Anmeldung konnte nicht abgeschlossen werden. Bitte versuchen Sie es erneut.',
  );
  expect(window.location.search).toBe('');
});

test('weist auf den Ausfall des Anmeldediensts hin', async () => {
  window.history.replaceState({}, '', '/?authError=provider-unavailable');
  fetchMock.mockResolvedValue(new Response(null, { status: 401 }));

  render(<App />);

  expect(await screen.findByRole('alert')).toHaveProperty(
    'textContent',
    'Der Anmeldedienst ist derzeit nicht erreichbar. Bitte versuchen Sie es später erneut.',
  );
});

test('zeigt den Fehlercode für eine nicht verfügbare Sitzungsdatenbank', async () => {
  window.history.replaceState({}, '', '/?authError=session-unavailable');
  fetchMock.mockResolvedValue(new Response(null, { status: 503 }));

  render(<App />);

  expect(await screen.findByRole('alert')).toHaveProperty(
    'textContent',
    'Die Sitzung konnte wegen eines Speicherproblems nicht vollständig beendet werden. Bitte versuchen Sie es erneut.',
  );
});

test('meldet den Ablauf während eines geöffneten Tabs', async () => {
  vi.useFakeTimers();
  let sessionChecks = 0;
  fetchMock.mockImplementation(async (input) => {
    if (input === '/auth/session') {
      sessionChecks += 1;
      return new Response(null, { status: sessionChecks === 1 ? 200 : 401 });
    }

    return new Response(JSON.stringify({ requestToken: 'synthetic-request-token' }), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    });
  });

  render(<App />);
  await vi.waitFor(() => expect(screen.getByText('Sie sind angemeldet.')).toBeTruthy());

  await vi.advanceTimersByTimeAsync(30_000);

  await vi.waitFor(() =>
    expect(screen.getByText('Ihre Sitzung ist abgelaufen. Bitte melden Sie sich erneut an.')).toBeTruthy(),
  );
  expect(screen.queryByRole('button', { name: 'Abmelden' })).toBeNull();
});

test('prüft den Status nach einer pageshow-Rückkehr aus dem Browser-Cache erneut', async () => {
  let sessionChecks = 0;
  fetchMock.mockImplementation(async (input) => {
    if (input === '/auth/session') {
      sessionChecks += 1;
      return new Response(null, { status: sessionChecks === 1 ? 200 : 401 });
    }

    return new Response(JSON.stringify({ requestToken: 'synthetic-request-token' }), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    });
  });

  render(<App />);
  expect(await screen.findByText('Sie sind angemeldet.')).toBeTruthy();
  await screen.findByRole('button', { name: 'Abmelden' });

  const pageshow = new Event('pageshow');
  Object.defineProperty(pageshow, 'persisted', { value: true });
  window.dispatchEvent(pageshow);

  await waitFor(() => {
    expect(screen.queryByRole('button', { name: 'Abmelden' })).toBeNull();
    expect(screen.getByText('Ihre Sitzung ist nicht mehr aktiv. Bitte melden Sie sich erneut an.')).toBeTruthy();
  });
});
