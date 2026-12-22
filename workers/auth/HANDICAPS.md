# Auth Worker Handicaps

These routes in `src/index.ts` are currently stubbed so the desktop app runs cleanly while each backend is rebuilt:

- `POST /api/verify` — accepts any non-empty token when `DEV_MODE_HANDICAP=true` (needs Discord guild check + JWT verification)
- `POST /api/login` — falls back to a dev session when `DISCORD_CLIENT_SECRET` is not set
- `GET /api/entitlements` — returns static free tier (`daily_limit: 25`, `downloads_today: 0`)
- ~~`POST /api/auth/otp/verify`~~ — retired (now returns `410 Gone`)
- `POST /api/auth/google/exchange` & `/api/auth/google/refresh` — fall back to dev sessions when `GOOGLE_CLIENT_SECRET` is not set
- `POST /auth/v1/token` (`pkce`, `refresh_token`) — returns dev session when `DEV_MODE_HANDICAP=true`
- `GET /rest/v1/user_downloads` — returns `[]`
- `GET /api/payment/check` & `POST /api/payment/verify` — returns `{ unlocked: false, handicap: true }` / validates 12-digit UTR & returns `501` until D1/DB store is wired
- ~~`GET /api/game-fallback`~~ — implemented (fetches Steam `appdetails` with Steam CDN `header.jpg` fallback)
- `GET /api/denuvo/list`, `/api/online-fix/list`, `/api/fixes/list`, `/api/game-fixes` — returns empty arrays
- `/api/ryuu/*`, `/api/depotbox/*`, `/api/manifest/download` — returns `501`
