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
  /** Ticks the listening clock. */
  clockTimer: number
}

const frameSize = 4096
/** About 0.3 s kept before the phrase starts, so its first syllable is not cut. */
const preRollFrames = 4

/**
 * Voice dictation (KB §5): listens with the Web Audio API, cuts a phrase after each short pause, sends it as WAV to
 * `/api/audio/transcribe` and hands back the text. Phrases go one at a time, in order. No browser speech API is used:
 * the audio only goes to our server.
 */
export function useDictation({ getCurrentText, onText }: DictationOptions) {
  const showToast = useToast()
  const transcribeMutation = useTranscribe()
  const [isListening, setIsListening] = useState(false)
  const [pendingPhrases, setPendingPhrases] = useState(0)
  const [level, setLevel] = useState(0)
  const [isSpeaking, setIsSpeaking] = useState(false)
  const [elapsedSeconds, setElapsedSeconds] = useState(0)
  const captureRef = useRef<Capture | null>(null)
  const queueRef = useRef<Promise<void>>(Promise.resolve())
  const optionsRef = useRef<DictationOptions>({ getCurrentText, onText })

  useEffect(() => {
    optionsRef.current = { getCurrentText, onText }
  })

  // Leaving the page releases the microphone.
  useEffect(() => {
    return () => {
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
    if (navigator.mediaDevices?.getUserMedia === undefined) {
      showToast({ tone: 'error', message: es.dictation.unsupported })
      return
    }
    let stream: MediaStream
    try {
      stream = await navigator.mediaDevices.getUserMedia({
        audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true },
      })
    } catch {
      showToast({ tone: 'error', message: es.dictation.permissionDenied })
      return
    }

    const audioContext = new AudioContext()
    const source = audioContext.createMediaStreamSource(stream)
    // Raw samples in one place, without a separate worklet module; enough for short phrases.
    const processor = audioContext.createScriptProcessor(frameSize, 1, 1)
    const startedAt = Date.now()
    const capture: Capture = {
      stream,
      audioContext,
      source,
      processor,
      detector: initialPhraseDetectorState,
      preRoll: [],
      phraseFrames: [],
      clockTimer: window.setInterval(() => {
        setElapsedSeconds(Math.floor((Date.now() - startedAt) / 1000))
      }, 250),
    }
    const frameMs = (frameSize / audioContext.sampleRate) * 1000

    processor.onaudioprocess = (audioEvent) => {
      const frame = new Float32Array(audioEvent.inputBuffer.getChannelData(0))
      const frameLevel = rms(frame)
      setLevel(frameLevel)
      const result = updatePhraseDetector(capture.detector, frameLevel, frameMs)
      capture.detector = result.state
      setIsSpeaking(result.state.inPhrase)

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
    setElapsedSeconds(0)
    setIsListening(true)
  }

  function stop() {
    const capture = captureRef.current
    captureRef.current = null
    setIsListening(false)
    setIsSpeaking(false)
    setLevel(0)
    if (capture === null) {
      return
    }
    // Stopped in the middle of a phrase: send what was said.
    if (capture.detector.inPhrase && capture.detector.speechMs >= defaultPhraseSettings.minSpeechMs) {
      enqueuePhrase(concatSamples(capture.phraseFrames), capture.audioContext.sampleRate)
    }
    releaseCapture(capture)
  }

  const status: DictationStatus = isListening ? 'listening' : pendingPhrases > 0 ? 'finishing' : 'idle'

  return {
    status,
    level,
    /** Voice heard right now (inside a phrase). */
    isSpeaking,
    /** Seconds since listening started. */
    elapsedSeconds,
    /** Phrases captured and not yet written into the box. */
    pendingPhrases,
    toggle: () => {
      if (isListening) {
        stop()
      } else {
        void start()
      }
    },
  }
}

function releaseCapture(capture: Capture | null) {
  if (capture === null) {
    return
  }
  window.clearInterval(capture.clockTimer)
  capture.processor.onaudioprocess = null
  capture.source.disconnect()
  capture.processor.disconnect()
  for (const track of capture.stream.getTracks()) {
    track.stop()
  }
  void capture.audioContext.close()
}
