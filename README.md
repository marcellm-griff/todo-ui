# Todo UI — Coolify Demo

Blazor Server (.NET 8) frontend that consumes an external Todo REST API. Built as a
lightweight demo app for showing off a [Coolify](https://coolify.io) deployment: it
displays which `API_BASE_URL` it's configured with, and shows a live green/red health
indicator so you can visibly kill/restore the backend during a demo.

## Environment variables

| Variable       | Required | Default (local dev)     | Description                                                                 |
|----------------|----------|--------------------------|-------------------------------------------------------------------------------|
| `API_BASE_URL` | No       | `http://localhost:5000`  | Base URL of the backend Todo API. Always wins over `appsettings.json` when set. |

The app expects the backend to expose:

- `GET    /api/todos`
- `POST   /api/todos`       — body: `{ "title": string, "isDone": bool }`
- `PUT    /api/todos/{id}`  — body: `{ "title": string, "isDone": bool }`
- `DELETE /api/todos/{id}`
- `GET    /health`

## Webhook chat panels

The app itself also exposes a webhook receiver at `POST /webhook` on the same port
(8080 in Docker). Anything posted to it shows up instantly — no page refresh — as a
chat message in the panel on the right side of the UI (Blazor Server pushes it over the
existing SignalR connection), newest message on top. This is a handy live demo of "the
app reacting to something happening in Coolify/CI/webhooks in real time."

It understands a few request body shapes, most specific first:

- **Coolify's own notification webhook format** (`{ "success": bool, "event": "...",
  "message": "...", "project": "...", "environment": "...", "application_name": "...",
  "fqdn"/"deployment_url"/... }` — see
  [Coolify's webhook payload docs](https://coolify.io/docs/knowledge-base/webhook-payloads))
  renders as a ✅/❌ status line plus a small field grid (Project / Environment / Name /
  URL / Deployment logs / …), colored green or red to match `success`. Point a Coolify
  "Webhook" notification channel straight at `https://<your-domain>/webhook` to see
  deployments show up live, with the same level of detail Coolify's Discord integration
  gives you.
- Simple JSON with a `message`/`text`/`content` field (optionally
  `sender`/`from`/`user`/`name`) renders as `sender: message`.
- Any other JSON object is shown as a field grid of its top-level properties.
- Plain text is shown as-is.

```bash
curl -X POST http://localhost:8080/webhook \
  -H "Content-Type: application/json" \
  -d '{"success": true, "event": "deployment_success", "message": "New version successfully deployed", "project": "Demo", "environment": "production", "application_name": "todo-ui"}'
```

Messages are kept in memory only (last 100), broadcast to every connected browser tab,
and reset on app restart — this is a demo feature with no auth or persistence, not
meant for production webhook handling.

## Running locally

```bash
dotnet restore
dotnet run
```

The app starts on the default Kestrel URL (see console output) and calls whatever
`API_BASE_URL` is set to, falling back to `http://localhost:5000` if unset:

```bash
API_BASE_URL="http://localhost:5000" dotnet run
```

## Running with Docker

```bash
docker build -t todo-ui .
docker run -p 8080:8080 -e API_BASE_URL="http://host.docker.internal:5000" todo-ui
```

Then open `http://localhost:8080`.

## Running with docker-compose (UI + API together)

[`docker-compose.yml`](docker-compose.yml) starts this UI alongside a local `todo-api`
container on a shared bridge network, with `API_BASE_URL` pointing at the API by its
container/service name (`http://todo-api:5000`) — the same pattern Coolify uses to wire
internal services together:

```bash
docker compose up --build
```

Adjust the `todo-api` service's `build.context` (or swap it for a prebuilt `image:`) to
point at your actual backend checkout.

## Deploying on Coolify

1. Point Coolify at this repository — it will detect and build the `Dockerfile`.
2. Set the `API_BASE_URL` environment variable in the Coolify app settings to the
   internal network address of your Todo API service (e.g. `http://todo-api:5000` if
   both apps live on the same Coolify project network).
3. The container listens on plain HTTP on port `8080`
   (`EXPOSE 8080` / `ASPNETCORE_URLS=http://+:8080`). It never redirects to HTTPS and
   sets no HSTS headers — TLS is expected to be terminated in front of it.
4. During the demo: stop/start the backend service in Coolify and watch the health dot
   in the UI header flip between green and red.

### Using a Cloudflare Tunnel in front (avoiding 502s)

If you expose the app through a `cloudflared` tunnel, Cloudflare terminates TLS at its
edge and the tunnel forwards plain **HTTP** to the origin — this container only ever
speaks HTTP on 8080, which matches that. A `502 Bad Gateway` from Cloudflare almost
always means something in the chain is trying to speak HTTPS to an origin that only
serves HTTP (a scheme mismatch), not an app bug. Check, in this order:

1. **Cloudflare Tunnel public hostname → Service URL**: must be `http://...`, not
   `https://...`. In the Zero Trust dashboard (or your tunnel's `config.yml` ingress
   rule), the service should point at `http://<host-or-container>:8080` (or whatever
   port Coolify published), never `https://`.
2. **Coolify's own domain/proxy setting for this app**: if you also assign a Coolify
   domain with "Force HTTPS" enabled, Coolify's Traefik will expect to terminate TLS
   itself (via Let's Encrypt) — which conflicts with a tunnel that's already doing TLS
   termination upstream. Either point the tunnel directly at the container's internal
   address/port (bypassing Traefik), or turn off "Force HTTPS" on the Coolify service
   so Traefik also just proxies plain HTTP.
3. **Container health**: a 502 can also simply mean the container isn't running/isn't
   ready yet — check Coolify's deployment logs and confirm the container is up before
   chasing scheme issues.
