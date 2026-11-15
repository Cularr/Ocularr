import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useSeriesHistory = (
  seriesId: number,
  volumeWorkId: number | undefined
) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: volumeWorkId === undefined ? '/history/series' : '/history/volume',
    queryParams: {
      seriesId,
      volumeWorkId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useSeriesHistory;
