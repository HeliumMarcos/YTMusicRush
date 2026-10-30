import test from 'node:test';
import assert from 'node:assert/strict';

const id = 'fdjdjedbnfebocdbjfkpildhcmcobmjc';
const key = 'public-test-key';
const updaterModule = await import('../chrome/local-updates.js').catch(() => ({}));
const factory = updaterModule.createLocalUpdater;
function fixture() {
  assert.equal(typeof factory, 'function', 'A atualização local deve existir antes de registrar o alarme.');
  const state = { schema: 1, extensionId: id, version: '1.3.13' };
  const manifest = { version: state.version, key };
  const calls = { reloads: 0, files: [] };
  const updater = factory({
    runtime: { id, getManifest: () => ({ version: '1.3.12', key }), getURL: file => `chrome-extension://${id}/${file}`, reload: () => calls.reloads++ },
    read: async file => { calls.files.push(file); return file === 'update-state.json' ? state : manifest; }
  });
  return { updater, state, manifest, calls };
}
test('new complete local package reloads once and reads only local files', async () => {
  const { updater, calls } = fixture();
  assert.equal(await updater.check(), true); assert.equal(calls.reloads, 1);
  assert.equal(await updater.check(), false); assert.equal(calls.reloads, 1);
  assert.deepEqual(calls.files, ['update-state.json', 'manifest.json']);
});
test('pending native request defers reload until its reply completes', async () => {
  const { updater, calls } = fixture(); const finish = updater.beginRequest();
  assert.equal(await updater.check(), false); assert.equal(calls.reloads, 0); assert.deepEqual(calls.files, []);
  finish(); assert.equal(await updater.check(), true); assert.equal(calls.reloads, 1);
});
test('uncommitted, old or unrelated package is never loaded', async () => {
  for (const mutate of [s => s.version = '1.3.12', s => s.version = '1.3.11', s => s.version = 'not-a-version', s => s.schema = 2, s => s.extensionId = 'other']) {
    const { updater, state, calls } = fixture(); mutate(state); assert.equal(await updater.check(), false); assert.equal(calls.reloads, 0);
  }
  for (const change of [{ version: '1.3.14' }, { key: 'different-key' }]) {
    const { updater, manifest, calls } = fixture(); Object.assign(manifest, change); assert.equal(await updater.check(), false); assert.equal(calls.reloads, 0);
  }
});
test('missing or half-written marker fails quietly and remains retryable', async () => {
  assert.equal(typeof factory, 'function'); let valid = false; let reloads = 0;
  const updater = factory({ runtime: { id, getManifest: () => ({ version: '1.3.12', key }), reload: () => reloads++ }, read: async file => { if (!valid) throw new SyntaxError('partial JSON'); return file === 'update-state.json' ? { schema: 1, extensionId: id, version: '1.3.13' } : { version: '1.3.13', key }; } });
  assert.equal(await updater.check(), false); valid = true; assert.equal(await updater.check(), true); assert.equal(reloads, 1);
});
