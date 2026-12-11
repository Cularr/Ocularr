import { WorkFile } from 'WorkFile/WorkFile';
import Work from './Work';

function getChapterPartProgress(
  work: Pick<Work, 'expectedChapterPartTotal' | 'importedChapterParts'>,
  workFiles: WorkFile[]
) {
  const chapterParts = workFiles.filter((workFile) => workFile.isChapterPart);

  return {
    imported: work.importedChapterParts || chapterParts.length,
    total:
      work.expectedChapterPartTotal ??
      chapterParts.find((workFile) => workFile.chapterPartTotal)
        ?.chapterPartTotal,
  };
}

export default getChapterPartProgress;
