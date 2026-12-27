import { z } from 'zod'

import { apiClient, ApiError } from '@/services/api/api-client'

import type { LoginRequest } from '../schemas/login.schema'

const tokenSchema = z.object({
  accessToken: z.string().min(1),
  tokenType: z.literal('Bearer'),
  expiresAt: z.iso.datetime({ offset: true }),
})

const currentUserSchema = z.object({
  id: z.uuid(),
  username: z.string(),
  // Example roles. Match the role names the backend returns.
  role: z.enum(['SystemAdmin', 'Owner', 'Employee']),
  companyId: z.uuid().nullable(),
  isActive: z.boolean(),
  permissionCodes: z.array(z.string()).default([]),
})

export type AccessCredential = z.infer<typeof tokenSchema>
export type CurrentUser = z.infer<typeof currentUserSchema>

const clientHeaders = { 'X-App-Client': '1' }

export async function login(request: LoginRequest) {
  const response = await apiClient.post<unknown>('/auth/login', request, {
    headers: clientHeaders,
  })
  return tokenSchema.parse(response.data)
}

export async function refresh() {
  const response = await apiClient.post<unknown>('/auth/refresh', undefined, {
    headers: clientHeaders,
  })
  return tokenSchema.parse(response.data)
}

export async function currentUser(accessToken: string) {
  const response = await apiClient.get<unknown>('/auth/me', {
    headers: { Authorization: `Bearer ${accessToken}` },
  })
  return currentUserSchema.parse(response.data)
}

export async function logout(accessToken: string) {
  const response = await apiClient.post('/auth/logout', undefined, {
    headers: { ...clientHeaders, Authorization: `Bearer ${accessToken}` },
  })
  if (response.status !== 204) throw new ApiError()
}
