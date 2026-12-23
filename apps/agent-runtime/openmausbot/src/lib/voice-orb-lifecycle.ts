import type { LevelSource } from "../vendor/voice-orb/lib/orb/audio";

/** Confirmed voice lifecycle. Speaking is never inferred from text streaming. */
export type VoiceLifecycle =
  | "idle"
  | "capture"
  | "processing"
  | "speaking"
  | "paused"
  | "interrupted"
  | "complete"
  | "error"
  | "denied";

export interface VoiceOrbDesignInputs {
  palette?: unknown;
  variant?: unknown;
  size?: unknown;
  params?: unknown;
}

export interface VoiceOrbAdapterState {
  lifecycle: VoiceLifecycle;
  speaking: boolean;
  capturing: boolean;
  levelsAvailable: boolean;
  design: VoiceOrbDesignInputs | null;
}

type Listener = (state: VoiceOrbAdapterState) => void;

const listeners = new Set<Listener>();

let state: VoiceOrbAdapterState = {
  lifecycle: "idle",
  speaking: false,
  capturing: false,
  levelsAvailable: false,
  design: null,
};

let voice: LevelSource | null = null;
let caller: LevelSource | null = null;

function emit() {
  for (const listener of listeners) listener(state);
}

export function voiceOrbState(): VoiceOrbAdapterState {
  return state;
}

export function subscribeVoiceOrb(listener: Listener): () => void {
  listeners.add(listener);
  listener(state);
  return () => { listeners.delete(listener); };
}

/** Owner-supplied design only. The adapter never invents palette, size or placement. */
export function setVoiceOrbDesign(design: VoiceOrbDesignInputs | null): void {
  state = { ...state, design };
  emit();
}

export function setVoiceOrbLifecycle(lifecycle: VoiceLifecycle): void {
  state = {
    ...state,
    lifecycle,
    speaking: lifecycle === "speaking",
    capturing: lifecycle === "capture",
  };
  emit();
}

/** Attach authorized analysers. This never opens a microphone. */
export function attachVoiceOrbLevels(next: { voice?: LevelSource | null; caller?: LevelSource | null }): void {
  if (next.voice !== undefined) voice = next.voice;
  if (next.caller !== undefined) caller = next.caller;
  state = { ...state, levelsAvailable: Boolean(voice || caller) };
  emit();
}

export function voiceOrbLevels(): { voice: LevelSource | null; caller: LevelSource | null } {
  return { voice, caller };
}

export function resetVoiceOrbAdapter(): void {
  voice = null;
  caller = null;
  state = { lifecycle: "idle", speaking: false, capturing: false, levelsAvailable: false, design: state.design };
  emit();
}

export function installVoiceOrbLifecycle(): () => void {
  const onSpeaking = (event: Event) => {
    const on = (event as CustomEvent<{ on: boolean }>).detail?.on;
    setVoiceOrbLifecycle(on ? "speaking" : "complete");
  };
  const onInterrupted = () => setVoiceOrbLifecycle("interrupted");
  const onCapture = (event: Event) => {
    const on = (event as CustomEvent<{ on: boolean }>).detail?.on;
    setVoiceOrbLifecycle(on ? "capture" : "processing");
  };
  const onDenied = () => setVoiceOrbLifecycle("denied");
  const onError = () => setVoiceOrbLifecycle("error");
  const onPause = () => setVoiceOrbLifecycle("paused");
  window.addEventListener("hiklicky.voice.speaking", onSpeaking);
  window.addEventListener("hiklicky.voice.interrupted", onInterrupted);
  window.addEventListener("hiklicky.voice.capture", onCapture);
  window.addEventListener("hiklicky.voice.denied", onDenied);
  window.addEventListener("hiklicky.voice.error", onError);
  window.addEventListener("hiklicky.voice.pause", onPause);
  return () => {
    window.removeEventListener("hiklicky.voice.speaking", onSpeaking);
    window.removeEventListener("hiklicky.voice.interrupted", onInterrupted);
    window.removeEventListener("hiklicky.voice.capture", onCapture);
    window.removeEventListener("hiklicky.voice.denied", onDenied);
    window.removeEventListener("hiklicky.voice.error", onError);
    window.removeEventListener("hiklicky.voice.pause", onPause);
    resetVoiceOrbAdapter();
  };
}

export function publishVoiceSpeaking(on: boolean): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.speaking", { detail: { on } }));
}

export function publishVoiceInterrupted(): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.interrupted"));
}

export function publishVoiceCapture(on: boolean): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.capture", { detail: { on } }));
}

export function publishVoiceDenied(): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.denied"));
}

export function publishVoiceError(): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.error"));
}

export function publishVoicePause(): void {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent("hiklicky.voice.pause"));
}
