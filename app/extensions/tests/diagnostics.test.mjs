import test from "node:test";
import assert from "node:assert/strict";
import { nativeFailure } from "../chrome/diagnostics.js";
test("native connection failures have distinct recovery instructions", () => {
  assert.equal(nativeFailure("Specified native messaging host not found.").code, "HOST_NOT_FOUND");
  assert.equal(nativeFailure("Access to the specified native messaging host is forbidden.").code, "HOST_FORBIDDEN");
  assert.equal(nativeFailure("Native host has exited.").code, "HOST_EXITED");
  assert.equal(nativeFailure("Failed to start native messaging host.").code, "HOST_START_FAILED");
  assert.equal(nativeFailure("Error when communicating with the native messaging host.").code, "HOST_CONNECTION");
  assert.match(nativeFailure("host not found").message, /Reparar conexão/);
});
