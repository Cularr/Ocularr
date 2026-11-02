import useApiQuery from 'Helpers/Hooks/useApiQuery';

const DEFAULT_SOURCE_CREDITS: SourceCredit[] = [];

export interface SourceCredit {
  code: string;
  title: string;
  text?: string;
  iconUrl?: string;
}

const useSourceCredits = () => {
  const { queryKey, ...result } = useApiQuery<SourceCredit[]>({
    path: '/sourcecredit',
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_SOURCE_CREDITS,
  };
};

export default useSourceCredits;
