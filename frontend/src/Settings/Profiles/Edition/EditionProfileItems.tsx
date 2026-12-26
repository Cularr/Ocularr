import React from 'react';
import ProfileItems, { ProfileItemProps } from 'Settings/Profiles/ProfileItems';
import { Failure } from 'typings/pending';
import translate from 'Utilities/String/translate';
import EditionProfileItem from './EditionProfileItem';
import { EditionProfileItemModel } from './useEditionProfiles';

interface EditionProfileItemsProps {
  items: EditionProfileItemModel[];
  errors?: Failure[];
  warnings?: Failure[];
  onChange: (items: EditionProfileItemModel[]) => void;
}

function getKey({ type }: EditionProfileItemModel) {
  return type;
}

function renderItem(
  item: EditionProfileItemModel,
  props: ProfileItemProps<EditionProfileItemModel>
) {
  return <EditionProfileItem {...item} {...props} />;
}

function EditionProfileItems(props: EditionProfileItemsProps) {
  return (
    <ProfileItems
      {...props}
      helpText={translate('EditionProfileItemsHelpText')}
      getKey={getKey}
      renderItem={renderItem}
    />
  );
}

export default EditionProfileItems;
