import { tmpdir } from 'node:os';
import { resolve } from 'node:path';

export default {
  testDir: './browser',
  testMatch: '**/*.spec.mjs',
  timeout: 180_000,
  expect: {
    timeout: 15_000,
  },
  workers: 1,
  reporter: 'line',
  outputDir: process.env.PASSKEY_E2E_RESULTS_DIR
    ? resolve(process.env.PASSKEY_E2E_RESULTS_DIR)
    : resolve(tmpdir(), 'savary-passkey-playwright-results'),
  use: {
    browserName: 'chromium',
    headless: true,
    screenshot: 'off',
    trace: 'off',
    video: 'off',
  },
};
