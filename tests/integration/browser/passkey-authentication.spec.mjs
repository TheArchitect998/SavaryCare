import { test } from '@playwright/test';

const appUrl = process.env.PASSKEY_E2E_APP_URL;
const pocketIdUrl = process.env.PASSKEY_E2E_POCKET_ID_URL;
const setupToken = process.env.PASSKEY_E2E_SETUP_TOKEN;
const userId = process.env.PASSKEY_E2E_USER_ID;
const apiKey = process.env.POCKET_ID_STATIC_API_KEY;

function requireEnvironment() {
  if (!appUrl || !pocketIdUrl || !setupToken || !userId || !apiKey) {
    throw new Error('Die Laufzeit-Testfixture für den Passkey-Browsertest fehlt.');
  }
}

async function getPasskeys() {
  let response;
  try {
    response = await fetch(
      `${pocketIdUrl}/api/admin/users/${encodeURIComponent(userId)}/webauthn-credentials`,
      { headers: { 'X-API-Key': apiKey } },
    );
  } catch {
    throw new Error('Pocket ID ist für die Passkey-Prüfung nicht erreichbar.');
  }
  if (!response.ok) {
    throw new Error(`Pocket ID antwortete bei der Passkey-Prüfung mit HTTP ${response.status}.`);
  }
  const credentials = await response.json();
  if (!Array.isArray(credentials)) {
    throw new Error('Pocket ID lieferte eine ungültige Passkey-Liste.');
  }
  return credentials;
}

async function waitForPasskeyCount(expectedCount) {
  const deadline = Date.now() + 15_000;
  while (Date.now() < deadline) {
    if ((await getPasskeys()).length === expectedCount) return;
    await new Promise((resolveWait) => setTimeout(resolveWait, 250));
  }
  throw new Error('Pocket ID hat den erwarteten Passkey-Status nicht erreicht.');
}

async function attachAuthenticator(context) {
  const page = await context.newPage();
  const cdp = await context.newCDPSession(page);
  await cdp.send('WebAuthn.enable');
  const result = await cdp.send('WebAuthn.addVirtualAuthenticator', {
    options: {
      protocol: 'ctap2',
      transport: 'internal',
      hasResidentKey: true,
      hasUserVerification: true,
      isUserVerified: true,
      automaticPresenceSimulation: true,
    },
  });
  return { page, cdp, authenticatorId: result.authenticatorId };
}

async function exchangeSetupToken(context) {
  let response;
  try {
    response = await context.request.post(`${pocketIdUrl}/api/one-time-access-token?remember=false`, {
      data: { token: setupToken },
    });
  } catch {
    throw new Error('Das kurzlebige Test-Setup-Token konnte nicht eingelöst werden.');
  }
  if (!response.ok()) {
    throw new Error(`Pocket ID lehnte das Test-Setup-Token mit HTTP ${response.status()} ab.`);
  }
}

async function waitForSession(context, expectedStatus) {
  let response;
  try {
    response = await context.request.get(`${appUrl}/auth/session`);
  } catch {
    throw new Error('Der Verwaltungs-Sitzungsstatus konnte nicht geprüft werden.');
  }
  if (response.status() !== expectedStatus) {
    throw new Error(`Unerwarteter Verwaltungs-Sitzungsstatus: HTTP ${response.status()}.`);
  }
}

async function submitProviderPasskey(page) {
  await page.waitForURL((url) => url.origin === new URL(pocketIdUrl).origin);
  await page.getByRole('button', { name: 'Sign in with passkey' }).click();
}

test('Passkey-Anmeldung, Abmeldung und erneute Passkey-Abfrage', async ({ browser }) => {
  requireEnvironment();

  const emptyContext = await browser.newContext();
  try {
    const { page, cdp, authenticatorId } = await attachAuthenticator(emptyContext);
    await page.goto(`${appUrl}/auth/login`, { waitUntil: 'domcontentloaded' });
    await submitProviderPasskey(page);
    await page.waitForTimeout(1000);
    await waitForSession(emptyContext, 401);
    await waitForPasskeyCount(0);
    const emptyCredentials = await cdp.send('WebAuthn.getCredentials', { authenticatorId });
    if (emptyCredentials.credentials.length !== 0) {
      throw new Error('Der Negativfall war nicht passkeyfrei.');
    }
    console.log('E2E stage: no-passkey negative case passed');
  } finally {
    await emptyContext.close();
  }

  const context = await browser.newContext();
  try {
    const { page, cdp, authenticatorId } = await attachAuthenticator(context);
    await exchangeSetupToken(context);
    await page.goto(pocketIdUrl, { waitUntil: 'domcontentloaded' });
    await page.waitForFunction(() => document.body?.innerText.trim().length > 0);

    console.log('E2E stage: setup account page ready');
    await page.getByRole('button', { name: 'Add passkey' }).click();
    await waitForPasskeyCount(1);
    console.log('E2E stage: passkey registered');

    let assertions = 0;
    cdp.on('WebAuthn.credentialAsserted', () => {
      assertions += 1;
    });

    await page.goto(`${appUrl}/auth/login`, { waitUntil: 'domcontentloaded' });
    console.log('E2E stage: first OIDC login started');
    await submitProviderPasskey(page);
    await page.waitForURL((url) => url.origin === new URL(appUrl).origin && url.pathname === '/');
    await page.getByText('Sie sind angemeldet.').waitFor();
    await waitForSession(context, 200);
    console.log('E2E stage: first OIDC login passed');
    if (assertions < 1) {
      throw new Error('Die erste Anmeldung hat keine Passkey-Assertion ausgelöst.');
    }

    await page.getByRole('button', { name: 'Abmelden' }).click();
    await page.getByText('Sie sind nicht angemeldet.').waitFor();
    await waitForSession(context, 401);
    console.log('E2E stage: logout passed');

    await page.getByRole('link', { name: 'Anmelden' }).click();
    await submitProviderPasskey(page);
    await page.getByText('Sie sind angemeldet.').waitFor();
    await waitForSession(context, 200);
    console.log('E2E stage: second OIDC login passed');
    if (assertions < 2) {
      throw new Error('Nach der Abmeldung wurde keine erneute Passkey-Assertion ausgelöst.');
    }
  } finally {
    await context.close();
  }
});
