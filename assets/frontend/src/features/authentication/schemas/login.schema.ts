import { z } from 'zod'

// Example credential policy. Mirror the limits the backend enforces.
// Messages are keys that the login form translates.
export const loginSchema = z.object({
  username: z
    .string()
    .trim()
    .min(1, 'usernameRequired')
    .max(256, 'usernameLength')
    .regex(/^[a-z0-9._-]+$/i, 'usernameFormat'),
  password: z.string().min(1, 'passwordRequired').max(1024, 'passwordLength'),
})

export type LoginRequest = z.infer<typeof loginSchema>
