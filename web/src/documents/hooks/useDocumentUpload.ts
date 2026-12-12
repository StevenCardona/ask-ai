import { useEffect, useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { useToast } from '@/shared/hooks/useToast'
import type { UploadFileRow } from '../models/upload'
import { addToSelection } from '../utils/fileSelection'
import { applyUploadEvent, countSettledRows, createUploadRows } from '../utils/uploadRows'
import { useUploadDocuments } from './useUploadDocuments'

/**
 * Upload logic of the documents page: selection, live rows, summary toast and the tab-close warning.
 * Leaving the page does not abort the upload: the API keeps processing and the list refreshes when it ends.
 */
export function useDocumentUpload() {
  const showToast = useToast()
  const [selectedFiles, setSelectedFiles] = useState<File[]>([])
  const [ignoredFileNames, setIgnoredFileNames] = useState<string[]>([])
  const [uploadRows, setUploadRows] = useState<UploadFileRow[]>([])

  const uploadMutation = useUploadDocuments((uploadEvent) => {
    if (uploadEvent.name === 'done') {
      showToast({ tone: uploadEvent.data.failed.length === 0 ? 'success' : 'error', message: uploadEvent.data.message })
      return
    }
    setUploadRows((currentRows) => applyUploadEvent(currentRows, uploadEvent))
  })
  const isUploading = uploadMutation.isPending

  useEffect(() => {
    if (!isUploading) {
      return
    }
    const warnBeforeUnload = (beforeUnloadEvent: BeforeUnloadEvent) => {
      beforeUnloadEvent.preventDefault()
    }
    window.addEventListener('beforeunload', warnBeforeUnload)
    return () => {
      window.removeEventListener('beforeunload', warnBeforeUnload)
    }
  }, [isUploading])

  function addFiles(incomingFiles: File[]) {
    const selection = addToSelection(selectedFiles, incomingFiles)
    setSelectedFiles(selection.files)
    setIgnoredFileNames(selection.ignoredFileNames)
  }

  function removeFile(fileName: string) {
    setSelectedFiles(selectedFiles.filter((file) => file.name !== fileName))
  }

  function startUpload() {
    const filesToUpload = selectedFiles
    setUploadRows(createUploadRows(filesToUpload))
    setSelectedFiles([])
    setIgnoredFileNames([])
    uploadMutation.mutate(filesToUpload, {
      onError: (uploadError) => {
        // ApiError = refused before the stream started (400, 413, 429…): nothing was processed, keep the selection.
        // Anything else broke the stream halfway: keep the rows that already arrived.
        if (uploadError instanceof ApiError) {
          setUploadRows([])
          setSelectedFiles(filesToUpload)
        }
        showToast({ tone: 'error', message: uploadError instanceof ApiError ? uploadError.detail : es.errors.network })
      },
    })
  }

  return {
    selectedFiles,
    ignoredFileNames,
    uploadRows,
    settledCount: countSettledRows(uploadRows),
    isUploading,
    addFiles,
    removeFile,
    startUpload,
    closeProgress: () => {
      setUploadRows([])
    },
  }
}
