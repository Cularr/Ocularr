import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import useWorkFiles, { WorkFileFilter } from './useWorkFiles';
import { WorkFile } from './WorkFile';

export const WorkFileContext = createContext<
  ReadonlyArray<WorkFile> | undefined
>(undefined);

export default function WorkFileProvider({
  children,
  ...filter
}: PropsWithChildren<WorkFileFilter>) {
  const { data } = useWorkFiles(filter);

  return (
    <WorkFileContext.Provider value={data}>{children}</WorkFileContext.Provider>
  );
}

function useWorkFileFromContext(id: number | undefined) {
  const workFiles = useContext(WorkFileContext);

  return useMemo(() => {
    if (id === undefined) {
      return undefined;
    }

    return workFiles?.find((item) => item.id === id);
  }, [id, workFiles]);
}

export function useWorkFile(id: number | undefined) {
  const hasWorkFileContext = !!useContext(WorkFileContext);
  const contextWorkFile = useWorkFileFromContext(id);

  const { data } = useWorkFiles({
    workFileIds: id && !hasWorkFileContext ? [id] : [],
  });

  return contextWorkFile ?? data.find((item) => item.id === id);
}

export function useWorkFilesById(ids: number[]) {
  const workFiles = useContext(WorkFileContext);

  const { data } = useWorkFiles({
    workFileIds: workFiles ? [] : ids,
  });

  return useMemo(
    () => (workFiles ?? data).filter((item) => ids.includes(item.id)),
    [ids, workFiles, data]
  );
}

export interface SeriesWorkFile {
  count: number;
  worksWithFiles: number;
}
