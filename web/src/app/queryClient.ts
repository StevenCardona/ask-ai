import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'
import { clearSessionOnUnauthorized } from '@/auth/utils/session'

/** One client for the app. Any `401` from a query or a mutation ends the session (api-reference §8). */
export const queryClient: QueryClient = new QueryClient({
  queryCache: new QueryCache({
    onError: (error) => {
      clearSessionOnUnauthorized(queryClient, error)
    },
  }),
  mutationCache: new MutationCache({
    onError: (error) => {
      clearSessionOnUnauthorized(queryClient, error)
    },
  }),
  defaultOptions: {
    queries: {
      retry: false,
      refetchOnWindowFocus: false,
    },
  },
})
