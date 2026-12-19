import { CollectionMedium } from 'Series/Series';
import translate from 'Utilities/String/translate';

const MEDIUM_KEYS: Partial<Record<CollectionMedium, string>> = {
  paperback: 'Paperback',
  hardcover: 'Hardcover',
  digital: 'Digital',
  print: 'Print',
};

function getCollectionMediumLabel(medium: CollectionMedium) {
  const key = MEDIUM_KEYS[medium];

  return key ? translate(key) : undefined;
}

export default getCollectionMediumLabel;
