import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useMemo } from 'react';
import usePrevious from 'Helpers/Hooks/usePrevious';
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
import { sortByProp } from 'Utilities/Array/sortByProp';
import { PLUGINS_PATH } from './usePlugins';

export interface PluginSourceModel extends Provider {
  pluginOwner?: string;
  pluginName?: string;
  pluginId?: number;
}

const PATH = '/pluginsource';

const useInvalidatePlugins = () => {
  const queryClient = useQueryClient();

  return useCallback(() => {
    queryClient.invalidateQueries({ queryKey: [PLUGINS_PATH] });
  }, [queryClient]);
};

export const useSortedPluginSources = () => {
  const result = usePluginSources();

  const sortedData = useMemo(
    () => [...result.data].sort(sortByProp('name')),
    [result.data]
  );

  return {
    ...result,
    data: sortedData,
  };
};

export const usePluginSources = () => {
  return useProviderSettings<PluginSourceModel>({
    path: PATH,
  });
};

export const useManagePluginSource = (
  id: number | undefined,
  selectedSchema?: SelectedSchema
) => {
  const schema = useSelectedSchema<PluginSourceModel>(PATH, selectedSchema);
  const invalidatePlugins = useInvalidatePlugins();

  if (selectedSchema && !schema) {
    throw new Error('A selected schema is required to manage a plugin source');
  }

  const defaultProvider = useMemo(() => {
    if (selectedSchema && schema) {
      return {
        ...schema,
        name: schema.implementationName,
      };
    }

    return {} as PluginSourceModel;
  }, [schema, selectedSchema]);

  const manage = useManageProviderSettings<PluginSourceModel>(
    id,
    defaultProvider,
    PATH
  );

  const { isSaving, saveError } = manage;
  const wasSaving = usePrevious(isSaving);

  useEffect(() => {
    if (wasSaving && !isSaving && !saveError) {
      invalidatePlugins();
    }
  }, [isSaving, wasSaving, saveError, invalidatePlugins]);

  return manage;
};

export const useDeletePluginSource = (id: number) => {
  const { deleteProvider, ...result } = useDeleteProvider<PluginSourceModel>(
    id,
    PATH
  );
  const invalidatePlugins = useInvalidatePlugins();

  const deletePluginSource = useCallback(() => {
    deleteProvider(undefined, { onSuccess: invalidatePlugins });
  }, [deleteProvider, invalidatePlugins]);

  return {
    ...result,
    deletePluginSource,
  };
};

export const usePluginSourceSchema = (enabled: boolean = true) => {
  return useProviderSchema<PluginSourceModel>(PATH, enabled);
};
