import { describe, expect, it } from 'vitest'
import { readServerSentEvents, type ServerSentEvent } from './readServerSentEvents'

function streamResponse(chunks: string[]): Response {
  const encoder = new TextEncoder()
  const body = new ReadableStream<Uint8Array>({
    start(controller) {
      for (const chunk of chunks) {
        controller.enqueue(encoder.encode(chunk))
      }
      controller.close()
    },
  })
  return new Response(body, { headers: { 'Content-Type': 'text/event-stream' } })
}

async function collect(chunks: string[]): Promise<ServerSentEvent[]> {
  const events: ServerSentEvent[] = []
  await readServerSentEvents(streamResponse(chunks), (serverSentEvent) => {
    events.push(serverSentEvent)
  })
  return events
}

describe('readServerSentEvents', () => {
  it('reads several events from one chunk', async () => {
    const events = await collect([
      'event: status\ndata: {"step":"searching"}\n\nevent: delta\ndata: {"text":"Hola"}\n\n',
    ])

    expect(events).toEqual([
      { name: 'status', data: { step: 'searching' } },
      { name: 'delta', data: { text: 'Hola' } },
    ])
  })

  it('joins an event split across chunks, even inside a line', async () => {
    const events = await collect(['event: upl', 'oaded\ndata: {"fileName":"a.p', 'df","remaining":1}\n', '\n'])

    expect(events).toEqual([{ name: 'uploaded', data: { fileName: 'a.pdf', remaining: 1 } }])
  })

  it('accepts CRLF line endings', async () => {
    const events = await collect(['event: done\r\ndata: {"uploaded":2}\r\n\r\n'])

    expect(events).toEqual([{ name: 'done', data: { uploaded: 2 } }])
  })

  it('decodes escaped non-ASCII characters', async () => {
    const events = await collect(['event: status\ndata: {"message":"Procesando cami\\u00f3n.pdf (1 de 1)…"}\n\n'])

    expect(events).toEqual([{ name: 'status', data: { message: 'Procesando camión.pdf (1 de 1)…' } }])
  })

  it('decodes a multi-byte character split between chunks', async () => {
    const encoded = new TextEncoder().encode('event: delta\ndata: {"text":"ó"}\n\n')
    const splitAt = encoded.indexOf(0xc3) + 1
    const body = new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(encoded.slice(0, splitAt))
        controller.enqueue(encoded.slice(splitAt))
        controller.close()
      },
    })
    const events: ServerSentEvent[] = []

    await readServerSentEvents(new Response(body), (serverSentEvent) => {
      events.push(serverSentEvent)
    })

    expect(events).toEqual([{ name: 'delta', data: { text: 'ó' } }])
  })

  it('dispatches the last event without a trailing blank line', async () => {
    const events = await collect(['event: done\ndata: {"uploaded":0}'])

    expect(events).toEqual([{ name: 'done', data: { uploaded: 0 } }])
  })
})
