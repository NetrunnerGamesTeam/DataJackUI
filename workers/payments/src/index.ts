import { neon } from "@neondatabase/serverless";

export interface Env {
  DATABASE_URL?: string;
}

const CORS_HEADERS: Record<string, string> = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type, Authorization",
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

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const url = new URL(request.url);
    const { pathname, searchParams } = url;

    console.log(JSON.stringify({ event: "request", method: request.method, path: pathname }));

    if (pathname === "/" && request.method === "GET") {
      return json({ service: "datajackui-payments-worker", status: "ok" });
    }

    if (pathname === "/favicon.ico" && request.method === "GET") {
      return new Response(null, { status: 204 });
    }

    if (pathname === "/api/payment/check" && request.method === "GET") {
      const discordId = searchParams.get("discord_id") ?? "";
      const appId = Number(searchParams.get("appid") ?? "0");
      if (env.DATABASE_URL && discordId && appId > 0) {
        const sql = neon(env.DATABASE_URL);
        const rows = (await sql`
          SELECT is_banned, is_owner, tier, allowed_appids
          FROM public.user_entitlements
          WHERE discord_id = ${discordId}
          LIMIT 1
        `) as Record<string, unknown>[];
        const ent = rows[0];
        if (ent && !ent.is_banned) {
          const tier = String(ent.tier ?? "single").toLowerCase();
          if (ent.is_owner || tier === "premium" || tier === "owner") {
            return json({ unlocked: true });
          }
          const allowedRaw = ent.allowed_appids;
          const allowed = Array.isArray(allowedRaw)
            ? allowedRaw.map(Number)
            : typeof allowedRaw === "string"
              ? (JSON.parse(allowedRaw || "[]") as number[])
              : [];
          if (allowed.includes(appId)) {
            return json({ unlocked: true });
          }
        }
        return json({ unlocked: false });
      }
      // HANDICAP: returns unlocked: false until DATABASE_URL is set on this worker
      return json({ unlocked: false, handicap: true });
    }

    if (pathname === "/api/payment/verify" && request.method === "POST") {
      const body = (await request.json().catch(() => ({}))) as {
        discord_id?: string;
        appid?: number;
        utr?: string;
        amount?: number;
        is_denuvo?: boolean;
        referral_code?: string;
      };
      const cleanUtr = (body.utr ?? "").trim();
      if (!/^\d{12}$/.test(cleanUtr)) {
        return json({ error: "Please enter a valid 12-digit UPI Reference / UTR number." }, 400);
      }
      if (!body.referral_code?.trim()) {
        return json({ error: "Please select your Provider." }, 400);
      }
      // HANDICAP: needs UPI verification backend + DB write
      return json({ error: "Payment verification backend is not configured yet.", handicap: true }, 501);
    }

    return json({ error: "Not found", path: pathname }, 404);
  },
};
