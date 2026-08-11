# APS Viewer + Forma Explorer (.NET)

![platforms](https://img.shields.io/badge/platform-windows%20%7C%20osx%20%7C%20linux-lightgray.svg)
[![.net](https://img.shields.io/badge/net-10.0-blue.svg)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
[![license](https://img.shields.io/:license-mit-green.svg)](https://opensource.org/licenses/MIT)

An [Autodesk Platform Services](https://aps.autodesk.com/) application derived from [Hubs Browser](https://get-started.aps.autodesk.com/tutorials/hubs-browser/) and
[Simple Viewer](https://tutorials.autodesk.io/tutorials/simple-viewer/) tutorials that has incorporated an ai chat box. It uses 3-legged (user) auth with cookie-based tokens
and talks to the APS REST APIs directly over `HttpClient`.

## Features

- **AI Assistant** — natural language chat to navigate hubs, projects, files, and access hub-level data.
  Ask "Show me parameters" or "Load the Design project" and the AI executes the navigation and
  displays the result.
- **Model viewer** — browse your Data Management hubs → projects → folders and view files
  **directly** in the APS Viewer. Forma/BIM 360 files are auto-translated by the platform, so the
  app loads them by URL-safe base64-encoding the version URN (no OSS upload / manual translation).
- **Hub-level data** — view account parameters, webhooks configuration, and buckets for each hub.
- **OSS buckets** — create/list/delete buckets, upload a model into a bucket, translate it, and view it.
- **Forma Issues** — list, create, and edit issues per project.
- **Issue webhooks** — register `issue.created` / `issue.updated` hooks; received events are saved
  to a log file and shown in the UI.
- **Forma modules** (read) — project users (+ add user), review workflows, forms, sheets, and photos.

## Development

### Prerequisites

- [APS credentials](https://aps.autodesk.com/en/docs/oauth/v2/tutorials/create-app) (a Client ID + Secret)
- [OpenAI API Key](https://platform.openai.com/api-keys)
- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download)
- For the Forma features (Issues, webhooks, users, reviews, forms, sheets, photos, parameters):
  the app's **Client ID must be provisioned as a Custom Integration** in
  **Forma Account Admin → Settings → Custom Integrations**.

### Configuration

Add your credentials via environment variables or a local `appsettings.json`:

```json
{
  "APS_CLIENT_ID": "<your-client-id>",
  "APS_CLIENT_SECRET": "<your-client-secret>",
  "APS_CALLBACK_URI": "http://localhost:8080/api/auth/callback",
  "APS_DEFAULT_REGION": "US",
  "OPENAI_API_KEY": "<your-openai-api-key>"
}
```

The APS callback URI must match your registered OAuth redirect URI. Supported regions: `US`, `EU`, `APAC`.

### Run

```
dotnet restore
dotnet run --launch-profile aps_simple_project_broswer_viewer_dotnet
```

Then open http://localhost:8080 and sign in with Autodesk.

### AI Assistant

The app includes an AI chat assistant (⚙️ icon in the bottom right) that helps you navigate and explore:

```
"Show me projects in my hub"
"Load the Design project"
"Show me parameters"
"Display webhooks"
"Show buckets"
"Expand the designs folder"
```

The assistant understands natural language and executes navigation actions automatically. It requires
an `OPENAI_API_KEY` environment variable set to a valid OpenAI API key (uses `gpt-4o-mini` model).

> After pulling changes that add OAuth scopes (the Forma modules need `account:read`/`account:write`),
> **sign out and back in** so the new scopes are consented.

### Issue webhooks (extra setup)

APS can only deliver webhooks to a **public HTTPS URL**, so for local testing:

1. Start a tunnel, e.g. `ngrok http 8080`.
2. Set `APS_WEBHOOK_CALLBACK_URL` to the tunnel base (e.g. `https://abc123.ngrok.app`) and restart.
3. Open a project and click **Register Webhooks** (requires **Project Admin** permission).

Received events are appended to `logs/webhook-events.log` (override with `APS_WEBHOOK_LOG_PATH`) and
shown under **Issue Webhooks → Received Events**. Optionally set `APS_WEBHOOK_SECRET` to enable
signature verification.

## Overview

The app provides a complete interface for browsing your Autodesk cloud data and managing projects, models, and issues. Use the AI Assistant in the bottom right to navigate naturally, or browse manually through the sidebar navigation.

![APS Viewer](thumbnail.png)

## Troubleshooting

- **401 in the app** — your session expired or you're not signed in; sign in again.
- **403 from Forma endpoints** — the Client ID isn't provisioned as a Custom Integration, or your user
  lacks permission on that project.
- **Missing scopes** — sign out/in after scope changes.
- **Dev-certs errors** — see the [self-signed certificates guide](https://docs.microsoft.com/en-us/dotnet/core/additional-tools/self-signed-certificates-guide) (`--trust` on macOS/Windows).

For anything else, contact https://aps.autodesk.com/get-help.

## License

This sample is licensed under the terms of the [MIT License](http://opensource.org/licenses/MIT).
See the [LICENSE](LICENSE) file for details.
