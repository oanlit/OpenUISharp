import { library as dashboardLibrary, ThemeProvider as DashboardThemeProvider } from "@openuidev/dashboard-library";
import { library as intelligentLibrary, ThemeProvider as IntelligentThemeProvider } from "@openuidev/intelligent-ui-library";
import type { ActionEvent } from "@openuidev/lang-core";
import { Renderer } from "@openuidev/react-lang";
import { Component, useCallback, useEffect, useRef, useState, type ComponentType, type ReactNode } from "react";
import { PRESETS as DASHBOARD_PRESETS } from "./dashboardPresets";
import { PRESETS as INTELLIGENT_PRESETS } from "./presets";

interface LibraryEntry {
  readonly id: "intelligent" | "dashboard";
  readonly label: string;
  readonly shortLabel: string;
  readonly library: typeof intelligentLibrary | typeof dashboardLibrary;
  readonly ThemeProvider: ComponentType<{ mode?: "light" | "dark"; children: ReactNode }>;
  readonly presets: readonly { readonly name: string; readonly code: string }[];
}

const LIBRARIES: readonly LibraryEntry[] = [
  {
    id: "intelligent",
    label: "Intelligent UI (52)",
    shortLabel: "@openuidev/intelligent-ui-library",
    library: intelligentLibrary,
    ThemeProvider: IntelligentThemeProvider,
    presets: INTELLIGENT_PRESETS,
  },
  {
    id: "dashboard",
    label: "Dashboard (46)",
    shortLabel: "@openuidev/dashboard-library",
    library: dashboardLibrary,
    ThemeProvider: DashboardThemeProvider,
    presets: DASHBOARD_PRESETS,
  },
];

interface SpeedOption {
  readonly label: string;
  readonly chunkChars: number;
  readonly delayMs: number;
}

const SPEED_OPTIONS: readonly SpeedOption[] = [
  { label: "Slow", chunkChars: 3, delayMs: 75 },
  { label: "Medium", chunkChars: 7, delayMs: 55 },
  { label: "Fast", chunkChars: 16, delayMs: 32 },
];

class RenderErrorBoundary extends Component<
  { code: string; children: ReactNode },
  { error: Error | null }
> {
  state: { error: Error | null } = { error: null };

  static getDerivedStateFromError(error: Error) {
    return { error };
  }

  componentDidUpdate(prevProps: { code: string }) {
    if (prevProps.code !== this.props.code && this.state.error !== null) {
      this.setState({ error: null });
    }
  }

  render() {
    if (this.state.error) {
      return <div className="error-box">Render error: {this.state.error.message}</div>;
    }
    return this.props.children;
  }
}

export function App() {
  const [libraryIndex, setLibraryIndex] = useState(0);
  const [presetIndex, setPresetIndex] = useState(0);
  const [source, setSource] = useState(LIBRARIES[0].presets[0].code);
  const [speedIndex, setSpeedIndex] = useState(0);
  const [isStreaming, setIsStreaming] = useState(false);
  const [progressText, setProgressText] = useState("");
  const [status, setStatus] = useState(`${LIBRARIES[0].shortLabel} · ${LIBRARIES[0].presets[0].name}`);
  const [theme, setTheme] = useState<"light" | "dark">("light");
  const [mobileView, setMobileView] = useState(false);
  const [eventLog, setEventLog] = useState("");
  const [renderKey, setRenderKey] = useState(0);

  const activeLib = LIBRARIES[libraryIndex] ?? LIBRARIES[0];
  const ActiveThemeProvider = activeLib.ThemeProvider;

  const streamTimerRef = useRef<number | null>(null);
  const fullTextRef = useRef<string | null>(null);

  const stopStream = useCallback((restoreFull: boolean) => {
    if (streamTimerRef.current !== null) {
      window.clearInterval(streamTimerRef.current);
      streamTimerRef.current = null;
    }
    if (restoreFull && fullTextRef.current !== null) {
      setSource(fullTextRef.current);
    }
    fullTextRef.current = null;
    setIsStreaming(false);
    setProgressText("");
  }, []);

  useEffect(() => () => stopStream(false), [stopStream]);

  const handleLibraryChange = (idx: number) => {
    stopStream(false);
    const nextLib = LIBRARIES[idx] ?? LIBRARIES[0];
    setLibraryIndex(idx);
    setPresetIndex(0);
    setSource(nextLib.presets[0].code);
    setRenderKey((k) => k + 1);
    setStatus(`${nextLib.shortLabel} · ${nextLib.presets[0].name}`);
  };

  const handlePresetChange = (idx: number) => {
    stopStream(false);
    setPresetIndex(idx);
    setSource(activeLib.presets[idx].code);
    setRenderKey((k) => k + 1);
    setStatus(`${activeLib.shortLabel} · ${activeLib.presets[idx].name}`);
  };

  const handleStreamToggle = () => {
    if (isStreaming) {
      stopStream(true);
      setStatus("Stream stopped.");
      return;
    }

    const fullText = source;
    if (!fullText.trim()) return;

    const speed = SPEED_OPTIONS[speedIndex] ?? SPEED_OPTIONS[0];
    fullTextRef.current = fullText;
    setIsStreaming(true);
    setRenderKey((k) => k + 1);
    setSource("");
    setProgressText("0%");
    setStatus(`Streaming (${speed.label})...`);

    let pos = 0;
    streamTimerRef.current = window.setInterval(() => {
      pos += speed.chunkChars;
      if (pos >= fullText.length) {
        if (streamTimerRef.current !== null) {
          window.clearInterval(streamTimerRef.current);
          streamTimerRef.current = null;
        }
        fullTextRef.current = null;
        setSource(fullText);
        setIsStreaming(false);
        setProgressText("100%");
        setStatus("Stream finished.");
        return;
      }

      setSource(fullText.slice(0, pos));
      const pct = Math.round((pos * 100) / fullText.length);
      setProgressText(`${pct}% (${pos}/${fullText.length})`);
    }, speed.delayMs);
  };

  const handleAction = useCallback((event: ActionEvent) => {
    const time = new Date().toLocaleTimeString();
    const entry = `[${time}] ${JSON.stringify(event, null, 2)}`;
    setEventLog((prev) => (prev ? `${entry}\n\n${prev}` : entry));
    setStatus(`Action \`${event.type}\` triggered.`);
  }, []);

  return (
    <div className="app-shell" data-theme={theme}>
      <header className="topbar">
        <div className="topbar-left">
          <span className="brand">OpenUI Official</span>
          <span className="subtitle">React Reference ({activeLib.shortLabel})</span>
          <select
            className="control-select"
            value={libraryIndex}
            onChange={(e) => handleLibraryChange(Number(e.target.value))}
          >
            {LIBRARIES.map((lib, i) => (
              <option key={lib.id} value={i}>
                {lib.label}
              </option>
            ))}
          </select>
          <select
            className="control-select"
            value={presetIndex}
            onChange={(e) => handlePresetChange(Number(e.target.value))}
          >
            {activeLib.presets.map((preset, i) => (
              <option key={preset.name} value={i}>
                {preset.name}
              </option>
            ))}
          </select>
          <span className="status">{status}</span>
        </div>

        <div className="topbar-right">
          <button
            className={`control-btn${mobileView ? " primary" : ""}`}
            onClick={() => setMobileView((prev) => !prev)}
          >
            {mobileView ? "Desktop View" : "Mobile View"}
          </button>
          <button
            className="control-btn"
            onClick={() => setTheme((prev) => (prev === "light" ? "dark" : "light"))}
          >
            Toggle Theme ({theme})
          </button>
        </div>
      </header>

      <main className="workspace">
        <section className="pane">
          <div className="pane-header">
            <div>
              <span className="pane-title">OpenUI Lang Source</span>
              {progressText ? <span className="progress-label">{progressText}</span> : null}
            </div>
            <div className="topbar-right">
              <select
                className="control-select"
                value={speedIndex}
                disabled={isStreaming}
                onChange={(e) => setSpeedIndex(Number(e.target.value))}
              >
                {SPEED_OPTIONS.map((opt, i) => (
                  <option key={opt.label} value={i}>
                    {opt.label}
                  </option>
                ))}
              </select>
              <button className="control-btn primary" onClick={handleStreamToggle}>
                {isStreaming ? "■ Stop" : "▶ Stream Input"}
              </button>
            </div>
          </div>
          <textarea
            className="editor"
            spellCheck={false}
            readOnly={isStreaming}
            value={source}
            onChange={(e) => setSource(e.target.value)}
          />
        </section>

        <section className="right-col">
          <div className="pane">
            <div className="pane-header">
              <span className="pane-title">Live Official React UI</span>
            </div>
            <div className={`preview-surface${mobileView ? " mobile-preview" : ""}`}>
              <RenderErrorBoundary code={source}>
                <ActiveThemeProvider mode={theme}>
                  <Renderer
                    key={`${activeLib.id}-${renderKey}`}
                    library={activeLib.library}
                    response={source}
                    isStreaming={isStreaming}
                    onAction={handleAction}
                  />
                </ActiveThemeProvider>
              </RenderErrorBoundary>
            </div>
          </div>

          <div className="pane">
            <div className="pane-header">
              <span className="pane-title">Host Events (@ToAssistant / @OpenUrl)</span>
            </div>
            <textarea
              className="event-log"
              readOnly
              value={eventLog}
              placeholder="Click any action button in the preview to inspect official ActionEvent payloads..."
            />
          </div>
        </section>
      </main>
    </div>
  );
}
