/** Answer of `POST /api/audio/transcribe`; `text` is "" when the clip had no speech. */
export interface Transcription {
  text: string
}

/** When a phrase starts and ends (energy of each audio frame). */
export interface PhraseSettings {
  /** RMS level (0..1) above which a frame counts as speech. */
  speechThreshold: number
  /** Silence that closes a phrase ("pausa corta"). */
  endSilenceMs: number
  /** Shorter sounds (clicks, coughs) are dropped. */
  minSpeechMs: number
  /** A phrase is cut here so it stays under the API's 60 s. */
  maxPhraseMs: number
}

export interface PhraseDetectorState {
  inPhrase: boolean
  speechMs: number
  silenceMs: number
  phraseMs: number
}

/** `phraseStarted`: keep the samples from now on. `phraseEnded`: send them. `phraseDropped`: too short, forget them. */
export type PhraseEvent = 'none' | 'phraseStarted' | 'phraseEnded' | 'phraseDropped'

export type DictationStatus = 'idle' | 'listening' | 'finishing'
