import { useEffect, useRef, useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { maxPreviousTextChars } from '@/shared/constants/limits'
import { useToast } from '@/shared/hooks/useToast'
import type { DictationStatus, PhraseDetectorState } from '../models/dictation'
import { defaultPhraseSettings, initialPhraseDetectorState, updatePhraseDetector } from '../utils/phraseDetector'
import { retryWhileBusy } from '../utils/retryWhileBusy'
import { concatSamples, downsample, encodeWav, rms, targetSampleRate } from '../utils/wav'
import { useTranscribe } from './useTranscribe'

interface DictationOptions {
  /** What is in the text box right now (sent as `previousText`). */
  getCurrentText: () => string
  /** A transcribed phrase to append to the text box. */
  onText: (text: string) => void
}

interface Capture {
  stream: MediaStream
  audioContext: AudioContext
  source: MediaStreamAudioSourceNode
  processor: ScriptProcessorNode
  detector: PhraseDetectorState
  preRoll: Float32Array[]
  phraseFrames: Float32Array[]
}

/** `starting` = waiting for the microphone; only one capture can exist at a time. */
type Session = 'idle' | 'starting' | 'listening'

const frameSize = 4096
/** About 0.3 s kept before the phrase starts, so its first syllable is not cut. */
const preRollFrames = 4
/** Recent levels drawn as the bars next to the mic. */
export const levelHistorySize = 5

/**
 * Voice dictation (KB §5), push to talk: listens while the person holds the mic (or Ctrl+D), cuts a phrase after each
 * short pause and when they let go, sends it as WAV to `/api/audio/transcribe` and hands back the text. Phrases go one
 * at a time, in order. No browser speech API is used: the audio only goes to our server.
 */
export function useDictation({ getCurrentText, onText }: DictationOptions) {
  const showToast = useToast()
  const transcribeMutation = useTranscribe()
  const [isListening, setIsListening] = useState(false)
  const [pendingPhrases, setPendingPhrases] = useState(0)
  const [levels, setLevels] = useState<number[]>([])
  const sessionRef = useRef<Session>('idle')
  const stopRequestedRef = useRef(false)
  const captureRef = useRef<Capture | null>(null)
  const queueRef = useRef<Promise<void>>(Promise.resolve())
  const optionsRef = useRef<DictationOptions>({ getCurrentText, onText })

  useEffect(() => {
    optionsRef.current = { getCurrentText, onText }
  })

  // Leaving the page releases the microphone.
  useEffect(() => {
    return () => {
      stopRequestedRef.current = true
      releaseCapture(captureRef.current)
      captureRef.current = null
    }
  }, [])

  function enqueuePhrase(samples: Float32Array, sampleRate: number) {
    const wav = encodeWav(downsample(samples, sampleRate, targetSampleRate), targetSampleRate)
    setPendingPhrases((count) => count + 1)
    queueRef.current = queueRef.current.then(async () => {
      try {
        const previousText = optionsRef.current.getCurrentText().slice(-maxPreviousTextChars)
        const transcription = await retryWhileBusy(() => {
          return transcribeMutation.mutateAsync({ wav, previousText })
        })
        const text = transcription.text.trim()
        if (text.length > 0) {
          optionsRef.current.onText(text)
        }
      } catch (transcribeError) {
        showToast({
          tone: 'error',
          message: transcribeError instanceof ApiError ? transcribeError.detail : es.errors.network,
        })
      } finally {
        setPendingPhrases((count) => count - 1)
      }
    })
  }

  async function start() {
    if (sessionRef.current !== 'idle') {
      return
    }
    if (navigator.mediaDevices?.getUserMedia === undefined) {
      showToast({ tone: 'error', message: es.dictation.unsupported })
      return
    }
    sessionRef.current = 'starting'
    stopRequestedRef.current = false

    let stream: MediaStream
    try {
      stream = await navigator.mediaDevices.getUserMedia({
        audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true },
      })
    } catch {
      sessionRef.current = 'idle'
      showToast({ tone: 'error', message: es.dictation.permissionDenied })
      return
    }
    // Let go before the microphone opened: nothing to record.
    if (stopRequestedRef.current) {
      for (const track of stream.getTracks()) {
        track.stop()
      }
      sessionRef.current = 'idle'
      return
    }

    const audioContext = new AudioContext()
    const source = audioContext.createMediaStreamSource(stream)
    // Raw samples in one place, without a separate worklet module; enough for short phrases.
    const processor = audioContext.createScriptProcessor(frameSize, 1, 1)
    const capture: Capture = {
      stream,
      audioContext,
      source,
      processor,
      detector: initialPhraseDetectorState,
      preRoll: [],
      phraseFrames: [],
    }
    const frameMs = (frameSize / audioContext.sampleRate) * 1000

    processor.onaudioprocess = (audioEvent) => {
      const frame = new Float32Array(audioEvent.inputBuffer.getChannelData(0))
      const frameLevel = rms(frame)
      setLevels((recentLevels) => [...recentLevels, frameLevel].slice(-levelHistorySize))
      const result = updatePhraseDetector(capture.detector, frameLevel, frameMs)
      capture.detector = result.state

      if (result.event === 'phraseStarted') {
        capture.phraseFrames = [...capture.preRoll, frame]
        capture.preRoll = []
      } else if (result.event === 'phraseEnded') {
        capture.phraseFrames.push(frame)
        enqueuePhrase(concatSamples(capture.phraseFrames), audioContext.sampleRate)
        capture.phraseFrames = []
      } else if (result.event === 'phraseDropped') {
        capture.phraseFrames = []
      } else if (capture.detector.inPhrase) {
        capture.phraseFrames.push(frame)
      } else {
        capture.preRoll = [...capture.preRoll, frame].slice(-preRollFrames)
      }
    }

    source.connect(processor)
    processor.connect(audioContext.destination)
    captureRef.current = capture
    sessionRef.current = 'listening'
    setLevels([])
    setIsListening(true)
  }

  function stop() {
    if (sessionRef.current === 'starting') {
      stopRequestedRef.current = true
      return
    }
    const capture = captureRef.current
    captureRef.current = null
    sessionRef.current = 'idle'
    setIsListening(false)
    setLevels([])
    if (capture === null) {
      return
    }
    // Let go in the middle of a phrase: send what was said.
    if (capture.detector.inPhrase && capture.detector.speechMs >= defaultPhraseSettings.minSpeechMs) {
      enqueuePhrase(concatSamples(capture.phraseFrames), capture.audioContext.sampleRate)
    }
    releaseCapture(capture)
  }

  const status: DictationStatus = isListening ? 'listening' : pendingPhrases > 0 ? 'finishing' : 'idle'

  return {
    status,
    /** Last few microphone levels (RMS, 0..1), newest last. */
    levels,
    /** Press: start listening. */
    start: () => {
      void start()
    },
    /** Release: stop listening; the last phrase is still written. */
    stop,
  }
}

function releaseCapture(capture: Capture | null) {
  if (capture === null) {
    return
  }
  capture.processor.onaudioprocess = null
  capture.source.disconnect()
  capture.processor.disconnect()
  for (const track of capture.stream.getTracks()) {
    track.stop()
  }
  void capture.audioContext.close()
}
