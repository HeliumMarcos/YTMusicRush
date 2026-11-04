const alarmName = 'ytmusicrush-local-update';

function newer(candidate, current) {
  const parse = value => typeof value === 'string' && /^\d+(?:\.\d+){1,3}$/.test(value) ? value.split('.').map(Number) : [];
  const a = parse(candidate), b = parse(current);
  if (!a.length || !b.length || [...a, ...b].some(n => n > 65535)) return false;
  for (let i = 0; i < 4; i++) { if ((a[i] ?? 0) !== (b[i] ?? 0)) return (a[i] ?? 0) > (b[i] ?? 0); }
  return false;
}

export function createLocalUpdater({ runtime, read }) {
  let pending = 0, checking = false, reloading = false;
  return {
    beginRequest() { pending++; let finished = false; return () => { if (!finished) { finished = true; pending--; } }; },
    async check() {
      if (pending || checking || reloading) return false;
      checking = true;
      try {
        const installed = runtime.getManifest();
        const state = await read('update-state.json');
        if (state?.schema !== 1 || state.extensionId !== runtime.id || !newer(state.version, installed.version)) return false;
        const disk = await read('manifest.json');
        if (disk?.version !== state.version || disk.key !== installed.key || pending) return false;
        reloading = true; runtime.reload(); return true;
      } catch { return false; }
      finally { checking = false; }
    }
  };
}

export function installLocalUpdates(api) {
  const read = async file => {
    const response = await fetch(api.runtime.getURL(file), { cache: 'no-store' });
    if (!response.ok) throw new Error('Pacote local ainda não disponível.');
    return response.json();
  };
  const updater = createLocalUpdater({ runtime: api.runtime, read });
  async function restoreButtons() {
    try {
      const current = api.runtime.getManifest();
      const state = await read('update-state.json');
      const disk = await read('manifest.json');
      if (state?.schema !== 1 || state.extensionId !== api.runtime.id || state.version !== current.version || disk.version !== current.version || disk.key !== current.key) return;
      const tabs = await api.tabs.query({ url: current.host_permissions });
      await Promise.allSettled(tabs.filter(tab => Number.isInteger(tab.id)).map(async tab => {
        const existing = await api.tabs.sendMessage(tab.id, { type: 'YTMUSICRUSH_CONTENT_PING' }, { frameId: 0 }).catch(() => null);
        if (existing?.version !== current.version) await api.scripting.executeScript({ target: { tabId: tab.id, allFrames: false }, files: ['content.js'] });
      }));
    } catch { /* A tab may close or navigate while the extension reloads. */ }
  }
  async function initialize() {
    try { if (!await api.alarms.get(alarmName)) await api.alarms.create(alarmName, { periodInMinutes: 1 }); } catch {}
    if (!await updater.check()) await restoreButtons();
  }
  api.alarms.onAlarm.addListener(alarm => { if (alarm.name === alarmName) void updater.check(); });
  api.runtime.onStartup.addListener(() => void initialize());
  api.runtime.onInstalled.addListener(() => void initialize());
  void initialize();
  return updater;
}
