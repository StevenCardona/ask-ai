/** A stored PDF (`GET /api/documents`). */
export interface DocumentItem {
  id: string
  fileName: string
  pageCount: number
  sizeBytes: number
  usedOcr: boolean
  createdAt: string
}
