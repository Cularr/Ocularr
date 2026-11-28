import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const releaseTypeList = [
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
  {
    id: 'singleChapter',
    get name() {
      return translate('SingleChapter');
    },
  },
  {
    id: 'multiChapter',
    get name() {
      return translate('MultiChapter');
    },
  },
  {
    id: 'volumePack',
    get name() {
      return translate('VolumePack');
    },
  },
  {
    id: 'multiVolumePack',
    get name() {
      return translate('MultiVolumePack');
    },
  },
];

type ReleaseTypeFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function ReleaseTypeFilterBuilderRowValue<T>(
  props: ReleaseTypeFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={releaseTypeList} {...props} />;
}

export default ReleaseTypeFilterBuilderRowValue;
