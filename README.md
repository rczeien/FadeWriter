# Fade Writer

A small Windows writing app for jotting down passing thoughts. You write in a plain, dark document, and each
paragraph slowly fades away, then disappears, an hour after you last touched it. Edit it and it comes back.
Nothing is promised to be kept: write it down, then let it go.

## What it does

- **Blocks that fade.** Text is split into blocks by blank lines. Each block fades on its own clock from its last
  edit: a steady fade, with a soft halo building in the last stretch, then it lifts away and the text below slides up.
- **Rich text.** Bold, italic, underline, strikethrough, bulleted and numbered lists. Pasted or dropped images sit
  as their own blocks.
- **Tabs.** Extra tabs (Ctrl+T) fade away a day after their last edit, until you're back to one document.
  Double-click a tab to rename it.
- **Fade timing.** The hourglass sets how long text and tabs last.
- **Gets out of the way.** Clicking elsewhere tucks the window away (the toggle beside the hourglass turns this off
  until the next launch). Closing hides it in the tray; quit from the tray icon's menu.
- **A quiet log.** Edited blocks are appended, untouched for 10 minutes or when you click away, to plain text files,
  one per day, in `%AppData%\Fade Writer`. The app never reads them back. The folder button opens them in Explorer.

## Building

Requires Windows, the [.NET 8 SDK](https://dotnet.microsoft.com/download) or newer, and the WebView2 runtime
(included with Windows 10 and 11).

```
dotnet build FadeWriter.csproj
dotnet run --project FadeWriter.csproj
```

## How it's built

A WPF window hosts the editor in WebView2. The editor lives in `wwwroot/index.html`; the window, tray icon and log
files are in the C# files.

## License

Free to use, including at work, but not for sale. Copyright © 2026 Richard Zeien II. All rights reserved.
See [LICENSE](LICENSE) for the terms.
