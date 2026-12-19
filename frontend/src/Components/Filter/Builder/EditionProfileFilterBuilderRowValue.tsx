import React from 'react';
import {
  MANUAL_EDITION_PROFILE_ID,
  useEditionProfilesData,
} from 'Settings/Profiles/Edition/useEditionProfiles';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

type EditionProfileFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, number, string>,
  'tagList'
>;

function EditionProfileFilterBuilderRowValue<T>(
  props: EditionProfileFilterBuilderRowValueProps<T>
) {
  const editionProfiles = useEditionProfilesData();

  const tagList = [
    { id: MANUAL_EDITION_PROFILE_ID, name: translate('Manual') },
    ...editionProfiles
      .map(({ id, name }) => ({ id, name }))
      .sort(sortByProp('name')),
  ];

  return <FilterBuilderRowValue {...props} tagList={tagList} />;
}

export default EditionProfileFilterBuilderRowValue;
