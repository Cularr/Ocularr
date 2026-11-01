import React from 'react';
import WorkLanguages from 'Work/WorkLanguages';
import { useWorkFile } from './WorkFileProvider';

interface WorkFileLanguagesProps {
  workFileId: number | undefined;
}

function WorkFileLanguages({ workFileId }: WorkFileLanguagesProps) {
  const workFile = useWorkFile(workFileId);

  return <WorkLanguages languages={workFile?.languages ?? []} />;
}

export default WorkFileLanguages;
