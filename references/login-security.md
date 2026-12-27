# Login and security

Use this pattern when the backend owns sign-in. Confirm the clients, identity provider, session lifetime, tenant model, and hosting boundary before choosing the project-specific settings. For a project with an external identity provider, validate its access tokens in the API and use its supported refresh and revocation flow.

## Issue, validate, and revoke credentials

- Organize `Application/Features/Authentication` into `Login`, `RefreshToken`, `Logout`, and `Me` slices. Let Presentation handle routes, cookies, and JWT validation. Keep credential issuance, session persistence, and token rotation in Infrastructure behind Application contracts. Store user, session, refresh-token, and rate-limit records through the normal entity, EF Core mapping, DBML, and migration workflow.
- Sign-in verifies credentials and opens a session. Refresh authenticates with the refresh credential and issues a new token pair without requiring a still-valid access token. Logout and the current-user endpoint authenticate with the access token. Accept refresh credentials only for session renewal.
- On sign-in, validate bounded input and apply login limits before expensive password verification. Use a maintained password hasher such as ASP.NET Core Identity's `PasswordHasher<TUser>`. Keep unknown-account, incorrect-password, and inactive-account responses generic. The reference flow runs a dummy hash check for missing accounts and upgrades stored hashes after successful verification when the hasher requests it.
- Issue a short-lived signed JWT access token and an opaque refresh credential generated with a cryptographically secure random source. Store only the refresh token digest and session metadata. Give sessions an absolute expiry and an inactivity deadline, and cap token expiry at the applicable session deadline. Keep password hashes and signing keys server-side. Deliver tokens only through their intended channels, and keep credentials out of URLs and logs.
- Configure JWT bearer authentication to validate the signature, permitted algorithms, issuer, audience, and lifetime. Require authentication by default and opt specific endpoints into anonymous access. For server-managed sessions, check session status and current account eligibility on protected requests, then check permission and tenant ownership for the requested resource. Keep signing configuration and session state consistent across replicas. [ASP.NET Core JWT bearer guidance](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication)
- Rotate refresh credentials in one database transaction. Lock or atomically serialize the session and token records, verify account and session eligibility, consume the presented credential, and persist its replacement before returning it. Keep consumed-token records while the session can still be used so a repeated credential can revoke the affected session. Revoke the session and its refresh credentials on logout or an account change that invalidates access. Clear the browser cookie on logout or a rejected refresh. Clean up expired records in bounded batches. [RFC 9700 refresh-token guidance](https://www.rfc-editor.org/rfc/rfc9700.html#section-4.14.2)

**Why.** The reference design combines a short-lived access credential with durable session checks. A revoked or expired session loses access, and a refresh credential can be consumed only once.

## Protect the browser flow from CSRF

- Use a same-origin HTTPS browser deployment when practical. Return the access token and its expiry in the response body. Keep the access token in browser memory and send it as `Authorization: Bearer` on protected API requests. Deliver the refresh credential only in a host-only cookie with `HttpOnly`, `Secure`, `SameSite=Strict`, and an auth-specific path such as `/api/auth`. Use the same cookie path when deleting it.
- Make login, refresh, and logout `POST` operations. For the browser API pattern, require a custom client header on all three endpoints and require JSON for the login body. A browser's cross-origin request with that header requires CORS preflight. If an approved browser app uses a separate HTTPS origin on the same site, allow that exact origin and only the required methods and headers in credentialed CORS. For a different browser model or additional cookie-authenticated writes, define the CSRF guard explicitly, such as framework antiforgery tokens or server-side validation of the source origin. [OWASP CSRF Prevention Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Cross-Site_Request_Forgery_Prevention_Cheat_Sheet.html)
- Require HTTPS on credential endpoints, use `Cache-Control: no-store` on credential responses, and accept forwarded scheme and IP headers only from configured trusted proxies. Coordinate browser refresh so requests and tabs sharing a cookie use one refresh at a time. If the outcome of a refresh request is uncertain, sign in again so the client does not replay a potentially consumed credential.

**Why.** Cookie scope limits where the refresh credential is sent. The required header and narrowly configured CORS policy protect the browser's state-changing auth endpoints. Coordinated refresh avoids treating a concurrent legitimate request as credential reuse.

## Bound login abuse and plan for DDoS

- Apply configurable global and client-network limits to login and refresh and a per-account limit to login. Normalize the account key consistently. Share counters in PostgreSQL or another approved shared store, with atomic updates and expiry so all replicas observe the same limits. Run the network and global checks before expensive authentication work and return `429 Too Many Requests` with `Retry-After` when a limit is reached.
- Bound request size, processing time, and concurrency on expensive endpoints. Clean up expired counters in batches and monitor throttled requests, authentication failures, and shared database capacity without logging credentials or raw account identifiers.
- For public deployments, define upstream DDoS mitigation with the hosting provider and configure HTTP traffic filtering and rate limits at a gateway or WAF as appropriate. Route public traffic through that protection and restrict direct access to the origin. Application throttling protects password verification and other backend resources. Upstream mitigation handles traffic volume before it reaches the API. [ASP.NET Core rate limiting and DDoS guidance](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit#prevent-ddos-attacks) · [Application-layer DDoS protection](https://learn.microsoft.com/en-us/azure/web-application-firewall/application-ddos-protection)

**Why.** Shared limits make throttling effective across replicas. Edge protection is needed because the application can only limit requests after traffic reaches it.

## Values the reference implementation uses

These are **examples** of bounded, configurable settings. Confirm each with the project owner.

| Setting | Example | Startup validation |
| --- | --- | --- |
| Access token lifetime | 5 minutes, HMAC SHA-256, zero clock skew, inbound claim mapping off | Between 1 second and 15 minutes |
| Session absolute lifetime / inactivity / refresh token | 7 days / 1 day / 1 day | Positive, and within the absolute lifetime |
| Login limits per minute: global / network / account | 300 / 30 / 8 | Positive and ordered, window at most 15 minutes |
| Signing key | Base64, at least 32 bytes, from secrets | Checked before the host starts |

The browser client header is `X-App-Client: 1` in the bundled frontend templates, the refresh cookie uses the `__Secure-` prefix, and credential endpoints run a small middleware that sets `Cache-Control: no-store` and `X-Content-Type-Options: nosniff` and applies the limits before authentication. Keep the header name identical in the backend, the client, and the CORS allow list.

## Confirm the flow for non-browser clients

The API rule is that bearer authentication works for every client. The reference implementation, however, delivers the refresh token **only** as a cookie and requires the client header over HTTPS. A native client can keep a cookie in secure platform storage and send the same header, but no body-based token flow exists. Before adding a mobile client, ask the user whether to reuse the cookie flow or to specify a second transport with its own storage, rotation, and revocation rules. Do not add one silently.

## Verify the behavior

Use the project's integration test host and real PostgreSQL to verify successful sign-in and refresh, generic credential failures, invalid or expired access tokens, expiry and revocation, concurrent refresh, refresh reuse, and cross-tenant authorization where applicable. Verify cookie flags and scope, required-header enforcement, CORS behavior for allowed and denied origins, and response cache headers. Confirm `429` and `Retry-After` under configured limits and that independent application instances share the budget. Verify deployment-side DDoS and origin protections separately from the application tests.
