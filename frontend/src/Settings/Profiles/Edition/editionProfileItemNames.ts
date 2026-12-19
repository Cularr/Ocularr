import getCollectionMediumLabel from 'Utilities/Series/getCollectionMediumLabel';
import translate from 'Utilities/String/translate';
import {
  EditionProfileItemType,
  EditionProfileMonitor,
} from './useEditionProfiles';

export const MONITOR_TYPES: EditionProfileMonitor[] = [
  'firstAvailable',
  'oneForEach',
  'all',
];

export function getItemName(type: EditionProfileItemType) {
  switch (type) {
    case 'ordering':
      return translate('Ordering');
    case 'language':
      return translate('Language');
    case 'edition':
      return translate('Edition');
    case 'format':
      return translate('Format');
    default:
      return translate('MostVolumes');
  }
}

export function getMonitorName(monitor: EditionProfileMonitor) {
  switch (monitor) {
    case 'oneForEach':
      return translate('OneForEach');
    case 'all':
      return translate('All');
    default:
      return translate('FirstAvailable');
  }
}

export function getValueName(
  value: string,
  languages: { id: number; name: string }[]
) {
  switch (value) {
    case 'seriesType':
      return translate('SeriesType');
    case 'hierarchical':
      return translate('Hierarchical');
    case 'sequential':
      return translate('Sequential');
    case 'chronological':
      return translate('Chronological');
    case 'original':
      return translate('OriginalLanguage');
    case 'metadata':
      return translate('MetadataLanguage');
    case 'others':
      return translate('AllOthers');
    case 'paperback':
    case 'digital':
    case 'hardcover':
    case 'print':
      return getCollectionMediumLabel(value) ?? value;
    default:
      return languages.find(({ id }) => `${id}` === value)?.name ?? value;
  }
}
