import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useCallback, useMemo } from 'react';
import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import {
  useDeleteProvider,
  useManageProviderSettings,
  useProviderSettings,
} from 'Settings/useProviderSettings';
import fetchJson, { ApiError } from 'Utilities/Fetch/fetchJson';
import getQueryPath from 'Utilities/Fetch/getQueryPath';
import getQueryString from 'Utilities/Fetch/getQueryString';

export interface DelayProfileItem {
  protocol: string;
  name: string;
  allowed: boolean;
  delay: number;
}

export interface DelayProfile extends ModelBase {
  items: DelayProfileItem[];
  bypassIfHighestQuality: boolean;
  bypassIfAboveCustomFormatScore: boolean;
  minimumCustomFormatScore: number;
  order: number;
  tags: number[];
}

interface ReorderDelayProfilePayload {
  id: number;
  after?: number;
}

const PATH = '/delayprofile';

const DEFAULT_DELAY_PROFILE: DelayProfile = {
  id: 0,
  items: [],
  bypassIfHighestQuality: false,
  bypassIfAboveCustomFormatScore: false,
  minimumCustomFormatScore: 0,
  order: 0,
  tags: [],
};

export const useDelayProfiles = () => {
  return useProviderSettings<DelayProfile>({
    path: PATH,
  });
};

export const useSortedDelayProfiles = () => {
  const result = useDelayProfiles();

  const { defaultProfile, items } = useMemo(() => {
    const sorted = [...result.data].sort((a, b) => a.order - b.order);

    return sorted.reduce<{
      defaultProfile: DelayProfile | null;
      items: ReadonlyArray<DelayProfile>;
    }>(
      (acc, item) => {
        if (item.id === 1) {
          acc.defaultProfile = item;
        } else {
          acc.items = [...acc.items, item];
        }

        return acc;
      },
      { defaultProfile: null, items: [] }
    );
  }, [result.data]);

  return { ...result, defaultProfile, items };
};

export const useDelayProfilesWithIds = (ids: number[]) => {
  const { data } = useDelayProfiles();

  return data.filter((profile) => ids.includes(profile.id));
};

export const useDelayProfile = (id: number | undefined) => {
  const { data } = useDelayProfiles();

  if (id === undefined) {
    return undefined;
  }

  return data.find((profile) => profile.id === id);
};

export const useManageDelayProfile = (id: number | undefined) => {
  const { schema, isSchemaLoading, isSchemaFetched, schemaError } =
    useDelayProfileSchema(!id);

  const manage = useManageProviderSettings<DelayProfile>(id, schema, PATH);

  return {
    ...manage,
    isSchemaLoading: id ? false : isSchemaLoading,
    isSchemaFetched: id ? true : isSchemaFetched,
    schemaError: id ? undefined : schemaError,
  };
};

export const useDeleteDelayProfile = (id: number) => {
  const result = useDeleteProvider<DelayProfile>(id, PATH);

  return {
    ...result,
    deleteDelayProfile: result.deleteProvider,
  };
};

export const useDelayProfileSchema = (enabled: boolean) => {
  const { isLoading, isFetched, error, data } = useApiQuery<DelayProfile>({
    path: `${PATH}/schema`,
    queryOptions: {
      enabled,
    },
  });

  return {
    isSchemaLoading: isLoading,
    isSchemaFetched: isFetched,
    schemaError: error,
    schema: data ?? DEFAULT_DELAY_PROFILE,
  };
};

export const useReorderDelayProfile = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useMutation<
    DelayProfile[],
    ApiError,
    ReorderDelayProfilePayload
  >({
    mutationFn: async ({ id, after }) => {
      return fetchJson<DelayProfile[], void>({
        path:
          getQueryPath(`${PATH}/reorder/${id}`) +
          getQueryString(after == null ? {} : { after }),
        method: 'PUT',
        headers: {
          'X-Api-Key': window.Ocularr.apiKey,
          'X-Ocularr-Client': 'Ocularr',
        },
      });
    },
    onSuccess: (updatedProfiles) => {
      queryClient.setQueryData<DelayProfile[]>([PATH], updatedProfiles);
    },
  });

  const reorderDelayProfile = useCallback(
    (payload: ReorderDelayProfilePayload) => mutate(payload),
    [mutate]
  );

  return {
    reorderDelayProfile,
    isReordering: isPending,
    reorderError: error,
  };
};
