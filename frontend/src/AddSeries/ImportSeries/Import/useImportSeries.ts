import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { invalidateRootFolders } from 'RootFolder/useRootFolders';
import Series from 'Series/Series';
import {
  getImportSeriesItems,
  ImportSeriesItem,
  removeImportSeriesItemByPath,
} from './importSeriesStore';

function getSeriesPath(item: ImportSeriesItem, folder: string) {
  if (!item.groupKey) {
    return item.path;
  }

  const separator = item.path.includes('\\') ? '\\' : '/';
  const rootFolderPath = item.path.substring(
    0,
    item.path.lastIndexOf(separator)
  );

  return `${rootFolderPath}${separator}${folder}`;
}

export const useImportSeries = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Series[], Series[]>({
    path: '/series/import',
    method: 'POST',
    mutationOptions: {
      onSuccess: (data, newSeries) => {
        invalidateRootFolders(queryClient);
        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return data;
          }

          const returnedIds = new Set(data.map((series) => series.id));
          const cached = new Map(
            oldSeries.map((series) => [series.id, series])
          );

          return [
            ...oldSeries.filter((series) => !returnedIds.has(series.id)),
            ...data.map((series) => {
              const existing = cached.get(series.id);

              return existing
                ? {
                    ...series,
                    collections: existing.collections,
                    selectedCollectionId: existing.selectedCollectionId,
                  }
                : series;
            }),
          ];
        });

        newSeries.forEach((series) => {
          removeImportSeriesItemByPath(series.path);
        });
      },
      onError: () => {
        invalidateRootFolders(queryClient);
        queryClient.invalidateQueries({ queryKey: ['/series'] });
      },
    },
  });

  const importSeries = useCallback(
    (ids: string[]) => {
      const items = getImportSeriesItems(ids);

      const allNewSeries = ids.reduce<Series[]>((acc, id) => {
        const item = items.find((i) => i.id === id);
        const selectedSeries = item?.selectedSeries;

        if (!selectedSeries) {
          return acc;
        }

        const added = acc.find(
          (a) => a.foreignSeriesId === selectedSeries.foreignSeriesId
        );

        if (added) {
          if (item.groupKey && added.addOptions) {
            added.addOptions.unsortedFiles = [
              ...(added.addOptions.unsortedFiles ?? []),
              ...(item.files ?? []),
            ];
          }
        } else {
          const newSeries: Series = {
            ...selectedSeries,
            monitorNewItems: 'all',
            qualityProfileId: item.qualityProfileId,
            path: getSeriesPath(item, selectedSeries.folder),
            editionProfileId: item.editionProfileId,
            language: item.language,
            volumeFolder: item.volumeFolder,
            addOptions: {
              monitor: item.monitor,
              searchForMissingChapters: false,
              searchForCutoffUnmetChapters: false,
              unsortedFiles: item.files,
            },
            tags: [],
          };

          acc.push(newSeries);
        }

        return acc;
      }, []);

      if (allNewSeries.length > 0) {
        mutate(allNewSeries);
      }
    },
    [mutate]
  );

  return {
    isImporting: isPending,
    importError: error,
    importSeries,
  };
};
