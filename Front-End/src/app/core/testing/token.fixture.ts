/**
 * Test-only helpers for building unsigned JWTs. `AuthService` only decodes
 * the payload (the API is responsible for real signature validation), so a
 * structurally valid three-part token is enough to exercise the client.
 */
export function base64UrlJson(value: unknown): string {
  return btoa(JSON.stringify(value))
    .replace(/\+/g, '-')
    .replace(/\//g, '_')
    .replace(/=+$/, '');
}

export interface TestTokenClaims {
  sub?: string;
  domain_user_id?: string;
  email?: string;
  username?: string;
  role?: string;
  exp?: number;
}

export function makeTestToken(claims: TestTokenClaims = {}): string {
  const payload: TestTokenClaims = {
    sub: 'identity-1',
    domain_user_id: 'user-1',
    email: 'admin@slfms.test',
    username: 'admin',
    role: 'Admin',
    exp: Math.floor(Date.now() / 1000) + 900,
    ...claims
  };

  return `${base64UrlJson({ alg: 'none', typ: 'JWT' })}.${base64UrlJson(payload)}.signature`;
}

export const ACCESS_TOKEN_KEY = 'slfms_access_token';
export const REFRESH_TOKEN_KEY = 'slfms_refresh_token';
