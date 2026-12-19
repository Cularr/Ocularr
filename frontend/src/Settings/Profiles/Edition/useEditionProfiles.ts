import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import {
  useDeleteProvider,
  useManageProviderSettings,
  useProviderSettings,
} from 'Settings/useProviderSettings';
import translate from 'Utilities/String/translate';

export type EditionProfileItemType =
  | 'ordering'
  | 'language'
  | 'edition'
  | 'format'
  | 'mostVolumes';

export type EditionProfileMonitor = 'firstAvailable' | 'oneForEach' | 'all';

export interface EditionProfileItemModel {
  type: EditionProfileItemType;
  allowed: boolean;
  monitor: EditionProfileMonitor;
  values: string[];
}

export interface EditionProfileModel extends ModelBase {
  name: string;
  items: EditionProfileItemModel[];
}

export const MANUAL_EDITION_PROFILE_ID = 0;

const PATH = '/editionprofile';

const NEW_EDITION_PROFILE: EditionProfileModel = {
  id: 0,
  name: '',
  items: [],
};

export const useEditionProfiles = () => {
  return useProviderSettings<EditionProfileModel>({
    path: PATH,
    queryOptions: {
      staleTime: 30 * 1000,
    },
  });
};

export const useEditionProfilesData = () => {
  const { data } = useEditionProfiles();

  return data;
};

export const useEditionProfile = (id: number | undefined) => {
  const { data } = useEditionProfiles();

  if (id === undefined) {
    return undefined;
  }

  return data.find((profile) => profile.id === id);
};

export const useManageEditionProfile = (
  id: number | undefined,
  cloneId: number | undefined
) => {
  const needsSchema = !id && !cloneId;
  const { schema, isSchemaLoading, isSchemaFetched, schemaError } =
    useEditionProfileSchema(needsSchema);

  const profile = useEditionProfile(cloneId);

  if (cloneId && !profile) {
    throw new Error(`Edition Profile with ID ${cloneId} not found`);
  }

  const manage = useManageProviderSettings<EditionProfileModel>(
    id,
    cloneId && profile
      ? {
          ...profile,
          id: 0,
          name: translate('DefaultNameCopiedProfile', {
            name: profile.name,
          }),
        }
      : schema,
    PATH
  );

  return {
    ...manage,
    isSchemaLoading: needsSchema ? isSchemaLoading : false,
    isSchemaFetched: needsSchema ? isSchemaFetched : true,
    schemaError: needsSchema ? schemaError : undefined,
  };
};

export const useDeleteEditionProfile = (id: number) => {
  const result = useDeleteProvider<EditionProfileModel>(id, PATH);

  return {
    ...result,
    deleteEditionProfile: result.deleteProvider,
  };
};

export const useEditionProfileSchema = (enabled: boolean) => {
  const { isLoading, isFetched, error, data } =
    useApiQuery<EditionProfileModel>({
      path: `${PATH}/schema`,
      queryOptions: {
        enabled,
      },
    });

  return {
    isSchemaLoading: isLoading,
    isSchemaFetched: isFetched,
    schemaError: error,
    schema: data ?? NEW_EDITION_PROFILE,
  };
};
