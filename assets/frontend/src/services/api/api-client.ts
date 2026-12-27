import axios from 'axios'
import { z } from 'zod'

const problemDetailsSchema = z.object({
  type: z.string().optional(),
  title: z.string().optional(),
  detail: z.string().optional(),
  errors: z.record(z.string(), z.array(z.string())).optional(),
})

export class ApiError extends Error {
  readonly status: number | undefined
  readonly language: string | undefined
  readonly problem: z.infer<typeof problemDetailsSchema> | undefined

  constructor(
    status?: number,
    language?: string,
    problem?: z.infer<typeof problemDetailsSchema>,
  ) {
    super('The API request could not be completed.')
    this.name = 'ApiError'
    this.status = status
    this.language = language
    this.problem = problem
  }
}

export const apiClient = axios.create({
  baseURL: '/api',
  timeout: 15_000,
  withCredentials: true,
  headers: { Accept: 'application/json, application/problem+json' },
})

apiClient.interceptors.request.use((request) => {
  if (!window.isSecureContext) throw new ApiError()

  request.headers.set('Accept-Language', document.documentElement.lang)
  return request
})

apiClient.interceptors.response.use(undefined, async (error: unknown) => {
  if (!axios.isAxiosError<unknown>(error)) throw error

  const response = error.response
  const contentType: unknown = response?.headers['content-type']
  const language: unknown = response?.headers['content-language']
  const hasProblemDetails =
    typeof contentType === 'string' &&
    contentType.split(';')[0].trim().toLowerCase() ===
      'application/problem+json'
  let problem: z.infer<typeof problemDetailsSchema> | undefined
  if (hasProblemDetails) {
    try {
      const data = response?.data
      problem = problemDetailsSchema.safeParse(
        data instanceof Blob ? JSON.parse(await data.text()) : data,
      ).data
    } catch {
      // A malformed error body still carries its HTTP status.
    }
  }

  // Axios errors can contain credentials in the request configuration.
  throw new ApiError(
    response?.status,
    typeof language === 'string' ? language : undefined,
    problem,
  )
})
