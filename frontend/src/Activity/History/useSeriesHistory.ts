import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useSeriesHistory = (
  seriesId: number,
  volumeNumber: number | undefined
) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: volumeNumber === undefined ? '/history/series' : '/history/volume',
    queryParams: {
      seriesId,
      volumeNumber,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useSeriesHistory;
