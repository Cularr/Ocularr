import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function SeriesMonitorNewItemsOptionsPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('MonitorAllVolumes')}
        data={translate('MonitorAllVolumesDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorNewWorksInEdition')}
        data={translate('MonitorNewWorksInEditionDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorNoNewVolumes')}
        data={translate('MonitorNoNewVolumesDescription')}
      />
    </DescriptionList>
  );
}

export default SeriesMonitorNewItemsOptionsPopoverContent;
