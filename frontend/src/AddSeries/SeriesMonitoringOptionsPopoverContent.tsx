import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function SeriesMonitoringOptionsPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('MonitorAllWorks')}
        data={translate('MonitorAllWorksDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorFutureWorks')}
        data={translate('MonitorFutureWorksDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorMissingWorks')}
        data={translate('MonitorMissingWorksDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorExistingWorks')}
        data={translate('MonitorExistingWorksDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorRecentWorks')}
        data={translate('MonitorRecentWorksDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorFirstChapter')}
        data={translate('MonitorFirstChapterDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorFirstVolume')}
        data={translate('MonitorFirstVolumeDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorLastVolume')}
        data={translate('MonitorLastVolumeDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorExtras')}
        data={translate('MonitorExtrasDescription')}
      />

      <DescriptionListItem
        title={translate('UnmonitorExtras')}
        data={translate('UnmonitorExtrasDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorNoWorks')}
        data={translate('MonitorNoWorksDescription')}
      />
    </DescriptionList>
  );
}

export default SeriesMonitoringOptionsPopoverContent;
