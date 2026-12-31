# PokerPlanning
Poker planning tool built with .NET 11, C#, Blazor WebAssembly, SignalR, and MudBlazor.

This project was just a weekend project mainly to learn singalR and Blazor. While this project does work I have not been happy with the coding of it and have been working on refactoring it so that I can easily add new components for graphs.

![Build](https://github.com/jbridenthal/PokerPlanning/actions/workflows/docker-image.yml/badge.svg)

## Deployment
Use docker-compose.example.yml to deploy to a server using docker image. The app exposes port 8080 on the `pokerplanning_proxy` Docker network; attach your reverse proxy to that network and terminate HTTPS on the proxy at port 443.

## Inviting teammates
Open a planning room and select **Copy invite link** to share a direct room URL. Rooms and their invite codes use in-memory state, so they are not retained after the server restarts.

## Adding a language pack
Copy `PokerPlanning/Client/Resources/AppStrings.CULTURE.resx.template` to `PokerPlanning/Client/Resources/AppStrings.<culture>.resx`, replacing `CULTURE` with a valid .NET culture name (for example, `zh-CN`). Translate the `<value>` text while keeping each `<data name>` key and formatting placeholder (such as `{0}`) unchanged. The English text in the template is provided as the source for translation.

The build discovers `AppStrings.<culture>.resx` files and adds their cultures to the language selector automatically; the selector displays each culture's native name. The `.resx.template` file is only a starter template and is not included as a language pack. No language list or application code needs to be updated.

## Accessibility
The application aims to follow WCAG 2.2 AA. Accessibility changes should preserve keyboard operation, visible focus, meaningful heading structure, sufficient contrast, and reduced-motion preferences. Automated checks are useful but do not replace manual keyboard and screen-reader testing.

