import { test } from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { createHash } from "node:crypto";
import { authorizedMessage, videoUrl, downloadUrl } from "../chrome/youtube.js";

const extensionId = "fdjdjedbnfebocdbjfkpildhcmcobmjc";
const helpUrl = `chrome-extension://${extensionId}/options.html`;
const url = "https://www.youtube.com/watch?v=jNQXAC9IVRw";
const sender = { id: extensionId, url, frameId: 0 };
const message = { type: "DOWNLOAD", url, requestId: "ae0651ba-2cd7-4622-bcb7-66cd07f5f12a" };

test("only current YouTube video requests reach the native host", () => {
  assert.ok(authorizedMessage(message, sender, extensionId, helpUrl, url));
  assert.ok(authorizedMessage({ ...message, url: url + "&list=PL1234567890abc" }, sender, extensionId, helpUrl, url + "&list=PL1234567890abc"));
  assert.equal(authorizedMessage({ ...message, url: "https://youtube.com/watch?v=BaW_jenozKc" }, sender, extensionId, helpUrl, url), false);
  for (const change of [{ id: "other" }, { url: "https://example.com" }, { frameId: 1 }])
    assert.equal(authorizedMessage(message, { ...sender, ...change }, extensionId, helpUrl, url), false);
  assert.equal(authorizedMessage({ ...message, type: "execute" }, sender, extensionId, helpUrl, url), false);
  assert.equal(authorizedMessage({ ...message, requestId: "bad" }, sender, extensionId, helpUrl, url), false);
});
test("sidebar SPA navigation uses the current tab instead of the original document URL", () => {
  const next = "https://www.youtube.com/watch?v=BaW_jenozKc";
  assert.ok(authorizedMessage({ ...message, url: next }, sender, extensionId, helpUrl, next));
  assert.ok(authorizedMessage(message, { ...sender, url: "https://www.youtube.com/" }, extensionId, helpUrl, url));
  assert.equal(authorizedMessage(message, sender, extensionId, helpUrl, next), false);
  assert.equal(authorizedMessage(message, sender, extensionId, helpUrl, undefined), false);
  assert.equal(authorizedMessage(message, sender, extensionId, helpUrl, "https://example.com"), false);
});
test("connection checks are limited to the extension help page", () => {
  assert.ok(authorizedMessage({ type: "PING" }, { id: extensionId, url: helpUrl }, extensionId, helpUrl));
  assert.equal(authorizedMessage({ type: "PING" }, sender, extensionId, helpUrl), false);
  assert.equal(authorizedMessage(message, { id: extensionId, url: helpUrl }, extensionId, helpUrl), false);
});
test("mixed links preserve the playlist and seed, and same-video playlist changes reject stale requests", () => {
  const input = "https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w&index=2";
  const canonical = "https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w";
  assert.equal(downloadUrl(input), canonical); assert.equal(videoUrl(input), "https://www.youtube.com/watch?v=pFspg6nkuRk");
  assert.ok(authorizedMessage({ ...message, url: canonical }, sender, extensionId, helpUrl, input));
  for (const other of [videoUrl(input), videoUrl(input) + "&list=PL1234567890abc"])
    assert.equal(authorizedMessage({ ...message, url: other }, sender, extensionId, helpUrl, input), false);
  assert.equal(downloadUrl(url + "&list=bad"), url); assert.equal(downloadUrl("https://evil.test/watch?v=pFspg6nkuRk"), null);
});
test("show queue requires an authorized YouTube tab and a valid request id", () => {
  const request = { type: "SHOW_QUEUE", requestId: message.requestId };
  assert.ok(authorizedMessage(request, sender, extensionId, helpUrl, url));
  assert.equal(authorizedMessage({ ...request, requestId: "bad" }, sender, extensionId, helpUrl, url), false);
  assert.equal(authorizedMessage(request, { ...sender, url: helpUrl }, extensionId, helpUrl, url), false);
  assert.equal(authorizedMessage(request, sender, extensionId, helpUrl, "https://example.com"), false);
});
test("normalizes Shorts and rejects unsafe URLs", () => {
  assert.equal(videoUrl("https://www.youtube.com/shorts/jNQXAC9IVRw"), url);
  for (const bad of ["https://www.youtube.com.evil.com/watch?v=jNQXAC9IVRw", "https://user@youtube.com/watch?v=jNQXAC9IVRw", "https://youtube.com:8000/watch?v=jNQXAC9IVRw", "javascript:alert(1)", "https://www.youtube.com/", "https://www.youtube.com/watch?v=bad"])
    assert.equal(videoUrl(bad), null);
});
test("public key, native origins and minimum permissions agree", async () => {
  const manifest = JSON.parse(await readFile(new URL("../chrome/manifest.json", import.meta.url)));
  const host = JSON.parse(await readFile(new URL("../com.ytmusicrush.bridge.json", import.meta.url)));
  const digest = createHash("sha256").update(Buffer.from(manifest.key, "base64")).digest("hex").slice(0, 32);
  const actualId = digest.replace(/[0-9a-f]/g, char => String.fromCharCode(97 + parseInt(char, 16)));
  assert.equal(actualId, extensionId); assert.deepEqual(host.allowed_origins, [`chrome-extension://${extensionId}/`]);
  assert.deepEqual(manifest.permissions, ["nativeMessaging", "alarms", "scripting"]); assert.equal(manifest.manifest_version, 3);
  assert.deepEqual(manifest.host_permissions, manifest.content_scripts[0].matches);
  assert.equal(manifest.content_scripts[0].all_frames, false);
});
