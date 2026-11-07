import { uniqBy } from 'lodash';
import React from 'react';
import WorkLanguages from 'Work/WorkLanguages';
import { useWorkFilesById } from './WorkFileProvider';

interface WorkFileLanguagesProps {
  workFileIds: number[];
}

function WorkFileLanguages({ workFileIds }: WorkFileLanguagesProps) {
  const workFiles = useWorkFilesById(workFileIds);

  const languages = uniqBy(
    workFiles.flatMap((workFile) => workFile.languages),
    'id'
  );

  return <WorkLanguages languages={languages} />;
}

export default WorkFileLanguages;
