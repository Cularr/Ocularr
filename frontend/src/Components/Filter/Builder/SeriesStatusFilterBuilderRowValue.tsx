import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const statusTagList = [
  {
    id: 'ongoing',
    get name() {
      return translate('Ongoing');
    },
  },
  {
    id: 'hiatus',
    get name() {
      return translate('Hiatus');
    },
  },
  {
    id: 'upcoming',
    get name() {
      return translate('Upcoming');
    },
  },
  {
    id: 'completed',
    get name() {
      return translate('Completed');
    },
  },
  {
    id: 'cancelled',
    get name() {
      return translate('Cancelled');
    },
  },
  {
    id: 'deleted',
    get name() {
      return translate('Deleted');
    },
  },
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
];

type SeriesStatusFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function SeriesStatusFilterBuilderRowValue<T>(
  props: SeriesStatusFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={statusTagList} {...props} />;
}

export default SeriesStatusFilterBuilderRowValue;
