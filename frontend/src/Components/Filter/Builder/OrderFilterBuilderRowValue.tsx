import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const orderingList = [
  {
    id: 'hierarchical',
    get name() {
      return translate('Hierarchical');
    },
  },
  {
    id: 'chronological',
    get name() {
      return translate('Chronological');
    },
  },
  {
    id: 'sequential',
    get name() {
      return translate('Sequential');
    },
  },
];

type OrderFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function OrderFilterBuilderRowValue<T>(
  props: OrderFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={orderingList} {...props} />;
}

export default OrderFilterBuilderRowValue;
