import React, { useMemo } from 'react';
import { Volume } from 'Series/Series';
import translate from 'Utilities/String/translate';
import VolumePassVolume from './VolumePassVolume';
import styles from './VolumeDetails.module.css';

interface VolumeDetailsProps {
  seriesId: number;
  volumes: Volume[];
}

function VolumeDetails(props: VolumeDetailsProps) {
  const { seriesId, volumes } = props;

  const latestVolumes = useMemo(() => {
    return volumes.slice(Math.max(volumes.length - 25, 0));
  }, [volumes]);

  return (
    <div className={styles.volumes}>
      {latestVolumes.map((volume) => {
        const { workId, volumeNumber, monitored, statistics } = volume;

        return (
          <VolumePassVolume
            key={workId}
            seriesId={seriesId}
            workId={workId}
            volumeNumber={volumeNumber}
            monitored={monitored}
            statistics={statistics}
          />
        );
      })}

      {latestVolumes.length < volumes.length ? (
        <div className={styles.truncated}>
          {translate('SeasonPassTruncated')}
        </div>
      ) : null}
    </div>
  );
}

export default VolumeDetails;
