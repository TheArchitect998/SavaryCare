import { randomBytes } from 'node:crypto';
import { rm } from 'node:fs/promises';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import { spawnSync } from 'node:child_process';
import process from 'node:process';

const projectName = 'savary-passkey-e2e';
const ports = [
  [21411, 'Pocket ID'],
  [25173, 'Verwaltung Web'],
  [25174, 'Pflegedoku Web'],
  [28082, 'Pflegedoku API'],
];
const root = resolve(import.meta.dirname, '..', '..');
const composeFiles = ['-f', 'compose.yaml', '-f', 'tests/integration/compose.passkey-e2e.yaml'];

function randomSecret() {
  return randomBytes(32).toString('base64url');
}

function run(command, args, env) {
  const result = spawnSync(command, args, {
    cwd: root,
    env,
    stdio: 'inherit',
  });
  if (result.error || result.status !== 0) {
    throw new Error('Ein benötigter Testschritt ist fehlgeschlagen.');
  }
}

function compose(args, env) {
  run('docker', [
    'compose',
    '--project-name',
    projectName,
    ...composeFiles,
    ...args,
  ], env);
}

async function assertPortsAvailable() {
  for (const [port, service] of ports) {
    await new Promise((resolvePort, rejectPort) => {
      const server = createServer();
      server.once('error', () => {
        server.close();
        rejectPort(new Error(
          `Port ${port} für ${service} ist belegt. Der E2E-Stack wurde nicht gestartet; ` +
          'bestehende Entwicklungsdienste wurden nicht verändert.',
        ));
      });
      server.listen(port, '127.0.0.1', () => {
        server.close((error) => error ? rejectPort(error) : resolvePort());
      });
    });
  }
}

async function waitForPocketId(baseUrl) {
  const deadline = Date.now() + 120_000;
  while (Date.now() < deadline) {
    try {
      const response = await fetch(`${baseUrl}/.well-known/openid-configuration`);
      if (response.ok) return;
    } catch {
      await new Promise((resolveWait) => setTimeout(resolveWait, 1000));
    }
    await new Promise((resolveWait) => setTimeout(resolveWait, 1000));
  }
  throw new Error('Pocket ID wurde innerhalb von zwei Minuten nicht bereit.');
}

async function pocketIdRequest(baseUrl, apiKey, method, path, body) {
  let response;
  try {
    response = await fetch(`${baseUrl}${path}`, {
      method,
      headers: {
        'X-API-Key': apiKey,
        ...(body ? { 'Content-Type': 'application/json' } : {}),
      },
      ...(body ? { body: JSON.stringify(body) } : {}),
    });
  } catch {
    throw new Error(`Pocket-ID-API-Aufruf ${method} ${path} ist fehlgeschlagen.`);
  }
  if (!response.ok) {
    throw new Error(`Pocket-ID-API-Aufruf ${method} ${path} antwortete mit HTTP ${response.status}.`);
  }
  return response.status === 204 ? undefined : response.json();
}

async function provision(baseUrl, apiKey, appUrl) {
  const suffix = randomBytes(6).toString('hex');
  const username = `savary-e2e-${suffix}`;
  const clientId = `savary-e2e-${suffix}`;

  const user = await pocketIdRequest(baseUrl, apiKey, 'POST', '/api/admin/users', {
    username,
    displayName: 'Savary E2E Test',
    firstName: 'Synthetisch',
    email: `${username}@example.invalid`,
    emailVerified: true,
    isAdmin: false,
  });
  if (typeof user?.id !== 'string') {
    throw new Error('Pocket ID hat keinen Benutzer für den E2E-Test angelegt.');
  }

  const credentials = await pocketIdRequest(
    baseUrl,
    apiKey,
    'GET',
    `/api/admin/users/${encodeURIComponent(user.id)}/webauthn-credentials`,
  );
  if (!Array.isArray(credentials) || credentials.length !== 0) {
    throw new Error('Der synthetische Testbenutzer muss ohne Passkey starten.');
  }

  const client = await pocketIdRequest(baseUrl, apiKey, 'POST', '/api/admin/clients', {
    id: clientId,
    name: 'Savary Care Playwright E2E',
    isPublic: false,
    pkceEnabled: true,
    skipConsent: true,
    requiresReauthentication: true,
    callbackURLs: [`${appUrl}/auth/signin-oidc`],
    logoutCallbackURLs: [`${appUrl}/auth/signout-callback-oidc`],
  });
  if (client?.requiresReauthentication !== true || typeof client?.createdSecret?.secret !== 'string') {
    throw new Error('Der Testclient hat Re-Authentifizierung oder ein Client-Secret nicht bestätigt.');
  }

  const checkedClient = await pocketIdRequest(
    baseUrl,
    apiKey,
    'GET',
    `/api/admin/clients/${encodeURIComponent(clientId)}`,
  );
  if (checkedClient?.requiresReauthentication !== true) {
    throw new Error('Pocket ID bestätigt Require re-authentication für den Testclient nicht.');
  }

  const oneTimeAccess = await pocketIdRequest(
    baseUrl,
    apiKey,
    'POST',
    `/api/admin/users/${encodeURIComponent(user.id)}/one-time-access-token`,
    { ttl: '10m' },
  );
  if (typeof oneTimeAccess?.token !== 'string') {
    throw new Error('Pocket ID hat kein kurzlebiges Setup-Token für den Testbenutzer erstellt.');
  }

  return {
    userId: user.id,
    setupToken: oneTimeAccess.token,
    clientId,
    clientSecret: client.createdSecret.secret,
  };
}

async function main() {
  const environment = { ...process.env };
  delete environment.COMPOSE_PROJECT_NAME;
  environment.POCKET_ID_STATIC_API_KEY = randomSecret();
  environment.POSTGRES_PASSWORD = randomSecret();
  environment.VERWALTUNG_DB_PASSWORD = randomSecret();
  environment.PFLEGEDOKU_DB_PASSWORD = randomSecret();
  environment.POCKET_ID_ENCRYPTION_KEY = randomSecret();
  const resultsDirectory = resolve(tmpdir(), `savary-passkey-e2e-${randomBytes(8).toString('hex')}`);
  environment.PASSKEY_E2E_RESULTS_DIR = resultsDirectory;

  await assertPortsAvailable();

  let composeStarted = false;
  let testFailure;
  try {
    composeStarted = true;
    compose(['up', '-d', 'db', 'pocket-id'], environment);

    const pocketIdUrl = 'http://localhost:21411';
    const appUrl = 'http://localhost:25173';
    await waitForPocketId(pocketIdUrl);
    const fixture = await provision(pocketIdUrl, environment.POCKET_ID_STATIC_API_KEY, appUrl);

    environment.VERWALTUNG_OIDC_CLIENT_ID = fixture.clientId;
    environment.VERWALTUNG_OIDC_CLIENT_SECRET = fixture.clientSecret;
    environment.PASSKEY_E2E_APP_URL = appUrl;
    environment.PASSKEY_E2E_POCKET_ID_URL = pocketIdUrl;
    environment.PASSKEY_E2E_USER_ID = fixture.userId;
    environment.PASSKEY_E2E_SETUP_TOKEN = fixture.setupToken;

    compose(['up', '--build', '-d'], environment);
    const deadline = Date.now() + 120_000;
    let appReady = false;
    while (Date.now() < deadline) {
      try {
        const response = await fetch(`${appUrl}/health/ready`);
        if (response.ok) {
          appReady = true;
          break;
        }
      } catch {
        await new Promise((resolveWait) => setTimeout(resolveWait, 1000));
      }
      await new Promise((resolveWait) => setTimeout(resolveWait, 1000));
    }
    if (!appReady) {
      throw new Error('Die Verwaltungsoberfläche wurde innerhalb von zwei Minuten nicht bereit.');
    }

    const playwrightCli = resolve(root, 'node_modules', 'playwright', 'cli.js');
    run(process.execPath, [
      playwrightCli,
      'test',
      '--config',
      'tests/integration/playwright.passkey.config.mjs',
    ], environment);
  } catch (error) {
    testFailure = error instanceof Error ? error.message : 'Ein E2E-Testschritt ist fehlgeschlagen.';
  }

  try {
    await rm(resultsDirectory, { recursive: true, force: true });
  } catch {
    console.error('Temporäre Playwright-Testausgabe konnte nicht entfernt werden.');
    process.exitCode = 1;
  }

  if (composeStarted) {
    try {
      compose(['down', '--volumes', '--remove-orphans'], environment);
    } catch {
      console.error(`Aufräumen des isolierten Compose-Projekts ${projectName} ist fehlgeschlagen.`);
      process.exitCode = 1;
    }
  }

  if (testFailure) {
    console.error(testFailure);
    process.exitCode = 1;
  }
}

main().catch((error) => {
  console.error(error instanceof Error ? error.message : 'E2E-Test konnte nicht gestartet werden.');
  process.exitCode = 1;
});
