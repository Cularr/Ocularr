import React, { PropsWithChildren } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import useWorkFiles from 'WorkFile/useWorkFiles';
import { WorkFileContext } from 'WorkFile/WorkFileProvider';

function SeriesDetailsProvider({
  seriesId,
  children,
}: PropsWithChildren<{ seriesId: number }>) {
  const { data } = useWorkFiles({ seriesId });

  return (
    <QueueDetailsProvider seriesId={seriesId}>
      <WorkFileContext.Provider value={data}>
        {children}
      </WorkFileContext.Provider>
    </QueueDetailsProvider>
  );
}

export default SeriesDetailsProvider;
