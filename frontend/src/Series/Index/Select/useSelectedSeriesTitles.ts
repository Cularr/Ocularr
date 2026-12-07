import { orderBy } from 'lodash';
import { useMemo } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Series from 'Series/Series';
import useSeries from 'Series/useSeries';

function useSelectedSeriesTitles() {
  const { data: allSeries } = useSeries();
  const { useSelectedIds } = useSelect<Series>();
  const seriesIds = useSelectedIds();

  const seriesTitles = useMemo(() => {
    const series = seriesIds.reduce((acc: Series[], id) => {
      const s = allSeries.find((s) => s.id === id);

      if (s) {
        acc.push(s);
      }

      return acc;
    }, []);

    const sorted = orderBy(series, ['sortTitle']);

    return sorted.map(({ id, title }) => ({ id, title }));
  }, [allSeries, seriesIds]);

  return { seriesIds, seriesTitles };
}

export default useSelectedSeriesTitles;
