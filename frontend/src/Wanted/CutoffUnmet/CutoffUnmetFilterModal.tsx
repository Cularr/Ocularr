import React, { useCallback } from 'react';
import { SetFilter } from 'Components/Filter/Filter';
import FilterModal, { FilterModalProps } from 'Components/Filter/FilterModal';
import Work from 'Work/Work';
import { setCutoffUnmetOption } from './cutoffUnmetOptionsStore';
import useCutoffUnmet, { FILTER_BUILDER } from './useCutoffUnmet';

type CutoffUnmetFilterModalProps = FilterModalProps<Work>;

export default function CutoffUnmetFilterModal(
  props: CutoffUnmetFilterModalProps
) {
  const { records } = useCutoffUnmet();

  const dispatchSetFilter = useCallback(({ selectedFilterKey }: SetFilter) => {
    setCutoffUnmetOption('selectedFilterKey', selectedFilterKey);
  }, []);

  return (
    <FilterModal
      {...props}
      sectionItems={records}
      filterBuilderProps={FILTER_BUILDER}
      customFilterType="wanted.cutoffUnmet"
      dispatchSetFilter={dispatchSetFilter}
    />
  );
}
