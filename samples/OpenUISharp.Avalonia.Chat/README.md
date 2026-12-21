# OpenUISharp.Avalonia.Chat

> Part of [OpenUISharp](../../README.md) ([简体中文](../../README.zh-CN.md))

Full-featured AI Agent Chat application using `<openui:OpenUIView />` to stream and render interactive native Avalonia UI from LLM responses.

## Optional shaders

Chat disables model-generated SkSL by default. For a trusted provider, set
`OPENUISHARP_CHAT_SHADERS=1` before launching the app. This enables the shader
starter and registers ShaderView. Compilation waits for streaming to finish.
Each library allows two attached views with a 30 Hz animation timer. Use one
main block, at most 4096 characters and 48 semicolons, without loops, directives,
or child shaders. These limits reduce GPU load but cannot guarantee execution time.

## Features

- OpenAI / DeepSeek-compatible SSE streaming client.
- Multi-step tool calling (`get_weather`, `get_stock_price`, `search_web`) rendered into interactive cards, charts, tables, and forms.
- `@ToAssistant` action handling for multi-turn UI interactions and form submissions.
- Local thread persistence, starter prompts, and Light/Dark theme support.

## Run

Set your API key and launch:

```bash
# PowerShell
$env:DEEPSEEK_API_KEY="sk-..."
dotnet run --project samples/OpenUISharp.Avalonia.Chat

# Bash
export DEEPSEEK_API_KEY="sk-..."
dotnet run --project samples/OpenUISharp.Avalonia.Chat
```
