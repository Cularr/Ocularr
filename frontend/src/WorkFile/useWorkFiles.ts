import { useQueryClient } from '@tanstack/react-query';
import { showMessage } from 'App/messagesStore';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import { getQueryKey, WorkEntity } from 'Work/useWork';
import { WorkFile } from './WorkFile';

const DEFAULT_WORK_FILES: WorkFile[] = [];

interface SeriesWorkFiles {
  seriesId: number;
}

interface WorkFileIds {
  workFileIds: number[];
}

export type WorkFileFilter = SeriesWorkFiles | WorkFileIds;

const useWorkFiles = (params: WorkFileFilter) => {
  const result = useApiQuery<WorkFile[]>({
    path: '/workFile',
    queryParams: { ...params },
    queryOptions: {
      enabled:
        ('seriesId' in params && params.seriesId !== undefined) ||
        ('workFileIds' in params && params.workFileIds?.length > 0),
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_WORK_FILES,
    hasWorkFiles: !!result.data?.length,
  };
};

export default useWorkFiles;

export const useDeleteWorkFile = (id: number, workEntity: WorkEntity) => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, void, boolean>({
    path: `/workFile/${id}`,
    method: 'DELETE',
    getRequest: (deleteLinked) => ({ queryParams: { deleteLinked } }),
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/workFile'] });
        const workQueryKey = getQueryKey(workEntity);

        if (workQueryKey) {
          queryClient.invalidateQueries({ queryKey: workQueryKey });
        }
      },
    },
  });

  return {
    deleteWorkFile: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useDeleteWorkFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, WorkFileIds>({
    path: '/workFile/bulk',
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/workFile'] });
        queryClient.invalidateQueries({ queryKey: ['/work'] });
      },
    },
  });

  return {
    deleteWorkFiles: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useUpdateWorkFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    unknown,
    Partial<WorkFile>[]
  >({
    path: '/workFile/bulk',
    method: 'PUT',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/workFile'] });
      },
    },
  });

  return {
    updateWorkFiles: mutate,
    isUpdating: isPending,
    updateError: error,
  };
};

interface WorkFileEdition {
  workFileIds: number[];
  collectionId: number;
}

export const useMoveWorkFilesToEdition = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<unknown, WorkFileEdition>(
    {
      path: '/workFile/edition',
      method: 'PUT',
      mutationOptions: {
        onSuccess: () => {
          queryClient.invalidateQueries({ queryKey: ['/workFile'] });
          queryClient.invalidateQueries({ queryKey: ['/work'] });
          queryClient.invalidateQueries({ queryKey: ['/calendar'] });
        },
        onError: (error, { workFileIds }) =>
          showMessage({
            id: -workFileIds[0],
            name: 'changeEdition',
            message: getErrorMessage(error, translate('ChangeEdition')),
            type: 'error',
            hideAfter: 10,
          }),
      },
    }
  );

  return {
    moveToEdition: mutate,
    isMoving: isPending,
    moveError: error,
  };
};
