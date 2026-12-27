import { ApiError } from '@/services/api/api-client'

import type { LoginRequest } from '../schemas/login.schema'
import {
  type AccessCredential,
  currentUser,
  login,
  logout,
  refresh,
} from './auth.api'

// Only a non-secret revision is shared. Credentials stay in memory or in the HttpOnly cookie.
export const sessionRevisionKey = 'app.session-revision'
const sessionLock = 'app.auth-cookie'
const expiryBufferMs = 5_000

let localRevision: string | null = null
let credential: AccessCredential | undefined
let pending: Promise<unknown> = Promise.resolve()

function readRevision() {
  try {
    return localStorage.getItem(sessionRevisionKey)
  } catch {
    return localRevision
  }
}

function adoptRevision(revision: string | null) {
  if (revision !== localRevision) {
    localRevision = revision
    credential = undefined
  }
}

function publishRevision(revision: string) {
  localRevision = revision
  try {
    localStorage.setItem(sessionRevisionKey, revision)
  } catch {
    // Session changes remain usable in this tab when browser storage is blocked.
  }
}

function withSessionLock<T>(operation: () => Promise<T>): Promise<T> {
  // Serialize cookie mutations across tabs to avoid replaying a one-time refresh token.
  if (navigator.locks) return navigator.locks.request(sessionLock, operation)

  const result = pending.then(operation)
  pending = result.catch(() => undefined)
  return result
}

function isUnauthorized(error: unknown) {
  return error instanceof ApiError && error.status === 401
}

function endSession() {
  credential = undefined
  publishRevision('ended')
}

function handleUncertainResponse(error: unknown) {
  if (!(error instanceof ApiError) || !error.status || error.status >= 500) {
    credential = undefined
    publishRevision('uncertain')
  }
}

async function getCredential() {
  if (localRevision === 'ended') return
  // A lost rotation response may already have consumed the cookie. Require sign-in.
  if (localRevision === 'uncertain') throw new ApiError()

  if (
    credential &&
    Date.parse(credential.expiresAt) > Date.now() + expiryBufferMs
  ) {
    return credential
  }

  try {
    credential = await refresh()
    return credential
  } catch (error) {
    if (isUnauthorized(error)) {
      endSession()
      return
    }

    handleUncertainResponse(error)
    throw error
  }
}

async function verifyCurrentUser(access: AccessCredential) {
  try {
    return await currentUser(access.accessToken)
  } catch (error) {
    if (!isUnauthorized(error)) throw error
    return null
  }
}

type RequestAccess = { access: AccessCredential; revision: string | null }

function authorizeRequest(rejected?: RequestAccess): Promise<RequestAccess> {
  return withSessionLock(async () => {
    adoptRevision(readRevision())
    if (rejected && rejected.revision !== localRevision) throw new ApiError(401)
    if (rejected && rejected.access === credential) credential = undefined

    const access = await getCredential()
    if (!access) throw new ApiError(401)
    return { access, revision: localRevision }
  })
}

export async function withAuthenticatedRequest<T>(
  send: (accessToken: string) => Promise<T>,
  { retryUnauthorized = false } = {},
): Promise<T> {
  const first = await authorizeRequest()
  if (first.revision !== readRevision()) throw new ApiError(401)

  try {
    return await send(first.access.accessToken)
  } catch (error) {
    if (!retryUnauthorized || !isUnauthorized(error)) throw error
    const renewed = await authorizeRequest(first)
    if (renewed.revision !== readRevision()) throw new ApiError(401)
    return send(renewed.access.accessToken)
  }
}

export function restoreSession() {
  return withSessionLock(async () => {
    adoptRevision(readRevision())
    const previousAccess = credential
    let access = await getCredential()
    if (!access) return null

    let user = await verifyCurrentUser(access)
    if (!user && access === previousAccess) {
      // The server can expire a cached bearer before the browser clock expects it.
      credential = undefined
      access = await getCredential()
      if (!access) return null
      user = await verifyCurrentUser(access)
    }
    if (!user) endSession()
    return user
  })
}

export function signIn(request: LoginRequest) {
  return withSessionLock(async () => {
    adoptRevision(readRevision())
    try {
      credential = await login(request)
    } catch (error) {
      handleUncertainResponse(error)
      throw error
    }
    publishRevision(crypto.randomUUID())
  })
}

export function signOut() {
  const expectedRevision = localRevision
  return withSessionLock(async () => {
    adoptRevision(readRevision())
    // A stale tab must not sign out a different session established by another tab.
    if (expectedRevision !== localRevision) return

    const access = await getCredential()
    if (!access) return

    try {
      await logout(access.accessToken)
    } catch (error) {
      if (!isUnauthorized(error)) throw error

      // A bearer may expire in transit. Renew once before trying revocation again.
      credential = undefined
      const renewed = await getCredential()
      if (!renewed) return
      await logout(renewed.accessToken)
    }
    endSession()
  })
}
