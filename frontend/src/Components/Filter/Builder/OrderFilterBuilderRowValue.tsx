import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const orderingList = [
  {
    id: 'sequential',
    get name() {
      return translate('Anime');
    },
  },
  {
    id: 'chronological',
    get name() {
      return translate('Daily');
    },
  },
  {
    id: 'hierarchical',
    get name() {
      return translate('Standard');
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
