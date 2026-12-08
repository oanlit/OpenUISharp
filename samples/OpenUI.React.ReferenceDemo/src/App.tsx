import { library, ThemeProvider } from "@openuidev/intelligent-ui-library";
import type { ActionEvent } from "@openuidev/lang-core";
import { Renderer } from "@openuidev/react-lang";
import { Component, useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import { PRESETS } from "./presets";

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
  const [presetIndex, setPresetIndex] = useState(0);
  const [source, setSource] = useState(PRESETS[0].code);
  const [speedIndex, setSpeedIndex] = useState(0);
  const [isStreaming, setIsStreaming] = useState(false);
  const [progressText, setProgressText] = useState("");
  const [status, setStatus] = useState(`Official @openuidev/intelligent-ui-library · ${PRESETS[0].name}`);
  const [theme, setTheme] = useState<"light" | "dark">("light");
  const [eventLog, setEventLog] = useState("");
  const [renderKey, setRenderKey] = useState(0);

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

  const handlePresetChange = (idx: number) => {
    stopStream(false);
    setPresetIndex(idx);
    setSource(PRESETS[idx].code);
    setRenderKey((k) => k + 1);
    setStatus(`Official @openuidev/intelligent-ui-library · ${PRESETS[idx].name}`);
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

  const handleCopyPrompt = async () => {
    const prompt = library.prompt();
    await navigator.clipboard.writeText(prompt);
    setStatus(`Copied Official System Prompt (${prompt.length} chars) to clipboard.`);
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
          <span className="subtitle">React Reference Renderer (@openuidev/intelligent-ui-library)</span>
          <select
            className="control-select"
            value={presetIndex}
            onChange={(e) => handlePresetChange(Number(e.target.value))}
          >
            {PRESETS.map((preset, i) => (
              <option key={preset.name} value={i}>
                {preset.name}
              </option>
            ))}
          </select>
          <span className="status">{status}</span>
        </div>

        <div className="topbar-right">
          <button className="control-btn" onClick={() => void handleCopyPrompt()}>
            Copy System Prompt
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
            <div className="preview-surface">
              <RenderErrorBoundary code={source}>
                <ThemeProvider mode={theme}>
                  <Renderer
                    key={renderKey}
                    library={library}
                    response={source}
                    isStreaming={isStreaming}
                    onAction={handleAction}
                  />
                </ThemeProvider>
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
