import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const workKindList = [
  {
    id: 'volume',
    get name() {
      return translate('Volume');
    },
  },
  {
    id: 'chapter',
    get name() {
      return translate('Chapter');
    },
  },
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
];

type WorkKindFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function WorkKindFilterBuilderRowValue<T>(
  props: WorkKindFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={workKindList} {...props} />;
}

export default WorkKindFilterBuilderRowValue;
