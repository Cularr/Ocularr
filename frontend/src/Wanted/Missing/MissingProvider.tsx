import React, { PropsWithChildren, useMemo } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import selectUniqueIds from 'Utilities/Object/selectUniqueIds';
import Work from 'Work/Work';
import WorkFileProvider from 'WorkFile/WorkFileProvider';

interface MissingProviderProps {
  workIds: number[];
  records: Work[];
}

function MissingProvider({
  workIds,
  records,
  children,
}: PropsWithChildren<MissingProviderProps>) {
  const workFileIds = useMemo(() => {
    return selectUniqueIds<Work, number>(records, 'workFileIds');
  }, [records]);

  return (
    <QueueDetailsProvider workIds={workIds}>
      <WorkFileProvider workFileIds={workFileIds}>{children}</WorkFileProvider>
    </QueueDetailsProvider>
  );
}

export default MissingProvider;
