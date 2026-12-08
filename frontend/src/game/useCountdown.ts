import { useEffect, useState } from 'react'
import type { QuestionDto } from '../api/types'

/** Remaining time of the current question in ms, corrected for the server clock offset. */
export function useCountdown(question: QuestionDto | null, clockOffset: number): number {
  const [now, setNow] = useState(() => Date.now())
  const running = !!question?.endsAtUtc

  useEffect(() => {
    if (!running) return
    const id = window.setInterval(() => setNow(Date.now()), 100)
    return () => window.clearInterval(id)
  }, [running])

  if (!question) return 0
  if (!running) return question.remainingMs
  const remaining = Date.parse(question.endsAtUtc!) - (now + clockOffset)
  // `now` can be one tick stale right after a new question starts.
  return Math.max(0, Math.min(remaining, question.timeLimitSeconds * 1000))
}
