import type { PhraseDetectorState, PhraseEvent, PhraseSettings } from '../models/dictation'

export const defaultPhraseSettings: PhraseSettings = {
  speechThreshold: 0.015,
  endSilenceMs: 700,
  minSpeechMs: 250,
  maxPhraseMs: 55000,
}

export const initialPhraseDetectorState: PhraseDetectorState = {
  inPhrase: false,
  speechMs: 0,
  silenceMs: 0,
  phraseMs: 0,
}

/**
 * Feeds one audio frame (its level and duration) and says what happened: a phrase started, ended after a short
 * pause (or at the length limit), or was dropped for being too short.
 */
export function updatePhraseDetector(
  state: PhraseDetectorState,
  frameLevel: number,
  frameMs: number,
  settings: PhraseSettings = defaultPhraseSettings,
): { state: PhraseDetectorState; event: PhraseEvent } {
  const isSpeech = frameLevel >= settings.speechThreshold

  if (!state.inPhrase) {
    if (!isSpeech) {
      return { state, event: 'none' }
    }
    return { state: { inPhrase: true, speechMs: frameMs, silenceMs: 0, phraseMs: frameMs }, event: 'phraseStarted' }
  }

  const nextState: PhraseDetectorState = {
    inPhrase: true,
    speechMs: state.speechMs + (isSpeech ? frameMs : 0),
    silenceMs: isSpeech ? 0 : state.silenceMs + frameMs,
    phraseMs: state.phraseMs + frameMs,
  }

  if (nextState.phraseMs >= settings.maxPhraseMs) {
    return { state: initialPhraseDetectorState, event: 'phraseEnded' }
  }
  if (nextState.silenceMs >= settings.endSilenceMs) {
    return {
      state: initialPhraseDetectorState,
      event: nextState.speechMs >= settings.minSpeechMs ? 'phraseEnded' : 'phraseDropped',
    }
  }
  return { state: nextState, event: 'none' }
}
