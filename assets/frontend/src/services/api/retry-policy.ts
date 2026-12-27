import { ApiError } from './api-client'

const maxTransientRetries = 2
const firstServerErrorStatus = 500

/**
 * Retries only failures that can succeed on a repeat: network problems and
 * server errors. Client errors such as 403 or 404 repeat the same answer, so
 * the user sees the failure immediately instead of after several delays.
 */
export function shouldRetryRequest(failureCount: number, error: unknown) {
  if (
    error instanceof ApiError &&
    error.status !== undefined &&
    error.status < firstServerErrorStatus
  ) {
    return false
  }

  return failureCount < maxTransientRetries
}
