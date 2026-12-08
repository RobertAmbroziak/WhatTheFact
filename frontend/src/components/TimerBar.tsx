interface Props {
  remainingMs: number
  totalSeconds: number
}

function timerState({ remainingMs, totalSeconds }: Props) {
  const fraction = Math.max(0, Math.min(1, remainingMs / (totalSeconds * 1000)))
  const seconds = Math.max(0, Math.ceil(remainingMs / 1000))
  const urgent = seconds <= 5 && remainingMs > 0
  return { fraction, seconds, urgent }
}

/** Thin neon progress bar for phones. */
export function TimerBar(props: Props) {
  const { fraction, seconds, urgent } = timerState(props)
  return (
    <div className={`timer ${urgent ? 'timer--urgent' : ''}`}>
      <div className="timer__track">
        <div className="timer__fill" style={{ transform: `scaleX(${fraction})` }} />
      </div>
      <span className="timer__seconds">{seconds}</span>
    </div>
  )
}

/** Big glowing countdown ring for the TV. */
export function TimerRing(props: Props) {
  const { fraction, seconds, urgent } = timerState(props)
  const r = 44
  const circumference = 2 * Math.PI * r
  return (
    <div className={`ring ${urgent ? 'ring--urgent' : ''}`} role="timer">
      <svg viewBox="0 0 100 100" aria-hidden>
        <circle className="ring__track" cx="50" cy="50" r={r} />
        <circle
          className="ring__fill"
          cx="50"
          cy="50"
          r={r}
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - fraction)}
        />
      </svg>
      <span className="ring__value">{seconds}</span>
    </div>
  )
}
