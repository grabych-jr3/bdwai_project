import { useCallback, useEffect, useState } from 'react'
import { errorMessage } from '../api/client'

interface LoadResult<T> {
  loader: () => Promise<T>
  tick: number
  data: T | null
  error: string | null
}

/** Runs `loader` on mount and whenever its identity changes (wrap it in useCallback). */
export function useLoad<T>(loader: () => Promise<T>) {
  const [result, setResult] = useState<LoadResult<T> | null>(null)
  const [tick, setTick] = useState(0)

  useEffect(() => {
    let cancelled = false
    loader()
      .then((data) => {
        if (!cancelled) {
          setResult({ loader, tick, data, error: null })
        }
      })
      .catch((error: unknown) => {
        if (!cancelled) {
          setResult({ loader, tick, data: null, error: errorMessage(error) })
        }
      })
    return () => {
      cancelled = true
    }
  }, [loader, tick])

  const reload = useCallback(() => setTick((value) => value + 1), [])
  const settled = result !== null && result.loader === loader && result.tick === tick
  return {
    // The previous data stays visible while a new request is in flight.
    data: result?.data ?? null,
    error: settled ? result.error : null,
    loading: !settled,
    reload,
  }
}
