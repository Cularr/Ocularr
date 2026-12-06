import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useState } from 'react';
import { type Error } from 'App/State/AppSectionState';
import requestAction from 'Utilities/requestAction';

interface ProviderActionResult {
  [key: string]: unknown;
}

type ProviderActionResponse = ProviderActionResult & {
  refreshOptions?: boolean;
};

type RefreshStage = 'none' | 'pending' | 'ready';

interface ProviderActionState {
  isRunning: boolean;
  result: ProviderActionResult | null;
  error: Error | null;
}

interface ProviderActionParams {
  name: string;
  provider: string;
  providerData: Record<string, unknown>;
  section?: string;
}

const defaultState: ProviderActionState = {
  isRunning: false,
  result: null,
  error: null,
};

function getActionError(error: Error): Error {
  if (error.status === 400 && !Array.isArray(error.responseJSON)) {
    return { responseJSON: error.responseJSON };
  }

  return error;
}

function useProviderAction({
  name,
  provider,
  providerData,
  section,
}: ProviderActionParams) {
  const queryClient = useQueryClient();
  const [state, setState] = useState<ProviderActionState>(defaultState);
  const [refreshStage, setRefreshStage] = useState<RefreshStage>('none');

  const refreshProviderOptions = useCallback(() => {
    queryClient.invalidateQueries({
      predicate: (query) =>
        String(query.queryKey[0]).startsWith(`/${provider}/action/`),
    });
  }, [provider, queryClient]);

  const runAction = useCallback(async () => {
    setState({ isRunning: true, result: null, error: null });

    try {
      const { refreshOptions, ...result } = (await requestAction({
        action: name,
        provider,
        providerData,
        section,
      })) as ProviderActionResponse;

      setState({ isRunning: false, result, error: null });

      if (refreshOptions) {
        setRefreshStage('pending');
      }
    } catch (e) {
      setState({
        isRunning: false,
        result: null,
        error: getActionError(e as Error),
      });
    }
  }, [name, provider, providerData, section]);

  useEffect(() => {
    if (refreshStage === 'pending') {
      setRefreshStage('ready');
    } else if (refreshStage === 'ready') {
      setRefreshStage('none');
      refreshProviderOptions();
    }
  }, [refreshStage, refreshProviderOptions]);

  return {
    ...state,
    runAction,
  };
}

export default useProviderAction;
