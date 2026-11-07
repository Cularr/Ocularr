import { WorkFile } from 'WorkFile/WorkFile';
import Work from './Work';

function getSplitProgress(
  work: Pick<Work, 'expectedSplitTotal' | 'importedSplitParts'>,
  workFiles: WorkFile[]
) {
  const splitParts = workFiles.filter((workFile) => workFile.isSplitPart);

  return {
    imported: work.importedSplitParts || splitParts.length,
    total:
      work.expectedSplitTotal ??
      splitParts.find((workFile) => workFile.splitTotal)?.splitTotal,
  };
}

export default getSplitProgress;
