// Shared fetch wrapper for the Page Inspector Management API.
// getOpenApiConfiguration() is available in Umbraco 17, 18 and 19. Umbraco 19 authenticates with
// a cookie only: token() returns undefined there and the Authorization header is omitted.
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';

const BASE = '/umbraco/management/api/v1/page-inspector';

let setAuth;
const authReady = new Promise((resolve) => { setAuth = resolve; });

/** Call once from the entry point with its host element. */
export function initApi(host) {
  host.consumeContext(UMB_AUTH_CONTEXT, (auth) => {
    if (auth) setAuth(auth);
  });
}

export async function apiFetch(path, options = {}) {
  const config = (await authReady).getOpenApiConfiguration();
  const token = typeof config.token === 'function' ? await config.token() : config.token;
  const headers = { Accept: 'application/json', ...options.headers };
  if (token) headers.Authorization = `Bearer ${token}`;

  return fetch(`${config.base || ''}${BASE}${path}`, {
    ...options,
    headers,
    credentials: config.credentials || 'include'
  });
}
