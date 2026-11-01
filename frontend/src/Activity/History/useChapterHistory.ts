import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useChapterHistory = (workId: number) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: '/history/chapter',
    queryParams: {
      workId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useChapterHistory;
