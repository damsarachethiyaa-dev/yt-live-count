<div align="center">

  <img src="docs/media/logo.png" width="104" alt="YT Live Count icon" />

  # YT Live Count

  ### Live viewers and subscribers of any YouTube channel, on your Windows desktop

  <br />

  <p>
    <a href="https://github.com/damsarachethiyaa-dev/yt-live-count/releases/latest/download/YTLiveCountSetup.exe"><img src="https://img.shields.io/badge/DOWNLOAD-WINDOWS-0078D4?style=for-the-badge&labelColor=23272e&logo=windows&logoColor=white" alt="Download for Windows" /></a>
  </p>

  <p>
    <a href="https://github.com/damsarachethiyaa-dev/yt-live-count/releases"><img src="docs/media/readme-stats.svg" width="606" alt="Total downloads, time between checks, latest release" /></a>
  </p>

  <br />

  <img src="docs/media/cards.png" width="620" alt="The card while a channel is live, with 4,500 people watching, and while it is not, with the subscriber count" />

</div>

---

## What it does

- **While the channel is live:** how many people are watching, and the subscribers below.
- **The rest of the time:** the subscriber count. YouTube only gives a rounded one for some channels.
- **Any channel.** Type its @name or paste its link. Change it whenever you like.
- **Stays out of the way:** keep it on top or pin it to the desktop, drag it, resize it, let clicks pass through it.
- **Made for streamers:** it can hide itself from your stream and from screenshots.
- **No account and no API key.**

## Install

1. Download [YTLiveCountSetup.exe](https://github.com/damsarachethiyaa-dev/yt-live-count/releases/latest/download/YTLiveCountSetup.exe).
2. Run it. It installs for your user only and needs no admin rights. It isn't code-signed, so Windows may warn you: **More info → Run anyway**.
3. Type your channel.

<img src="docs/media/ask.png" width="440" alt="The window that asks which channel to show" />

Right-click the card, or its icon by the clock, for all options. Remove it in **Settings → Apps → Installed apps**.

Needs Windows 10 or 11.

## Good to know

- It reads the channel's public page, every 20 seconds, or every 10 seconds while the channel is live. Unlisted and private streams don't show.
- When YouTube changes its pages, the card can stop working until there is a new version. It then says so instead of showing a wrong number.
- Your channel and settings stay on your computer, in `%LOCALAPPDATA%\YT Live Count`. The app talks to youtube.com and nothing else.
- This is my own project. It isn't made by YouTube or connected with it.

## Build it yourself

No tools to install: it compiles with the C# compiler that ships with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File app\build.ps1
```

The installer is written to `dist\`. `tests\run.ps1` checks the app, `tests\install.ps1` installs and removes it once for real.

## Licence

[MIT](LICENSE), made by Chethiya Rathnasekara. The font has [its own licence](THIRD-PARTY.md).
