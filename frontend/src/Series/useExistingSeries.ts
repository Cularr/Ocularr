import { useMemo } from 'react';
import useSeries from 'Series/useSeries';
import Guid from 'typings/Guid';

function useExistingSeries(foreignSeriesId: Guid | undefined) {
  const { data: series = [] } = useSeries();

  return useMemo(() => {
    if (foreignSeriesId == null) {
      return undefined;
    }

    return series.find((s) => s.foreignSeriesId === foreignSeriesId);
  }, [foreignSeriesId, series]);
}

export default useExistingSeries;
