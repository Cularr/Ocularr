import { useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import DownloadProtocol from './DownloadProtocol';

export type DownloadProtocolKind =
  | 'usenet'
  | 'torrent'
  | 'web'
  | 'bridge'
  | 'other';

export interface DownloadProtocolInfo {
  protocol: DownloadProtocol;
  name: string;
  kind: DownloadProtocolKind;
}

export const OTHER_PROTOCOL_KINDS = [
  { kind: 'web', label: 'Web' },
  { kind: 'bridge', label: 'Bridge' },
  { kind: 'other', label: 'Other' },
] as const;

const DEFAULT_PROTOCOLS: DownloadProtocolInfo[] = [];

const useDownloadProtocols = () => {
  const { queryKey, ...result } = useApiQuery<DownloadProtocolInfo[]>({
    path: '/downloadprotocol',
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_PROTOCOLS,
  };
};

export const useProtocolGroups = <T extends { protocol: DownloadProtocol }>(
  items: ReadonlyArray<T>
) => {
  const { data, isLoading, isFetched, error } = useDownloadProtocols();

  const groups = useMemo(() => {
    const kinds = new Map(data.map((p) => [p.protocol, p.kind]));

    return items.reduce<Record<DownloadProtocolKind, T[]>>(
      (acc, item) => {
        acc[kinds.get(item.protocol) ?? 'other'].push(item);

        return acc;
      },
      { usenet: [], torrent: [], web: [], bridge: [], other: [] }
    );
  }, [data, items]);

  return {
    groups,
    isProtocolsLoading: isLoading,
    isProtocolsFetched: isFetched,
    protocolsError: error,
  };
};

export default useDownloadProtocols;
