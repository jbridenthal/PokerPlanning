# PokerPlanning

PokerPlanning is a real-time planning poker app for teams. It is built with .NET 11, Blazor WebAssembly, ASP.NET Core, SignalR, and MudBlazor.

![Build](https://github.com/jbridenthal/PokerPlanning/actions/workflows/docker-image.yml/badge.svg)

If you enjoy using PokerPlanning and would like to support my work, you can [leave a tip on Ko-fi](https://ko-fi.com/james46893).

## Using PokerPlanning

1. Open the app and enter your name and role. Your name and role are saved in your browser on this device.
2. Create a planning room or join one of the open rooms. You can also join directly with an invite link.
3. Developers and QA participants vote privately using a card from the room's selected sizing deck. Votes are hidden until revealed.
4. A moderator can reveal or reset the room's votes. If there is no moderator in the room, any participant can do so.
5. Share **Copy invite link** with teammates to invite them directly to the active room.

When creating a room, choose the current 1–11 scale, Fibonacci, T-shirt sizes, or a custom list of up to 20 unique positive numbers. The `?` and `TBD` options are available for every scale.

Rooms, participants, and votes are held in server memory. They are lost when the server restarts; this app does not persist room data.

The language selector is populated from the language packs included in the build. It displays each language using its native name.

## Self-hosting

The repository includes [docker-compose.example.yml](./docker-compose.example.yml), which runs the published image `ghcr.io/jbridenthal/pokerplanning:master`. The container listens on port `8080` and joins the Docker network named `pokerplanning_proxy`. Configure your reverse proxy to join that network, forward traffic to the app on port `8080`, and terminate HTTPS for users.

Pull requests from branches in this repository targeting `master` publish a test image tagged `pr-<number>-testing` to GitHub Container Registry; later updates to the same PR replace that tag. Fork pull requests build without publishing. Pushes to `master` publish the `master` image. See the [Docker workflow](./.github/workflows/docker-image.yml).

## Development and contribution

### Requirements

- .NET 11 SDK
- Docker only if building or running the container image

### Run locally

From the repository root:

```shell
dotnet run --project PokerPlanning/Server/PokerPlanning.Server.csproj
```

The development launch profile serves the app at `https://localhost:7097` and `http://localhost:5097`.

### Build and publish

```shell
dotnet build PokerPlanning.sln --configuration Release
dotnet publish PokerPlanning/Server/PokerPlanning.Server.csproj --configuration Release --output publish
```

The solution currently contains the client, server, and shared projects:

- `PokerPlanning/Client` — Blazor WebAssembly UI and localization resources.
- `PokerPlanning/Server` — ASP.NET Core host and SignalR hub.
- `PokerPlanning/Shared` — types shared by the client and server.

There is currently no automated test project in the solution.

### Add a language pack

1. Copy `PokerPlanning/Client/Resources/AppStrings.CULTURE.resx.template` to `PokerPlanning/Client/Resources/AppStrings.<culture>.resx`, replacing `CULTURE` with a valid .NET culture name. For example, use `AppStrings.zh-CN.resx` for Simplified Chinese.
2. Translate the `<value>` text. Keep every `<data name>` key and formatting placeholder (such as `{0}`) unchanged.
3. Build the client. The build discovers resource files named `AppStrings.<culture>.resx` and adds their cultures to the language selector automatically.

The `.resx.template` file is a starter only; it is not compiled or discovered as a language pack. No application code or separate language list needs to be updated.

### Accessibility

The application aims to follow WCAG 2.2 AA; this is not a compliance certification. Preserve keyboard operation, visible focus, meaningful heading structure, sufficient contrast, and reduced-motion preferences when making UI changes. Automated checks do not replace manual keyboard and screen-reader testing.

### GitHub Actions

- The [Docker workflow](./.github/workflows/docker-image.yml) publishes `pr-<number>-testing` images for same-repository pull requests targeting `master`, builds fork pull requests without publishing, and publishes the `master` image on pushes to `master`.
- The [GitHub Pages workflow](./.github/workflows/github-pages.yml) publishes the client assets as a static site. GitHub Pages does not run the ASP.NET Core server; real-time rooms require the app's SignalR server, so Pages by itself is not a complete interactive deployment.

### Browser Refresh troubleshooting

When running under `dotnet watch` or an IDE debugger, a `Microsoft.AspNetCore.Watch.BrowserRefresh.BrowserToolsForwarder` WebSocket connection error can mean the development browser-refresh tooling could not connect. If the app itself loads and works, this message is generally unrelated to the app's SignalR connection. Try restarting the browser/debug session or run with `dotnet run` to check whether the message is specific to browser refresh. If the app does not start, check the first startup error before this message.
