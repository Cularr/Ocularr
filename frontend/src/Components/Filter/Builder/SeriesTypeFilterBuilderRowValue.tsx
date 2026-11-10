import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const seriesTypeList = [
  {
    id: 'manga',
    get name() {
      return translate('Manga');
    },
  },
  {
    id: 'manhwa',
    get name() {
      return translate('Manhwa');
    },
  },
  {
    id: 'manhua',
    get name() {
      return translate('Manhua');
    },
  },
  {
    id: 'comic',
    get name() {
      return translate('Comic');
    },
  },
  {
    id: 'doujinshi',
    get name() {
      return translate('Doujinshi');
    },
  },
  {
    id: 'oneShot',
    get name() {
      return translate('OneShot');
    },
  },
  {
    id: 'magazine',
    get name() {
      return translate('Magazine');
    },
  },
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
];

type SeriesTypeFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function SeriesTypeFilterBuilderRowValue<T>(
  props: SeriesTypeFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={seriesTypeList} {...props} />;
}

export default SeriesTypeFilterBuilderRowValue;
