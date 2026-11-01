import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './VolumeInfo.module.css';

interface VolumeInfoProps {
  totalChapterCount: number;
  monitoredChapterCount: number;
  workFileCount: number;
  sizeOnDisk: number;
}

function VolumeInfo({
  totalChapterCount,
  monitoredChapterCount,
  workFileCount,
  sizeOnDisk,
}: VolumeInfoProps) {
  return (
    <DescriptionList className={styles.descriptionList}>
      <DescriptionListItem
        titleClassName={styles.title}
        descriptionClassName={styles.description}
        title={translate('Total')}
        data={totalChapterCount}
      />

      <DescriptionListItem
        titleClassName={styles.title}
        descriptionClassName={styles.description}
        title={translate('Monitored')}
        data={monitoredChapterCount}
      />

      <DescriptionListItem
        titleClassName={styles.title}
        descriptionClassName={styles.description}
        title={translate('WithFiles')}
        data={workFileCount}
      />

      <DescriptionListItem
        titleClassName={styles.title}
        descriptionClassName={styles.description}
        title={translate('SizeOnDisk')}
        data={formatBytes(sizeOnDisk)}
      />
    </DescriptionList>
  );
}

export default VolumeInfo;
