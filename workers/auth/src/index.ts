import { neon } from "@neondatabase/serverless";

export interface Env {
  DATABASE_URL?: string;
  DISCORD_CLIENT_ID: string;
  DISCORD_CLIENT_SECRET?: string;
  GOOGLE_CLIENT_ID: string;
  GOOGLE_CLIENT_SECRET?: string;
  DEV_MODE_HANDICAP?: string;
  JWT_SECRET?: string;
}

const CORS_HEADERS: Record<string, string> = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type, Authorization, apikey",
};

function json(data: unknown, status = 200): Response {
  return new Response(JSON.stringify(data), {
    status,
    headers: {
      "Content-Type": "application/json",
      ...CORS_HEADERS,
    },
  });
}

function makeDevSession(provider: "discord" | "google" | "otp", id: string, email: string, username: string) {
  const now = Math.floor(Date.now() / 1000);
  const expiresIn = 3600;
  return {
    access_token: `dev_${provider}_${crypto.randomUUID()}`,
    refresh_token: `dev_rt_${provider}_${crypto.randomUUID()}`,
    token_type: "bearer",
    expires_in: expiresIn,
    expires_at: now + expiresIn,
    user: {
      id,
      email,
      name: username,
      user_metadata: {
        provider,
        full_name: username,
        user_name: username,
        avatar_url: null,
      },
    },
  };
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const url = new URL(request.url);
    const { pathname, searchParams } = url;
    const isDevHandicap = env.DEV_MODE_HANDICAP === "true";

    console.log(JSON.stringify({ event: "request", method: request.method, path: pathname }));

    if (pathname === "/" && request.method === "GET") {
      return json({
        service: "datajackui-auth-worker",
        status: "ok",
        dev_mode_handicap: isDevHandicap,
      });
    }

    if (pathname === "/favicon.ico" && request.method === "GET") {
      return new Response(null, { status: 204 });
    }

    // =========================================================================
    // 1. AUTH & SESSION ROUTES
    // =========================================================================

    if (pathname === "/api/config" && request.method === "GET") {
      return json({
        client_id: env.DISCORD_CLIENT_ID,
      });
    }

    if (pathname === "/api/verify" && request.method === "POST") {
      const authHeader = request.headers.get("Authorization");
      const body = (await request.json().catch(() => ({}))) as {
        access_token?: string;
        discord_id?: string;
        user_id?: string;
        provider?: string;
      };
      const token = body.access_token || authHeader?.replace(/^Bearer\s+/i, "") || "";
      if (!token) {
        return json({ ok: false, error: "Missing access token" }, 401);
      }

      const provider = (body.provider ?? "discord").toLowerCase();
      if (provider === "google") {
        const gRes = await fetch("https://www.googleapis.com/oauth2/v2/userinfo", {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (!gRes.ok) {
          return json({ ok: false, error: "Invalid Google access token" }, 401);
        }
        const gUser = (await gRes.json()) as { id?: string; email?: string };
        if (body.user_id && gUser.id && gUser.id !== body.user_id) {
          return json({ ok: false, error: "Google user mismatch" }, 401);
        }
        return json({ ok: true, provider: "google", user_id: gUser.id ?? null });
      }

      const dRes = await fetch("https://discord.com/api/users/@me", {
        headers: { Authorization: `Bearer ${token}` },
      });
      if (!dRes.ok) {
        return json({ ok: false, error: "Invalid Discord access token" }, 401);
      }
      const dUser = (await dRes.json()) as { id?: string; username?: string };
      if (body.discord_id && dUser.id && dUser.id !== body.discord_id) {
        return json({ ok: false, error: "Discord user mismatch" }, 401);
      }
      return json({ ok: true, provider: "discord", discord_id: dUser.id ?? null });
    }

    if (pathname === "/api/login" && request.method === "POST") {
      const body = (await request.json().catch(() => ({}))) as {
        code?: string;
        redirect_uri?: string;
      };
      if (!body.code) {
        return json({ error: "Missing authorization code" }, 400);
      }

      if (env.DISCORD_CLIENT_SECRET) {
        const form = new URLSearchParams({
          client_id: env.DISCORD_CLIENT_ID,
          client_secret: env.DISCORD_CLIENT_SECRET,
          grant_type: "authorization_code",
          code: body.code,
          redirect_uri: body.redirect_uri ?? "http://localhost:53789/callback",
        });
        const tokenRes = await fetch("https://discord.com/api/oauth2/token", {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: form,
        });
        if (!tokenRes.ok) {
          const text = await tokenRes.text();
          return json({ error: `Discord token exchange failed: ${text}` }, tokenRes.status);
        }
        const tokenData = (await tokenRes.json()) as {
          access_token: string;
          refresh_token: string;
          expires_in: number;
        };
        const userRes = await fetch("https://discord.com/api/users/@me", {
          headers: { Authorization: `Bearer ${tokenData.access_token}` },
        });
        const discordUser = (await userRes.json()) as {
          id: string;
          username: string;
          global_name?: string;
          avatar?: string;
        };
        const avatarUrl = discordUser.avatar
          ? `https://cdn.discordapp.com/avatars/${discordUser.id}/${discordUser.avatar}.png`
          : null;
        return json({
          access_token: tokenData.access_token,
          refresh_token: tokenData.refresh_token,
          expires_in: tokenData.expires_in,
          token_type: "bearer",
          user: {
            id: discordUser.id,
            email: `${discordUser.id}@auth.netrunnergames.workers.dev`,
            user_metadata: {
              provider: "discord",
              provider_id: discordUser.id,
              sub: discordUser.id,
              user_name: discordUser.username,
              full_name: discordUser.global_name ?? discordUser.username,
              avatar_url: avatarUrl,
            },
          },
        });
      }

      if (isDevHandicap) {
        return json(
          makeDevSession("discord", "000000000000000000", "dev@auth.netrunnergames.workers.dev", "DevUser"),
        );
      }
      return json({ error: "DISCORD_CLIENT_SECRET is not configured" }, 500);
    }

    if (pathname === "/api/entitlements" && request.method === "GET") {
      const discordId = searchParams.get("discord_id") ?? "";
      const ipAddress = request.headers.get("CF-Connecting-IP") ?? "";

      if (env.DATABASE_URL && discordId) {
        const sql = neon(env.DATABASE_URL);
        const rows = (await sql`
          SELECT * FROM public.user_entitlements WHERE discord_id = ${discordId} LIMIT 1
        `) as Record<string, unknown>[];
        const row = rows[0];

        if (row) {
          const allowedRaw = row.allowed_appids;
          const guildsRaw = row.guild_ids;
          return json({
            discord_id: String(row.discord_id ?? discordId),
            ip_address: String(row.ip_address ?? ipAddress),
            is_banned: Boolean(row.is_banned),
            is_owner: Boolean(row.is_owner),
            tier: String(row.tier ?? "single"),
            allowed_appids: Array.isArray(allowedRaw)
              ? allowedRaw
              : typeof allowedRaw === "string"
                ? JSON.parse(allowedRaw || "[]")
                : [],
            guild_ids: Array.isArray(guildsRaw)
              ? guildsRaw
              : typeof guildsRaw === "string"
                ? JSON.parse(guildsRaw || "[]")
                : [],
          });
        }
      }

      // HANDICAP: returns default single-tier entitlement when DATABASE_URL isn't set or user has no row yet
      return json({
        discord_id: discordId,
        ip_address: ipAddress,
        is_banned: false,
        is_owner: false,
        tier: "single",
        allowed_appids: [],
        guild_ids: [],
      });
    }

    if (pathname === "/api/auth/otp/verify" && request.method === "POST") {
      return json({ error: "OTP login has been retired. Please sign in with Discord or Google." }, 410);
    }

    if (pathname === "/api/auth/google/exchange" && request.method === "POST") {
      const body = (await request.json().catch(() => ({}))) as {
        client_id?: string;
        code?: string;
        code_verifier?: string;
        redirect_uri?: string;
      };
      if (!body.code || !body.code_verifier || !body.redirect_uri) {
        return json({ error: "Missing code, code_verifier, or redirect_uri" }, 400);
      }
      if (env.GOOGLE_CLIENT_SECRET) {
        const form = new URLSearchParams({
          client_id: body.client_id ?? env.GOOGLE_CLIENT_ID,
          client_secret: env.GOOGLE_CLIENT_SECRET,
          code: body.code,
          code_verifier: body.code_verifier,
          redirect_uri: body.redirect_uri,
          grant_type: "authorization_code",
        });
        const tokenRes = await fetch("https://oauth2.googleapis.com/token", {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: form,
        });
        const tokenJson = (await tokenRes.json()) as Record<string, unknown>;
        if (!tokenRes.ok) {
          return json(tokenJson, tokenRes.status);
        }
        return json(tokenJson);
      }
      if (isDevHandicap) {
        return json(
          makeDevSession("google", "dev-google-id", "dev@example.com", "GoogleDevUser"),
        );
      }
      return json({ error: "GOOGLE_CLIENT_SECRET is not configured" }, 500);
    }

    if (pathname === "/api/auth/google/refresh" && request.method === "POST") {
      const body = (await request.json().catch(() => ({}))) as {
        client_id?: string;
        refresh_token?: string;
      };
      if (!body.refresh_token) {
        return json({ error: "Missing refresh_token" }, 400);
      }
      if (env.GOOGLE_CLIENT_SECRET) {
        const form = new URLSearchParams({
          client_id: body.client_id ?? env.GOOGLE_CLIENT_ID,
          client_secret: env.GOOGLE_CLIENT_SECRET,
          refresh_token: body.refresh_token,
          grant_type: "refresh_token",
        });
        const tokenRes = await fetch("https://oauth2.googleapis.com/token", {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: form,
        });
        const tokenJson = (await tokenRes.json()) as Record<string, unknown>;
        return json(tokenJson, tokenRes.status);
      }
      if (isDevHandicap) {
        return json({
          access_token: `dev_google_${crypto.randomUUID()}`,
          refresh_token: body.refresh_token,
          expires_in: 3600,
        });
      }
      return json({ error: "GOOGLE_CLIENT_SECRET is not configured" }, 500);
    }

    if (pathname === "/auth/v1/token" && request.method === "POST") {
      const grantType = searchParams.get("grant_type");
      const body = (await request.json().catch(() => ({}))) as {
        refresh_token?: string;
        auth_code?: string;
      };

      if (grantType === "refresh_token" && body.refresh_token && env.DISCORD_CLIENT_SECRET) {
        const form = new URLSearchParams({
          client_id: env.DISCORD_CLIENT_ID,
          client_secret: env.DISCORD_CLIENT_SECRET,
          grant_type: "refresh_token",
          refresh_token: body.refresh_token,
        });
        const tokenRes = await fetch("https://discord.com/api/oauth2/token", {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: form,
        });
        if (!tokenRes.ok) {
          const text = await tokenRes.text();
          return json({ error: `Discord refresh failed: ${text}` }, tokenRes.status);
        }
        const tokenData = (await tokenRes.json()) as {
          access_token: string;
          refresh_token: string;
          expires_in: number;
        };
        const userRes = await fetch("https://discord.com/api/users/@me", {
          headers: { Authorization: `Bearer ${tokenData.access_token}` },
        });
        const discordUser = (await userRes.json()) as {
          id: string;
          username: string;
          global_name?: string;
          avatar?: string;
        };
        const avatarUrl = discordUser.avatar
          ? `https://cdn.discordapp.com/avatars/${discordUser.id}/${discordUser.avatar}.png`
          : null;
        return json({
          access_token: tokenData.access_token,
          refresh_token: tokenData.refresh_token,
          expires_in: tokenData.expires_in,
          token_type: "bearer",
          user: {
            id: discordUser.id,
            email: `${discordUser.id}@auth.netrunnergames.workers.dev`,
            user_metadata: {
              provider: "discord",
              provider_id: discordUser.id,
              sub: discordUser.id,
              user_name: discordUser.username,
              full_name: discordUser.global_name ?? discordUser.username,
              avatar_url: avatarUrl,
            },
          },
        });
      }

      if (isDevHandicap && (grantType === "pkce" || grantType === "refresh_token")) {
        return json(
          makeDevSession("discord", "000000000000000000", "dev@auth.netrunnergames.workers.dev", "DevUser"),
        );
      }
      return json({ error: `Unsupported or incomplete grant_type: ${grantType}` }, 400);
    }

    if (pathname === "/rest/v1/user_downloads" && (request.method === "GET" || request.method === "HEAD")) {
      // HANDICAP: no user_downloads table found in neondb screenshot yet
      const contentRange = "*/0";
      if (request.method === "HEAD") {
        return new Response(null, {
          status: 200,
          headers: { ...CORS_HEADERS, "Content-Range": contentRange },
        });
      }
      return new Response(JSON.stringify([]), {
        status: 200,
        headers: {
          "Content-Type": "application/json",
          "Content-Range": contentRange,
          ...CORS_HEADERS,
        },
      });
    }

    // =========================================================================
    // 2. HANDICAPPED NON-AUTH ROUTES (to be moved to dedicated workers later)
    // =========================================================================

    if (pathname === "/api/game-fallback" && request.method === "GET") {
      const appId = (searchParams.get("appid") ?? "").trim();
      if (!/^\d+$/.test(appId)) {
        return json({ error: "Invalid appid" }, 400);
      }

      try {
        const steamRes = await fetch(
          `https://store.steampowered.com/api/appdetails?appids=${appId}&cc=us&l=english`,
          { headers: { "User-Agent": "DataJackUI/2.0" } },
        );
        if (steamRes.ok) {
          const payload = (await steamRes.json()) as Record<
            string,
            { success?: boolean; data?: { name?: string; header_image?: string; short_description?: string } }
          >;
          const entry = payload[appId];
          if (entry?.success && entry.data) {
            return json({
              appid: Number(appId),
              name: entry.data.name ?? "",
              header_image: entry.data.header_image ?? `https://cdn.akamai.steamstatic.com/steam/apps/${appId}/header.jpg`,
              short_description: entry.data.short_description ?? "",
            });
          }
        }
      } catch {
        // fall through to CDN header URL fallback
      }

      return json({
        appid: Number(appId),
        name: "",
        header_image: `https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/${appId}/header.jpg`,
        short_description: "",
      });
    }

    if (pathname === "/api/denuvo/list" || pathname === "/api/online-fix/list" || pathname === "/api/fixes/list" || pathname === "/api/game-fixes") {
      // HANDICAP
      return json({ items: [], fixes: [], games: [], handicap: true });
    }

    if (pathname.startsWith("/api/ryuu/") || pathname.startsWith("/api/depotbox/") || pathname === "/api/manifest/download") {
      // HANDICAP
      return json({ error: "Upstream proxy not implemented yet", handicap: true }, 501);
    }

    return json({ error: "Not found", path: pathname }, 404);
  },
};
