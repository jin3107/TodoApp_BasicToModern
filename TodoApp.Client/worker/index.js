// Mirrors nginx.conf: /authentication, /reports, /todo-items and /todo-lists are both
// SPA routes and API prefixes. Page loads send Accept: text/html and get the SPA;
// everything else (axios calls) is proxied to the API so the browser stays
// same-origin and the SameSite=Strict auth cookies keep working.
export default {
  async fetch(request, env) {
    const accept = request.headers.get("accept") || "";
    if (request.method === "GET" && accept.includes("text/html")) {
      return env.ASSETS.fetch(request);
    }

    const url = new URL(request.url);
    const target = new URL(env.API_ORIGIN);
    url.protocol = target.protocol;
    url.host = target.host;
    return fetch(new Request(url, request));
  },
};
