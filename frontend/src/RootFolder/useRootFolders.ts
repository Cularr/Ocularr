import { QueryClient, useQueryClient } from '@tanstack/react-query';
import ModelBase from 'App/ModelBase';
import useApiMutation, {
  addOrUpdateQueryClientItem,
} from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import { MonitorNewItems, SeriesMonitor } from 'Series/Series';
import { useManageProviderSettings } from 'Settings/useProviderSettings';

export interface UnmappedFolder {
  name: string;
  path: string;
  relativePath: string;
}

export interface UnsortedItem extends UnmappedFolder {
  groupKey: string;
  files: string[];
  fileCount: number;
  reason?: string;
}

export interface RootFolder extends ModelBase {
  id: number;
  path: string;
  accessible: boolean;
  isEmpty: boolean;
  freeSpace?: number;
  defaultQualityProfileId: number;
  defaultEditionProfileId: number;
  defaultMonitorOption: SeriesMonitor;
  defaultNewItemMonitorOption: MonitorNewItems;
  defaultTags: number[];
  unmappedFolders: UnmappedFolder[];
  unsortedItems?: UnsortedItem[];
}

interface AddRootFolder {
  path: string;
}

const DEFAULT_ROOT_FOLDERS: RootFolder[] = [];

const NEW_ROOT_FOLDER: RootFolder = {
  id: 0,
  path: '',
  accessible: true,
  isEmpty: true,
  defaultQualityProfileId: 0,
  defaultEditionProfileId: 0,
  defaultMonitorOption: 'all',
  defaultNewItemMonitorOption: 'all',
  defaultTags: [],
  unmappedFolders: [],
};

export const invalidateRootFolders = (queryClient: QueryClient) =>
  queryClient.invalidateQueries({
    predicate: ({ queryKey }) =>
      typeof queryKey[0] === 'string' && queryKey[0].startsWith('/rootFolder'),
  });

const useRootFolders = () => {
  const result = useApiQuery<RootFolder[]>({
    path: '/rootFolder',
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_ROOT_FOLDERS,
  };
};

export const useRootFolder = (id: number, timeout: boolean) => {
  const result = useApiQuery<RootFolder>({
    path: `/rootFolder/${id}`,
    queryParams: { timeout },
    queryOptions: {
      // Disable refetch on window focus to prevent refetching when the user switch tabs
      refetchOnWindowFocus: false,
    },
  });

  return {
    ...result,
    data: result.data,
  };
};

export default useRootFolders;

export const useDeleteRootFolder = (id: number) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<unknown, void>({
    path: `/rootFolder/${id}`,
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/rootFolder'] });
      },
    },
  });

  return {
    deleteRootFolder: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useAddRootFolder = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error, data } = useApiMutation<
    RootFolder,
    AddRootFolder
  >({
    path: '/rootFolder',
    method: 'POST',
    mutationOptions: {
      onSuccess: (newRootFolder) => {
        queryClient.setQueryData<RootFolder[]>(
          ['/rootFolder'],
          (oldRootFolders = []) =>
            addOrUpdateQueryClientItem(oldRootFolders, newRootFolder, 'id')
        );
      },
    },
  });

  return {
    addRootFolder: mutate,
    isAdding: isPending,
    addError: error,
    newRootFolder: data,
  };
};

export const useManageRootFolder = (id: number) => {
  return useManageProviderSettings<RootFolder>(
    id,
    NEW_ROOT_FOLDER,
    '/rootFolder'
  );
};
