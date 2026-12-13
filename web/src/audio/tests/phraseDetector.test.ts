import { describe, expect, it } from 'vitest'
import type { PhraseEvent } from '../models/dictation'
import { defaultPhraseSettings, initialPhraseDetectorState, updatePhraseDetector } from '../utils/phraseDetector'

const frameMs = 100
const speech = 0.1
const silence = 0.001

/** Feeds a list of frame levels and returns the events that were not "none". */
function run(levels: number[]): PhraseEvent[] {
  let state = initialPhraseDetectorState
  const events: PhraseEvent[] = []
  for (const level of levels) {
    const result = updatePhraseDetector(state, level, frameMs)
    state = result.state
    if (result.event !== 'none') {
      events.push(result.event)
    }
  }
  return events
}

const repeat = (level: number, count: number) => Array.from({ length: count }, () => level)

describe('updatePhraseDetector', () => {
  it('ignores silence', () => {
    expect(run(repeat(silence, 20))).toEqual([])
  })

  it('ends a phrase after 0.7 s of silence', () => {
    expect(run([...repeat(speech, 10), ...repeat(silence, 6)])).toEqual(['phraseStarted'])
    expect(run([...repeat(speech, 10), ...repeat(silence, 7)])).toEqual(['phraseStarted', 'phraseEnded'])
  })

  it('keeps one phrase across pauses shorter than 0.7 s and detects the next phrase', () => {
    expect(
      run([
        ...repeat(speech, 5),
        ...repeat(silence, 4),
        ...repeat(speech, 5),
        ...repeat(silence, 7),
        ...repeat(speech, 5),
        ...repeat(silence, 7),
      ]),
    ).toEqual(['phraseStarted', 'phraseEnded', 'phraseStarted', 'phraseEnded'])
  })

  it('drops a click shorter than 0.25 s', () => {
    expect(run([...repeat(speech, 2), ...repeat(silence, 7)])).toEqual(['phraseStarted', 'phraseDropped'])
  })

  it('cuts a long phrase at the limit so it stays under 60 s', () => {
    const framesToLimit = defaultPhraseSettings.maxPhraseMs / frameMs
    expect(run(repeat(speech, framesToLimit))).toEqual(['phraseStarted', 'phraseEnded'])
  })
})
