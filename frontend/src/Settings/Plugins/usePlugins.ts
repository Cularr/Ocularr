import { useQueryClient } from '@tanstack/react-query';
import { useMemo } from 'react';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { SortDirection } from 'Helpers/Props/sortDirections';
import {
  SelectedSchema,
  useProviderSchema,
  useSelectedSchema,
} from 'Settings/useProviderSchema';
import {
  useDeleteProvider,
  useManageProviderSettings,
  useProviderSettings,
} from 'Settings/useProviderSettings';
import Provider from 'typings/Provider';
import { ApiError } from 'Utilities/Fetch/fetchJson';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';

export type PluginState = 'loaded' | 'failedToLoad' | 'missing';

export interface PluginModel extends Provider {
  owner?: string;
  state: PluginState;
  githubUrl?: string;
  installedVersion?: string;
  pendingVersion?: string;
  pendingRemoval: boolean;
  availableVersion?: string;
  updateError?: string;
  rollbackReason?: string;
  updateAvailable: boolean;
  autoUpdate: boolean;
  sourceId?: number;
  sourceName?: string;
  unknownSource: boolean;
}

interface BulkEditPluginsPayload {
  ids: number[];
  autoUpdate?: boolean;
}

interface BulkDeletePluginsPayload {
  ids: number[];
}

export const PLUGINS_PATH = '/system/plugins';

export const usePluginsData = () => {
  const { data } = usePlugins();

  return data;
};

const SORT_PREDICATES = {
  name: (item: PluginModel) => item.name.toLowerCase(),
};

export const useSortedPlugins = (
  sortKey: keyof PluginModel = 'name',
  sortDirection: SortDirection = 'ascending'
) => {
  const result = usePlugins();

  const sortedData = useMemo(
    () =>
      clientSideFilterAndSort<PluginModel, never, typeof SORT_PREDICATES>(
        result.data,
        {
          sortKey,
          sortDirection,
          secondarySortKey: 'name',
          secondarySortDirection: 'ascending',
          sortPredicates: SORT_PREDICATES,
        }
      ).data,
    [result.data, sortKey, sortDirection]
  );

  return {
    ...result,
    data: sortedData,
  };
};

export const usePlugins = () => {
  return useProviderSettings<PluginModel>({
    path: PLUGINS_PATH,
  });
};

export const useManagePlugin = (
  id: number | undefined,
  selectedSchema?: SelectedSchema
) => {
  const schema = useSelectedSchema<PluginModel>(PLUGINS_PATH, selectedSchema);

  if (selectedSchema && !schema) {
    throw new Error('A selected schema is required to manage a plugin');
  }

  const manage = useManageProviderSettings<PluginModel>(
    id,
    selectedSchema && schema ? schema : ({} as PluginModel),
    PLUGINS_PATH
  );

  return manage;
};

export const useDeletePlugin = (id: number) => {
  const result = useDeleteProvider<PluginModel>(id, PLUGINS_PATH);

  return {
    ...result,
    deletePlugin: result.deleteProvider,
  };
};

export const usePluginSchema = (enabled: boolean = true) => {
  return useProviderSchema<PluginModel>(PLUGINS_PATH, enabled);
};

export const useBulkEditPlugins = (
  onSuccess?: () => void,
  onError?: (error: ApiError) => void
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    PluginModel[],
    BulkEditPluginsPayload
  >({
    path: `${PLUGINS_PATH}/bulk`,
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedPlugins) => {
        queryClient.setQueryData<PluginModel[]>(
          [PLUGINS_PATH],
          (oldPlugins) => {
            if (!oldPlugins) {
              return oldPlugins;
            }

            return oldPlugins.map((plugin) => {
              const updatedPlugin = updatedPlugins.find(
                (updated) => updated.id === plugin.id
              );

              return updatedPlugin ? { ...plugin, ...updatedPlugin } : plugin;
            });
          }
        );
        onSuccess?.();
      },
      onError,
    },
  });

  return {
    bulkEditPlugins: mutate,
    isSaving: isPending,
    bulkError: error,
  };
};

export const useBulkDeletePlugins = (
  onSuccess?: () => void,
  onError?: (error: ApiError) => void
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    BulkDeletePluginsPayload
  >({
    path: `${PLUGINS_PATH}/bulk`,
    method: 'DELETE',
    mutationOptions: {
      onSuccess: (_, variables) => {
        const deletedIds = new Set(variables.ids);

        queryClient.setQueryData<PluginModel[]>(
          [PLUGINS_PATH],
          (oldPlugins) => {
            if (!oldPlugins) {
              return oldPlugins;
            }

            return oldPlugins.filter((plugin) => !deletedIds.has(plugin.id));
          }
        );
        onSuccess?.();
      },
      onError,
    },
  });

  return {
    bulkDeletePlugins: mutate,
    isDeleting: isPending,
    bulkDeleteError: error,
  };
};
