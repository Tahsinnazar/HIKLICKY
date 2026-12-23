// @vitest-environment happy-dom
import { afterEach, expect, it } from "vitest";
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import {
  attachVoiceOrbLevels,
  installVoiceOrbLifecycle,
  publishVoiceCapture,
  publishVoiceDenied,
  publishVoiceError,
  publishVoiceInterrupted,
  publishVoicePause,
  publishVoiceSpeaking,
  resetVoiceOrbAdapter,
  setVoiceOrbDesign,
  subscribeVoiceOrb,
  voiceOrbState,
} from "./voice-orb-lifecycle";

let stop: (() => void) | undefined;

afterEach(() => {
  stop?.();
  stop = undefined;
  resetVoiceOrbAdapter();
});

it("tracks confirmed speech, capture, interruption and leaves design unset", () => {
  stop = installVoiceOrbLifecycle();
  const seen: string[] = [];
  const unsubscribe = subscribeVoiceOrb((next) => seen.push(next.lifecycle));
  publishVoiceCapture(true);
  publishVoiceSpeaking(true);
  publishVoiceInterrupted();
  expect(voiceOrbState().lifecycle).toBe("interrupted");
  publishVoiceDenied();
  expect(voiceOrbState().lifecycle).toBe("denied");
  publishVoiceError();
  expect(voiceOrbState().lifecycle).toBe("error");
  publishVoicePause();
  expect(voiceOrbState().lifecycle).toBe("paused");
  expect(voiceOrbState().design).toBeNull();
  expect(seen).toContain("capture");
  expect(seen).toContain("speaking");
  unsubscribe();
});

it("records authorized levels without opening a microphone", () => {
  const source = { read: () => ({ bands: [0, 0, 0, 0] as [number, number, number, number], level: 0 }) };
  attachVoiceOrbLevels({ voice: source });
  expect(voiceOrbState().levelsAvailable).toBe(true);
  setVoiceOrbDesign(null);
  expect(voiceOrbState().design).toBeNull();
});

it("vendors the MIT renderer and does not ship the demo frontend", () => {
  const root = join(dirname(fileURLToPath(import.meta.url)), "../vendor/voice-orb");
  const license = readFileSync(join(root, "LICENSE"), "utf8");
  const renderer = readFileSync(join(root, "lib/orb/renderer.ts"), "utf8");
  expect(license).toContain("MIT License");
  expect(renderer).toContain("Voice orb by UV");
  expect(renderer).toContain("../../data/orb");
});
