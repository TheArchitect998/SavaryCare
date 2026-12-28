import { useEffect, useRef, useState } from 'react';

type SessionState = 'checking' | 'authenticated' | 'unauthenticated' | 'unavailable';

const sessionPollIntervalMs = 30_000;

function messageForAuthError(code: string | null): string | null {
  switch (code) {
    case 'callback':
      return 'Die Anmeldung konnte nicht abgeschlossen werden. Bitte versuchen Sie es erneut.';
    case 'provider-unavailable':
      return 'Der Anmeldedienst ist derzeit nicht erreichbar. Bitte versuchen Sie es später erneut.';
    case 'session-unavailable':
      return 'Die Sitzung konnte wegen eines Speicherproblems nicht vollständig beendet werden. Bitte versuchen Sie es erneut.';
    default:
      return null;
  }
}

export function App() {
  const [sessionState, setSessionState] = useState<SessionState>('checking');
  const [message, setMessage] = useState<string | null>(null);
  const [antiforgeryToken, setAntiforgeryToken] = useState<string | null>(null);
  const hadAuthenticatedSession = useRef(false);
  const tokenRequestInProgress = useRef(false);
  const tokenRef = useRef<string | null>(null);

  useEffect(() => {
    let active = true;
    const url = new URL(window.location.href);
    const authError = url.searchParams.get('authError');
    const authErrorMessage = messageForAuthError(authError);
    if (authError !== null) {
      url.search = '';
      window.history.replaceState(window.history.state, '', url);
    }
    if (authErrorMessage) {
      setMessage(authErrorMessage);
    }

    const requestAntiforgeryToken = async () => {
      if (tokenRef.current || tokenRequestInProgress.current) {
        return;
      }

      tokenRequestInProgress.current = true;
      try {
        const response = await fetch('/auth/antiforgery-token', {
          cache: 'no-store',
          credentials: 'same-origin',
        });
        if (!response.ok) {
          throw new Error('Anti-forgery token could not be retrieved.');
        }

        const body: { requestToken?: unknown } = await response.json();
        if (typeof body.requestToken !== 'string' || body.requestToken.length === 0) {
          throw new Error('Anti-forgery token response was invalid.');
        }

        tokenRef.current = body.requestToken;
        if (active) {
          setAntiforgeryToken(body.requestToken);
          setMessage(null);
        }
      } catch {
        if (active) {
          setMessage('Die Abmeldung kann gerade nicht sicher vorbereitet werden. Bitte versuchen Sie es erneut.');
        }
      } finally {
        tokenRequestInProgress.current = false;
      }
    };

    const checkSession = async (isResumeCheck = false) => {
      if (isResumeCheck) {
        setSessionState('checking');
      }

      try {
        const response = await fetch('/auth/session', {
          cache: 'no-store',
          credentials: 'same-origin',
        });
        if (!active) {
          return;
        }

        if (response.status === 401) {
          tokenRef.current = null;
          setAntiforgeryToken(null);
          setSessionState('unauthenticated');
          if (hadAuthenticatedSession.current) {
            setMessage(
              isResumeCheck
                ? 'Ihre Sitzung ist nicht mehr aktiv. Bitte melden Sie sich erneut an.'
                : 'Ihre Sitzung ist abgelaufen. Bitte melden Sie sich erneut an.',
            );
          }
          return;
        }

        if (!response.ok) {
          throw new Error('Session status could not be retrieved.');
        }

        hadAuthenticatedSession.current = true;
        setSessionState('authenticated');
        setMessage(null);
        void requestAntiforgeryToken();
      } catch {
        if (active) {
          setSessionState('unavailable');
          setMessage(
            authErrorMessage
              ?? 'Der Anmeldestatus kann gerade nicht geprüft werden. Bitte versuchen Sie es später erneut.',
          );
        }
      }
    };

    const onPageShow = (event: PageTransitionEvent) => {
      if (event.persisted) {
        void checkSession(true);
      }
    };
    const onVisibilityChange = () => {
      if (document.visibilityState === 'visible') {
        void checkSession(true);
      }
    };

    const poll = window.setInterval(() => void checkSession(), sessionPollIntervalMs);
    window.addEventListener('pageshow', onPageShow);
    document.addEventListener('visibilitychange', onVisibilityChange);
    void checkSession();

    return () => {
      active = false;
      window.clearInterval(poll);
      window.removeEventListener('pageshow', onPageShow);
      document.removeEventListener('visibilitychange', onVisibilityChange);
    };
  }, []);

  return (
    <main className="login-page">
      <section className="login-card" aria-labelledby="page-title">
        <p className="brand-label">Savary Care</p>
        <h1 id="page-title">Savary Verwaltung</h1>
        <p className="intro">Sicherer Zugang zur Verwaltungsanwendung</p>

        {message ? (
          <p className="notice" role="alert">
            {message}
          </p>
        ) : (
          <p className="status" role="status" aria-live="polite">
            {sessionState === 'checking' && 'Anmeldestatus wird geprüft …'}
            {sessionState === 'authenticated' && 'Sie sind angemeldet.'}
            {sessionState === 'unauthenticated' && 'Sie sind nicht angemeldet.'}
            {sessionState === 'unavailable' && 'Anmeldestatus nicht verfügbar.'}
          </p>
        )}

        {sessionState === 'unauthenticated' && (
          <a className="action-button" href="/auth/login">
            Anmelden
          </a>
        )}

        {sessionState === 'authenticated' && (
          <form method="post" action="/auth/logout">
            <input
              type="hidden"
              name="__RequestVerificationToken"
              value={antiforgeryToken ?? ''}
            />
            <button className="action-button" type="submit" disabled={!antiforgeryToken}>
              Abmelden
            </button>
          </form>
        )}
      </section>
    </main>
  );
}
