import type { AnswerDto } from '../api/types'

const LETTERS = ['A', 'B', 'C', 'D', 'E', 'F']

interface Props {
  answers: AnswerDto[]
  size: 'tv' | 'phone'
  selectedId?: string | null
  correctId?: string | null
  counts?: Record<string, number> | null
  disabled?: boolean
  onSelect?: (answerId: string) => void
}

/**
 * Neon answer tiles with a letter (A–D) and a colour, so the TV and the phones match.
 * Picture answers fill the tile; their caption arrives only with the reveal.
 */
export function AnswerGrid({ answers, size, selectedId, correctId, counts, disabled, onSelect }: Props) {
  const revealed = correctId != null
  const pictures = answers.length > 0 && answers.every((a) => a.imageUrl)
  return (
    <div
      className={`answer-grid answer-grid--${size} answer-grid--n${answers.length} ${pictures ? 'answer-grid--pictures' : ''}`}
    >
      {answers.map((answer, i) => {
        const state = revealed
          ? answer.id === correctId ? 'correct' : 'dimmed'
          : selectedId ? (answer.id === selectedId ? 'selected' : 'dimmed') : 'idle'
        const content = pictures ? (
          <>
            <img className="answer-tile__picture" src={answer.imageUrl!} alt="" draggable={false} />
            <i className="answer-tile__icon" aria-hidden>
              {LETTERS[i]}
            </i>
            {answer.text && <span className="answer-tile__caption">{answer.text}</span>}
            {revealed && counts && <span className="answer-tile__count">{counts[answer.id] ?? 0}</span>}
            {revealed && answer.id === correctId && <span className="answer-tile__check" aria-hidden>✓</span>}
          </>
        ) : (
          <>
            <i className="answer-tile__icon" aria-hidden>
              {LETTERS[i]}
            </i>
            <span className="answer-tile__body">
              {answer.imageUrl && <img className="answer-tile__img" src={answer.imageUrl} alt={answer.text ?? LETTERS[i]} />}
              {answer.text && <span className="answer-tile__text">{answer.text}</span>}
            </span>
            {revealed && counts && <span className="answer-tile__count">{counts[answer.id] ?? 0}</span>}
            {revealed && answer.id === correctId && <span className="answer-tile__check" aria-hidden>✓</span>}
          </>
        )
        const className = `answer-tile answer-tile--c${i} answer-tile--${state}`
        const label = answer.text ?? LETTERS[i]
        return onSelect ? (
          <button
            key={answer.id}
            type="button"
            className={className}
            disabled={disabled || revealed}
            onClick={() => onSelect(answer.id)}
            aria-label={label}
          >
            {content}
          </button>
        ) : (
          <div key={answer.id} className={className} aria-label={label}>
            {content}
          </div>
        )
      })}
    </div>
  )
}
