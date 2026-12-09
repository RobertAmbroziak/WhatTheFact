import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { getCatalog } from '../api/http'
import type { CatalogCategory, GameSettings, PlayerDto, RoomSnapshot } from '../api/types'
import { Sheet } from '../components/Sheet'
import type { GameConnection } from '../game/useGameConnection'

const TIME_OPTIONS = [10, 15, 20, 25, 30, 45, 60, 90, 120]
const COUNT_OPTIONS = [5, 10, 15, 20, 25, 30, 40, 50]
const LEVELS = [1, 2, 3, 4, 5]
const LANGUAGES = [
  { code: 'pl', label: 'Polski' },
  { code: 'en', label: 'English' },
]

interface Props {
  snapshot: RoomSnapshot
  game: GameConnection
}

type Selection = Pick<GameSettings, 'categoryIds' | 'tagIds'>

/** Questions with a level in [min, max], from counts indexed level - 1. */
const inRange = (levelCounts: number[], min: number, max: number) =>
  levelCounts.slice(min - 1, max).reduce((sum, n) => sum + n, 0)

/**
 * How many questions the selection draws from. Nothing selected = every category; a category with
 * selected tags plays only those tags, a selected category without tags plays all of it.
 */
function poolSize(catalog: CatalogCategory[], sel: Selection, min: number, max: number) {
  const tags = new Set(sel.tagIds)
  const categories = new Set(sel.categoryIds)
  const all = categories.size === 0 && tags.size === 0
  return catalog.reduce((sum, c) => {
    const picked = c.tags.filter((tag) => tags.has(tag.id))
    if (picked.length > 0) return sum + picked.reduce((s, tag) => s + inRange(tag.levelCounts, min, max), 0)
    return all || categories.has(c.id) ? sum + inRange(c.levelCounts, min, max) : sum
  }, 0)
}

/** Admin's lobby panel on the phone: room language, what to play, levels, timing, start. */
export function AdminLobby({ snapshot, game }: Props) {
  const { t } = useTranslation()
  const [pickerOpen, setPickerOpen] = useState(false)
  const [catalog, setCatalog] = useState<CatalogCategory[] | null>(null)
  const settings = snapshot.settings

  const update = (patch: Partial<GameSettings>) => void game.invoke('UpdateSettings', { ...settings, ...patch })

  useEffect(() => {
    let alive = true
    void getCatalog(settings.language)
      .then((c) => alive && setCatalog(c))
      .catch(() => alive && setCatalog([]))
    return () => {
      alive = false
    }
  }, [settings.language])

  const pool = catalog ? poolSize(catalog, settings, settings.levelMin, settings.levelMax) : null
  const nothingSelected = settings.categoryIds.length === 0 && settings.tagIds.length === 0

  return (
    <section className="card admin-lobby">
      <h3 className="neon-label">{t('admin.settings')}</h3>

      <span className="admin-lobby__label">{t('admin.language')}</span>
      <div className="segmented" role="radiogroup" aria-label={t('admin.language')}>
        {LANGUAGES.map((lng) => (
          <button
            key={lng.code}
            type="button"
            role="radio"
            aria-checked={settings.language === lng.code}
            className={settings.language === lng.code ? 'active' : ''}
            onClick={() => void game.invoke('SetLanguage', lng.code)}
          >
            {lng.label}
          </button>
        ))}
      </div>

      <span className="admin-lobby__label">{t('admin.whatToPlay')}</span>
      <button type="button" className="selection-card" onClick={() => setPickerOpen(true)}>
        <span className="selection-card__icon" aria-hidden>
          {nothingSelected ? '\u{1F310}' : '\u{1F3AF}'}
        </span>
        <span className="selection-card__text">
          <b>{nothingSelected ? t('admin.allCategories') : (snapshot.selectionTitle ?? '\u2026')}</b>
          <small>{nothingSelected ? t('admin.allCategoriesHint') : t('admin.selectedHint')}</small>
        </span>
        <span className="selection-card__change">{t('admin.change')} {'\u2192'}</span>
      </button>

      <div className="field-row">
        <label className="field">
          <span>{t('admin.levelMin')}</span>
          <select value={settings.levelMin} onChange={(e) => update({ levelMin: Number(e.target.value) })}>
            {LEVELS.map((n) => (
              <option key={n} value={n} disabled={n > settings.levelMax}>
                {n}
              </option>
            ))}
          </select>
        </label>
        <label className="field">
          <span>{t('admin.levelMax')}</span>
          <select value={settings.levelMax} onChange={(e) => update({ levelMax: Number(e.target.value) })}>
            {LEVELS.map((n) => (
              <option key={n} value={n} disabled={n < settings.levelMin}>
                {n}
              </option>
            ))}
          </select>
        </label>
      </div>

      <div className="field-row">
        <label className="field">
          <span>{t('admin.questionCount')}</span>
          <select value={settings.questionCount} onChange={(e) => update({ questionCount: Number(e.target.value) })}>
            {withCurrent(COUNT_OPTIONS, settings.questionCount).map((n) => (
              <option key={n} value={n}>
                {n}
              </option>
            ))}
          </select>
        </label>
        <label className="field">
          <span>{t('admin.timeLimit')}</span>
          <select value={settings.timeLimitSeconds} onChange={(e) => update({ timeLimitSeconds: Number(e.target.value) })}>
            {withCurrent(TIME_OPTIONS, settings.timeLimitSeconds).map((n) => (
              <option key={n} value={n}>
                {n}
              </option>
            ))}
          </select>
        </label>
      </div>

      <label className="field">
        <span>{t('admin.autoAdvanceDelay')}</span>
        <select value={settings.autoAdvanceDelaySeconds} onChange={(e) => update({ autoAdvanceDelaySeconds: Number(e.target.value) })}>
          {[0, 1, 2, 3, 5, 10].map((n) => <option key={n} value={n}>{t('admin.seconds', { count: n })}</option>)}
        </select>
      </label>

      {pool !== null && (
        <p className={`pool-info ${pool < settings.questionCount ? 'pool-info--short' : ''}`}>
          {pool === 0
            ? t('admin.poolEmpty')
            : pool < settings.questionCount
              ? t('admin.poolShort', { count: pool })
              : t('admin.pool', { count: pool })}
        </p>
      )}

      <label className="checkbox">
        <input type="checkbox" checked={settings.showRanking} onChange={(e) => update({ showRanking: e.target.checked })} />
        <span>
          {t('admin.showRanking')}
          <small className="checkbox__hint">{t('admin.showRankingHint')}</small>
        </span>
      </label>
      <label className="checkbox">
        <input
          type="checkbox"
          checked={settings.showQuestionOnPlayers}
          onChange={(e) => update({ showQuestionOnPlayers: e.target.checked })}
        />
        <span>{t('admin.showOnPlayers')}</span>
      </label>

      <button
        type="button"
        className="btn btn--primary btn--big"
        disabled={pool === 0 || snapshot.players.length === 0}
        onClick={() => void game.invoke('StartGame')}
      >
        {t('admin.start')}
      </button>
      <PlayersAdminButton snapshot={snapshot} game={game} />

      {pickerOpen && catalog && (
        <CategoryPicker
          catalog={catalog}
          settings={settings}
          onClose={() => setPickerOpen(false)}
          onApply={(selection) => {
            update(selection)
            setPickerOpen(false)
          }}
        />
      )}
    </section>
  )
}

/**
 * Choosing categories and, inside a category, its tags. Edits a local copy; "Apply" sends it to the room.
 * A category is played whole (checkbox), partly (some tags ticked) or not at all.
 */
function CategoryPicker({
  catalog,
  settings,
  onClose,
  onApply,
}: {
  catalog: CatalogCategory[]
  settings: GameSettings
  onClose: () => void
  onApply: (selection: Selection) => void
}) {
  const { t } = useTranslation()
  const [categories, setCategories] = useState(() => new Set(settings.categoryIds))
  const [tags, setTags] = useState(() => new Set(settings.tagIds))
  const [open, setOpen] = useState<Set<string>>(() => new Set())
  const [query, setQuery] = useState('')
  const { levelMin: min, levelMax: max } = settings

  const tagsOf = (c: CatalogCategory) => c.tags.filter((tag) => tags.has(tag.id))
  const nothing = categories.size === 0 && tags.size === 0

  const toggleCategory = (c: CatalogCategory) => {
    const whole = categories.has(c.id) && tagsOf(c).length === 0
    setCategories((prev) => {
      const next = new Set(prev)
      if (whole) next.delete(c.id)
      else next.add(c.id)
      return next
    })
    // Whole category or nothing: either way its tag narrowing goes.
    setTags((prev) => new Set([...prev].filter((id) => !c.tags.some((tag) => tag.id === id))))
  }

  const toggleTag = (c: CatalogCategory, id: string) => {
    setTags((prev) => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })
    // Tags carry their category; keeping it in the list too would be redundant.
    setCategories((prev) => {
      const next = new Set(prev)
      next.delete(c.id)
      return next
    })
  }

  const toggleOpen = (id: string) =>
    setOpen((prev) => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })

  const q = query.trim().toLocaleLowerCase()
  const visible = useMemo(
    () =>
      catalog
        .map((c) => ({
          category: c,
          tags:
            !q || c.name.toLocaleLowerCase().includes(q)
              ? c.tags
              : c.tags.filter((tag) => tag.name.toLocaleLowerCase().includes(q)),
        }))
        .filter((x) => !q || x.category.name.toLocaleLowerCase().includes(q) || x.tags.length > 0),
    [catalog, q],
  )

  const selection: Selection = { categoryIds: [...categories], tagIds: [...tags] }
  const pool = poolSize(catalog, selection, min, max)

  return (
    <Sheet title={t('admin.whatToPlay')} onClose={onClose} wide>
      <button
        type="button"
        className={`tree__leaf ${nothing ? 'tree__leaf--active' : ''}`}
        onClick={() => {
          setCategories(new Set())
          setTags(new Set())
        }}
      >
        <span aria-hidden>{'\u{1F310}'}</span>
        <span className="tree__leaf-text">
          <b>{t('admin.allCategories')}</b>
          <small>{t('admin.questionsCount', { count: poolSize(catalog, { categoryIds: [], tagIds: [] }, min, max) })}</small>
        </span>
      </button>
      <input
        className="picker__search"
        type="search"
        placeholder={t('admin.search')}
        value={query}
        onChange={(e) => setQuery(e.target.value)}
      />
      {catalog.length === 0 && <p className="muted">{t('admin.catalogEmpty')}</p>}
      {catalog.length > 0 && visible.length === 0 && <p className="muted">{t('admin.noResults')}</p>}
      <ul className="tree">
        {visible.map(({ category: c, tags: shownTags }) => {
          const picked = tagsOf(c).length
          const state = picked > 0 ? 'some' : categories.has(c.id) ? 'all' : 'none'
          const expanded = !!q || open.has(c.id)
          return (
            <li key={c.id} className="tree__branch">
              <div className={`tree__category tree__category--${state}`}>
                <input
                  type="checkbox"
                  className="tree__check"
                  aria-label={c.name}
                  checked={state === 'all'}
                  ref={(el) => {
                    if (el) el.indeterminate = state === 'some'
                  }}
                  onChange={() => toggleCategory(c)}
                />
                <button type="button" className="tree__category-text" aria-expanded={expanded} onClick={() => toggleOpen(c.id)}>
                  <b>
                    <span className="tree__chevron" aria-hidden>
                      {expanded ? '\u25BE' : '\u25B8'}
                    </span>{' '}
                    {c.name}
                  </b>
                  <small>
                    {picked > 0 ? t('admin.tagsPicked', { count: picked, total: c.tags.length }) : c.description}
                  </small>
                </button>
                <small className="tree__count">{inRange(c.levelCounts, min, max)}</small>
              </div>
              {expanded && (
                <ul className="tag-list">
                  {shownTags.map((tag) => (
                    <li key={tag.id}>
                      <label className={`tag-chip ${tags.has(tag.id) ? 'tag-chip--on' : ''}`}>
                        <input type="checkbox" checked={tags.has(tag.id)} onChange={() => toggleTag(c, tag.id)} />
                        <span>{tag.name}</span>
                        <small>{inRange(tag.levelCounts, min, max)}</small>
                      </label>
                    </li>
                  ))}
                </ul>
              )}
            </li>
          )
        })}
      </ul>
      <footer className="picker__footer">
        <span className={pool === 0 ? 'pool-info--short' : ''}>
          {pool === 0 ? t('admin.poolEmpty') : t('admin.pool', { count: pool })}
        </span>
        <button type="button" className="btn btn--primary" onClick={() => onApply(selection)}>
          {t('admin.apply')}
        </button>
      </footer>
    </Sheet>
  )
}

/** Admin's control bar during the game. */
export function AdminControls({ snapshot, game }: Props) {
  const { t } = useTranslation()

  return (
    <section className="admin-controls">
      {snapshot.phase !== 'Finished' && (
        <>
          <button type="button" className={`ctrl-btn ${snapshot.isPaused ? 'ctrl-btn--go' : ''}`} onClick={() => void game.invoke('TogglePause')}>
            <b>{snapshot.isPaused ? '\u25B6' : '\u23F8'}</b>
            {snapshot.isPaused ? t('admin.resume') : t('admin.pause')}
          </button>
          <button
            type="button"
            className="ctrl-btn ctrl-btn--danger"
            onClick={() => window.confirm(t('admin.confirmEnd')) && void game.invoke('EndGame')}
          >
            <b>{'\u25A0'}</b>
            {t('admin.end')}
          </button>
        </>
      )}
      {snapshot.phase === 'Finished' && (
        <button type="button" className="ctrl-btn ctrl-btn--go ctrl-btn--wide" onClick={() => void game.invoke('BackToLobby')}>
          <b>{'\u21B6'}</b>
          {t('admin.backToLobby')}
        </button>
      )}
      <PlayersAdminButton snapshot={snapshot} game={game} variant="ctrl" />
    </section>
  )
}

function PlayersAdminButton({ snapshot, game, variant }: Props & { variant?: 'ctrl' }) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  return (
    <>
      {variant === 'ctrl' ? (
        <button type="button" className="ctrl-btn" onClick={() => setOpen(true)}>
          <b>{'\u{1F465}'}</b>
          {t('admin.players')}
        </button>
      ) : (
        <button type="button" className="btn btn--ghost" onClick={() => setOpen(true)}>
          {'\u{1F465}'} {t('admin.players')}
        </button>
      )}
      {open && <PlayersAdmin snapshot={snapshot} game={game} onClose={() => setOpen(false)} />}
    </>
  )
}

/** Edit scores, hand over admin rights, ban and unban players. */
function PlayersAdmin({ snapshot, game, onClose }: Props & { onClose: () => void }) {
  const { t } = useTranslation()
  const questionIndex = snapshot.lastRevealedQuestionIndex
  return (
    <Sheet title={t('admin.players')} onClose={onClose}>
      {(snapshot.phase === 'Question' || snapshot.phase === 'Reveal') && snapshot.lastRevealedQuestionIndex !== null && (
        <section className="players-admin__question-points">
          <h4>{t('admin.questionPoints', { index: questionIndex! + 1 })}</h4>
          {snapshot.players.filter((p) => !p.isSpectator).map((player) => (
            <div className="admin-controls__correction" key={`q${questionIndex}:${player.id}`}>
              <span>{player.name}</span>
              <button type="button" className="btn btn--ghost" disabled={player.lastQuestionPoint === true}
                onClick={() => void game.invoke('SetQuestionPoint', player.id, questionIndex, true)}>
                {t('admin.setOne')}
              </button>
              <button type="button" className="btn btn--ghost" disabled={player.lastQuestionPoint === false}
                onClick={() => void game.invoke('SetQuestionPoint', player.id, questionIndex, false)}>
                {t('admin.setZero')}
              </button>
            </div>
          ))}
        </section>
      )}
      <ul className="players-admin">
        {snapshot.players.map((p) => (
          <PlayerAdminRow
            key={`${p.id}:${p.score}`}
            player={p}
            allowScoreEdit={snapshot.phase === 'Finished'}
            isMe={p.id === snapshot.viewer.playerId}
            game={game}
            onTransfer={onClose}
          />
        ))}
      </ul>
      {snapshot.banned.length > 0 && (
        <>
          <h4 className="profile__heading">{t('admin.banned')}</h4>
          <ul className="players-admin">
            {snapshot.banned.map((b) => (
              <li key={b.id} className="players-admin__row players-admin__row--banned">
                <span className="players-admin__name">{'\u{1F6AB}'} {b.name}</span>
                <button type="button" className="btn btn--small" onClick={() => void game.invoke('UnbanPlayer', b.id)}>
                  {'\u21BA'} {t('admin.unban')}
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
    </Sheet>
  )
}

function PlayerAdminRow({
  player,
  allowScoreEdit,
  isMe,
  game,
  onTransfer,
}: {
  player: PlayerDto
  allowScoreEdit: boolean
  isMe: boolean
  game: GameConnection
  onTransfer: () => void
}) {
  const { t } = useTranslation()
  // Keyed by score: an external score change resets the input.
  const [score, setScore] = useState(String(player.score))
  const dirty = score !== String(player.score)

  return (
    <li className="players-admin__row">
      <span className="players-admin__name">
        {player.isAdmin && <span className="crown">{'\u{1F451}'} </span>}
        {player.name}
        {!player.isConnected && <span className="tag">{t('game.offline')}</span>}
      </span>
      {/* Hidden ranking: the admin does not see the others' points during the game either. */}
      {allowScoreEdit && player.score !== null && (
        <span className="players-admin__score">
          <input
            type="number"
            min={0}
            inputMode="numeric"
            aria-label={t('admin.score')}
            value={score}
            onChange={(e) => setScore(e.target.value)}
          />
          <button
            type="button"
            className="btn btn--small btn--primary"
            disabled={!dirty || score === ''}
            onClick={() => void game.invoke('SetScore', player.id, Math.max(0, Math.floor(Number(score))))}
          >
            {t('admin.save')}
          </button>
        </span>
      )}
      {!isMe && (
        <span className="players-admin__actions">
          <button
            type="button"
            className="btn btn--small"
            onClick={async () => {
              if (
                window.confirm(t('admin.confirmTransfer', { name: player.name })) &&
                (await game.tryInvoke('TransferAdmin', player.id))
              )
                onTransfer()
            }}
          >
            {'\u{1F451}'} {t('admin.makeAdmin')}
          </button>
          <button
            type="button"
            className="btn btn--small btn--danger"
            onClick={() =>
              window.confirm(t('admin.confirmBan', { name: player.name })) && void game.invoke('BanPlayer', player.id)
            }
          >
            {'\u{1F6AB}'} {t('admin.ban')}
          </button>
        </span>
      )}
    </li>
  )
}

function withCurrent(options: number[], current: number) {
  return options.includes(current) ? options : [...options, current].sort((a, b) => a - b)
}
