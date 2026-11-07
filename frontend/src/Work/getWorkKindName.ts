import translate from 'Utilities/String/translate';
import { WorkKind } from './Work';

function getWorkKindName(kind: WorkKind) {
  switch (kind) {
    case 'chapter':
      return translate('Chapter');
    case 'volume':
      return translate('Volume');
    case 'other':
      return translate('Other');
    default:
      return translate('Unknown');
  }
}

export default getWorkKindName;
