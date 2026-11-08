import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function OrderPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('Hierarchical')}
        data={translate('StandardEpisodeTypeDescription')}
      />

      <DescriptionListItem
        title={translate('Chronological')}
        data={translate('DailyEpisodeTypeDescription')}
      />

      <DescriptionListItem
        title={translate('Sequential')}
        data={translate('AnimeEpisodeTypeDescription')}
      />
    </DescriptionList>
  );
}

export default OrderPopoverContent;
