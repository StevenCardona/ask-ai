// Limits checked before sending (docs/context/bc/api-reference.md §5).
// When a backend value changes, change it here too.

/** `assistant.json` → `Assistant:MaxQuestionChars` */
export const maxQuestionChars = 1000

/** `appsettings.json` → `Upload:MaxSizeMb` (whole batch) */
export const maxUploadBatchBytes = 50 * 1024 * 1024

/** `appsettings.json` → `Audio:MaxSeconds` */
export const maxAudioClipSeconds = 60

/** `appsettings.json` → `Audio:MaxSizeMb` */
export const maxAudioClipBytes = 10 * 1024 * 1024

/** `appsettings.json` → `Audio:MaxPreviousTextChars` */
export const maxPreviousTextChars = 500

/** Fixed in the backend */
export const maxConversationTitleChars = 200
export const maxConversationTags = 10
export const maxConversationTagChars = 30

/** `appsettings.json` → `Security:MinPasswordLength` */
export const minPasswordLength = 10

/** Fixed in the API (users) */
export const maxUserNameChars = 150
export const maxUserEmailChars = 256
export const maxUserPhoneChars = 30
