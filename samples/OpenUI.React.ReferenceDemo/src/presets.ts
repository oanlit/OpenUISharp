import sharedPresets from "../../shared-presets.json";

export interface DemoPreset {
  readonly name: string;
  readonly code: string;
}

/**
 * Loaded directly from `samples/shared-presets.json` so every preset's
 * OpenUI Lang Source is 100% byte-for-byte identical to `OpenUISharp.Avalonia.Demo`.
 */
export const PRESETS: readonly DemoPreset[] = sharedPresets;
