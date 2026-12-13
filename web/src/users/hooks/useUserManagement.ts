import { useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { useToast } from '@/shared/hooks/useToast'
import type { PortalUser, UserFormErrors, UserFormValues } from '../models/user'
import { fieldForErrorCode } from '../utils/userForm'
import { useCreateUser } from './useCreateUser'
import { useDeleteUser } from './useDeleteUser'
import { useUpdateUser } from './useUpdateUser'
import { useUpdateUserStatus } from './useUpdateUserStatus'

/**
 * Logic of the users page: the create / edit dialog (API errors placed under their field), activate / deactivate
 * (deactivating asks first) and delete (asks first), with toasts.
 */
export function useUserManagement() {
  const showToast = useToast()
  const createMutation = useCreateUser()
  const updateMutation = useUpdateUser()
  const statusMutation = useUpdateUserStatus()
  const deleteMutation = useDeleteUser()
  const [formTarget, setFormTarget] = useState<{ user: PortalUser | null } | null>(null)
  const [serverErrors, setServerErrors] = useState<UserFormErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [userToDeactivate, setUserToDeactivate] = useState<PortalUser | null>(null)
  const [userToDelete, setUserToDelete] = useState<PortalUser | null>(null)

  function openForm(user: PortalUser | null) {
    setServerErrors({})
    setFormError(null)
    setFormTarget({ user })
  }

  function showFormError(saveError: unknown) {
    if (!(saveError instanceof ApiError)) {
      setFormError(es.errors.generic)
      return
    }
    const field = fieldForErrorCode(saveError.code)
    if (field === undefined) {
      setFormError(saveError.detail)
    } else {
      setServerErrors({ [field]: saveError.detail })
    }
  }

  function showError(actionError: unknown) {
    showToast({ tone: 'error', message: actionError instanceof ApiError ? actionError.detail : es.errors.generic })
  }

  function changeStatus(user: PortalUser, isActive: boolean) {
    statusMutation.mutate(
      { userId: user.id, isActive },
      {
        onSuccess: () => {
          showToast({
            tone: 'success',
            message: isActive ? es.users.activated(user.fullName) : es.users.deactivated(user.fullName),
          })
        },
        onError: showError,
        onSettled: () => {
          setUserToDeactivate(null)
        },
      },
    )
  }

  return {
    formTarget,
    serverErrors,
    formError,
    isSaving: createMutation.isPending || updateMutation.isPending,
    openCreate: () => {
      openForm(null)
    },
    openEdit: openForm,
    closeForm: () => {
      setFormTarget(null)
    },
    submitForm: (values: UserFormValues) => {
      setServerErrors({})
      setFormError(null)
      const editedUser = formTarget?.user ?? null
      const fullName = values.fullName.trim()
      const email = values.email.trim()
      const phoneNumber = values.phoneNumber.trim()
      if (editedUser === null) {
        createMutation.mutate(
          { fullName, email, phoneNumber, password: values.password },
          {
            onSuccess: (createdUser) => {
              setFormTarget(null)
              showToast({ tone: 'success', message: es.users.created(createdUser.fullName) })
            },
            onError: showFormError,
          },
        )
        return
      }
      updateMutation.mutate(
        {
          userId: editedUser.id,
          input: { fullName, email, phoneNumber, password: values.password.length > 0 ? values.password : null },
        },
        {
          onSuccess: () => {
            setFormTarget(null)
            showToast({ tone: 'success', message: es.users.updated })
          },
          onError: showFormError,
        },
      )
    },

    userToDeactivate,
    isChangingStatus: statusMutation.isPending,
    /** Deactivating asks first; activating happens right away. */
    toggleStatus: (user: PortalUser) => {
      if (user.isActive) {
        setUserToDeactivate(user)
      } else {
        changeStatus(user, true)
      }
    },
    confirmDeactivate: () => {
      if (userToDeactivate !== null) {
        changeStatus(userToDeactivate, false)
      }
    },
    cancelDeactivate: () => {
      setUserToDeactivate(null)
    },

    userToDelete,
    isDeleting: deleteMutation.isPending,
    startDelete: setUserToDelete,
    cancelDelete: () => {
      setUserToDelete(null)
    },
    confirmDelete: () => {
      if (userToDelete === null) {
        return
      }
      deleteMutation.mutate(userToDelete.id, {
        onSuccess: () => {
          showToast({ tone: 'success', message: es.users.deleted })
        },
        onError: showError,
        onSettled: () => {
          setUserToDelete(null)
        },
      })
    },
  }
}
