import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function OrderPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('Hierarchical')}
        data={translate('HierarchicalChapterTypeDescription')}
      />

      <DescriptionListItem
        title={translate('Chronological')}
        data={translate('ChronologicalChapterTypeDescription')}
      />

      <DescriptionListItem
        title={translate('Sequential')}
        data={translate('SequentialChapterTypeDescription')}
      />
    </DescriptionList>
  );
}

export default OrderPopoverContent;
