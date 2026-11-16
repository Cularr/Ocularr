import translate from 'Utilities/String/translate';
import { WorkKind } from './Work';

export interface WorkTerm {
  name: () => string;
  plural: () => string;
  pluralLowercase: () => string;
  formatNumber: (label: string) => string;
}

const workTerms: Record<string, WorkTerm> = {
  chapter: {
    name: () => translate('Chapter'),
    plural: () => translate('Chapters'),
    pluralLowercase: () => translate('WorkTermChapters'),
    formatNumber: (label) =>
      translate('WorkNumberChapter', { chapterNumber: label }),
  },
  issue: {
    name: () => translate('Issue'),
    plural: () => translate('Issues'),
    pluralLowercase: () => translate('WorkTermIssues'),
    formatNumber: (label) =>
      translate('WorkNumberIssue', { issueNumber: label }),
  },
  volume: {
    name: () => translate('Volume'),
    plural: () => translate('Volumes'),
    pluralLowercase: () => translate('WorkTermVolumes'),
    formatNumber: (label) =>
      translate('WorkNumberVolume', { volumeNumber: label }),
  },
  magazine: {
    name: () => translate('Magazine'),
    plural: () => translate('Magazines'),
    pluralLowercase: () => translate('WorkTermMagazines'),
    formatNumber: (label) => label,
  },
  partialChapter: {
    name: () => translate('PartialChapter'),
    plural: () => translate('PartialChapters'),
    pluralLowercase: () => translate('WorkTermPartialChapters'),
    formatNumber: (label) => label,
  },
};

export function getWorkTerm(kind: WorkKind, chapterTerm?: string): WorkTerm {
  const term = kind === 'chapter' ? chapterTerm || 'chapter' : kind;

  return workTerms[term] ?? workTerms[kind] ?? workTerms.chapter;
}

export default workTerms;
