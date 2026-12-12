import { describe, expect, it } from 'vitest'
import type { UploadFileRow } from '../models/upload'
import { applyUploadEvent, countSettledRows, createUploadRows } from '../utils/uploadRows'

const initialRows = createUploadRows([new File(['%PDF-'], 'a.pdf'), new File(['%PDF-'], 'b.pdf')])

describe('upload rows', () => {
  it('starts every selected file as waiting', () => {
    expect(initialRows).toEqual([
      { fileName: 'a.pdf', status: 'waiting' },
      { fileName: 'b.pdf', status: 'waiting' },
    ])
  })

  it('follows a file from started to uploaded with the backend messages', () => {
    const startedRows = applyUploadEvent(initialRows, {
      name: 'started',
      data: { fileName: 'a.pdf', message: 'Procesando a.pdf (1 de 2)…', position: 1, total: 2 },
    })
    const uploadedRows = applyUploadEvent(startedRows, {
      name: 'uploaded',
      data: { fileName: 'a.pdf', message: 'a.pdf cargado. Faltan 1.', documentId: 'd1', pageCount: 3, usedOcr: false },
    })

    expect(startedRows[0]).toEqual({ fileName: 'a.pdf', status: 'processing', message: 'Procesando a.pdf (1 de 2)…' })
    expect(uploadedRows[0]).toEqual({ fileName: 'a.pdf', status: 'uploaded', message: 'a.pdf cargado. Faltan 1.' })
    expect(uploadedRows[1].status).toBe('waiting')
  })

  it('marks a failure that will be retried, and a final failure', () => {
    const retryingRows = applyUploadEvent(initialRows, {
      name: 'failed',
      data: {
        fileName: 'b.pdf',
        message: 'No se pudo procesar b.pdf.',
        code: 'document.processing_failed',
        willRetry: true,
      },
    })
    const failedRows = applyUploadEvent(retryingRows, {
      name: 'failed',
      data: {
        fileName: 'b.pdf',
        message: 'No se pudo procesar b.pdf.',
        code: 'document.processing_failed',
        willRetry: false,
      },
    })

    expect(retryingRows[1].status).toBe('retrying')
    expect(failedRows[1].status).toBe('failed')
  })

  it('adds a file the rows do not know', () => {
    const rows = applyUploadEvent(initialRows, {
      name: 'failed',
      data: {
        fileName: 'notas.txt',
        message: 'notas.txt: Solo se permiten archivos PDF.',
        code: 'document.not_pdf',
        willRetry: false,
      },
    })

    expect(rows).toHaveLength(3)
    expect(rows[2]).toEqual({
      fileName: 'notas.txt',
      status: 'failed',
      message: 'notas.txt: Solo se permiten archivos PDF.',
    })
  })

  it('counts only files that will not change any more', () => {
    const rows: UploadFileRow[] = [
      { fileName: 'a.pdf', status: 'uploaded' },
      { fileName: 'b.pdf', status: 'retrying' },
      { fileName: 'c.pdf', status: 'failed' },
      { fileName: 'd.pdf', status: 'processing' },
    ]

    expect(countSettledRows(rows)).toBe(2)
  })
})
