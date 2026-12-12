import { useQueries } from '@tanstack/react-query';
import { useMemo } from 'react';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import Series from 'Series/Series';
import fetchJson from 'Utilities/Fetch/fetchJson';
import getQueryPath from 'Utilities/Fetch/getQueryPath';
import getQueryString from 'Utilities/Fetch/getQueryString';
import { getEditionChoices } from 'Work/getEditionSource';
import Work from 'Work/Work';

function combineWorks(results: { data?: readonly Work[] }[]) {
  return results.every(({ data }) => data)
    ? results.flatMap(({ data }) => data ?? [])
    : [];
}

function hasCounterpart(
  series: Series | undefined,
  works: Work[],
  seriesWorks: readonly Work[]
) {
  const volumes = works.filter(({ kind }) => kind === 'volume');

  if (!series || series.collections.length < 2 || !volumes.length) {
    return false;
  }

  return (
    !seriesWorks.length ||
    volumes.some(
      ({ id }) => getEditionChoices(series, seriesWorks, [id]).length > 1
    )
  );
}

export default function useHasEditionChoices(
  items: InteractiveImport[],
  seriesMap: Map<number, Series>
) {
  const seriesIds = [
    ...new Set(items.flatMap(({ series }) => (series ? [series.id] : []))),
  ];
  const seriesWorks = useQueries({
    queries: seriesIds.map((seriesId) => ({
      queryKey: ['/work', { seriesId }],
      queryFn: async ({ signal }: { signal: AbortSignal }) =>
        fetchJson<Work[], unknown>({
          path: getQueryPath('/work') + getQueryString({ seriesId }),
          headers: {
            'X-Api-Key': window.Ocularr.apiKey,
            'X-Ocularr-Client': 'Ocularr',
          },
          signal,
        }),
    })),
    combine: combineWorks,
  });

  return useMemo(
    () =>
      items.some(({ series, works }) =>
        hasCounterpart(seriesMap.get(series?.id ?? 0), works, seriesWorks)
      ),
    [items, seriesMap, seriesWorks]
  );
}
