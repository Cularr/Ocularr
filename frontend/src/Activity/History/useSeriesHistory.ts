import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useSeriesHistory = (
  seriesId: number,
  volumeWorkId: number | undefined,
  volumeNumber?: number
) => {
  const { data, ...result } = useApiQuery<History[]>({
    path:
      volumeWorkId === undefined && volumeNumber === undefined
        ? '/history/series'
        : '/history/volume',
    queryParams: {
      seriesId,
      volumeWorkId,
      volumeNumber,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useSeriesHistory;
