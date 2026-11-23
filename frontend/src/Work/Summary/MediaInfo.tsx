import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import MediaInfoProps from 'typings/MediaInfo';
import getEntries from 'Utilities/Object/getEntries';
import translate from 'Utilities/String/translate';

function MediaInfo(props: MediaInfoProps) {
  return (
    <DescriptionList>
      {getEntries(props).map(([key, value]) => {
        if (
          value == null ||
          value === '' ||
          value === 0 ||
          (typeof value === 'string' && value.toLowerCase() === 'unknown')
        ) {
          return null;
        }

        const title = key
          .replace(/([A-Z])/g, ' $1')
          .replace(/^./, (str) => str.toUpperCase());

        if (typeof value === 'boolean') {
          return (
            <DescriptionListItem
              key={key}
              title={title}
              data={value ? translate('Yes') : translate('No')}
            />
          );
        }

        return <DescriptionListItem key={key} title={title} data={value} />;
      })}
    </DescriptionList>
  );
}

export default MediaInfo;
