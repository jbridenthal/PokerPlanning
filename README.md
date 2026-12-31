# PokerPlanning
Poker planning tool built with .NET 11, C#, Blazor WebAssembly, SignalR, and MudBlazor.

This project was just a weekend project mainly to learn singalR and Blazor. While this project does work I have not been happy with the coding of it and have been working on refactoring it so that I can easily add new components for graphs.

![Build](https://github.com/jbridenthal/PokerPlanning/actions/workflows/docker-image.yml/badge.svg)

## Deployment
Use docker-compose.example.yml to deploy to a server using docker image. The app exposes port 8080 on the `pokerplanning_proxy` Docker network; attach your reverse proxy to that network and terminate HTTPS on the proxy at port 443.

## Inviting teammates
Open a planning room and select **Copy invite link** to share a direct room URL. Rooms and their invite codes use in-memory state, so they are not retained after the server restarts.

## Adding a language pack
Add a translated `AppStrings.<culture>.resx` file under `PokerPlanning/Client/Resources`, using the English `AppStrings.resx` keys and a valid .NET culture name (for example, `AppStrings.zh-CN.resx`). The build discovers these files and adds their cultures to the language selector automatically; the selector displays each culture's native name. No language list or application code needs to be updated.

