import translate from 'Utilities/String/translate';
import { WorkKind } from './Work';
import { getWorkTerm } from './workTerms';

function getWorkKindName(kind: WorkKind, chapterTerm?: string) {
  if (kind === 'unknown') {
    return translate('Unknown');
  }

  return getWorkTerm(kind, chapterTerm).name();
}

export default getWorkKindName;
