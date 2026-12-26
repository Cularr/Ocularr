import React from 'react';
import ProfileItems, { ProfileItemProps } from 'Settings/Profiles/ProfileItems';
import { Failure } from 'typings/pending';
import translate from 'Utilities/String/translate';
import DownloadProtocolItem from './DownloadProtocolItem';
import { DelayProfileItem } from './useDelayProfiles';

interface DownloadProtocolItemsProps {
  items: DelayProfileItem[];
  errors?: Failure[];
  warnings?: Failure[];
  onChange: (items: DelayProfileItem[]) => void;
}

function getKey({ protocol }: DelayProfileItem) {
  return protocol;
}

function renderItem(
  item: DelayProfileItem,
  props: ProfileItemProps<DelayProfileItem>
) {
  return <DownloadProtocolItem {...item} {...props} />;
}

function DownloadProtocolItems(props: DownloadProtocolItemsProps) {
  return (
    <ProfileItems
      {...props}
      helpText={translate('DownloadProtocolItemsHelpText')}
      getKey={getKey}
      renderItem={renderItem}
    />
  );
}

export default DownloadProtocolItems;
