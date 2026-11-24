import { useQueryClient } from '@tanstack/react-query';
import AddSeries from 'AddSeries/AddSeries';
import { AddSeriesOptions } from 'AddSeries/addSeriesOptionsStore';
import useApiMutation, {
  addOrUpdateQueryClientItem,
} from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Language from 'Language/Language';
import Series from 'Series/Series';
import { getContentRatings } from 'Settings/MetadataSource/contentRatings';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';

interface AddSeriesPayload
  extends AddSeries,
    Omit<
      AddSeriesOptions,
      'monitor' | 'searchForMissingChapters' | 'searchForCutoffUnmetChapters'
    > {
  language: Language;
}

const DEFAULT_SERIES: AddSeries[] = [];

export const useLookupSeries = (
  query: string,
  language: Language,
  isEnabled = true,
  path?: string,
  groupKey?: string
) => {
  const { maxContentRating } = useMetadataSourceSettingsValues();
  const contentRatings = maxContentRating
    ? getContentRatings(maxContentRating)
    : undefined;

  const result = useApiQuery<AddSeries[]>({
    path: '/series/lookup',
    queryParams: {
      term: query,
      language: language.id,
      ...(contentRatings ? { contentRatings } : {}),
      ...(path ? { path } : {}),
      ...(path && groupKey ? { groupKey } : {}),
    },
    queryOptions: {
      enabled: isEnabled && !!query,
      // Disable refetch on window focus to prevent refetching when the user switch tabs
      refetchOnWindowFocus: false,
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_SERIES,
  };
};

export const useAddSeries = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Series, AddSeriesPayload>(
    {
      path: '/series',
      method: 'POST',
      mutationOptions: {
        onSuccess: (newSeries) => {
          queryClient.setQueryData<Series[]>(['/series'], (oldSeries = []) =>
            addOrUpdateQueryClientItem(oldSeries, newSeries, 'id')
          );
        },
      },
    }
  );

  return {
    isAdding: isPending,
    addError: error,
    addSeries: mutate,
  };
};
