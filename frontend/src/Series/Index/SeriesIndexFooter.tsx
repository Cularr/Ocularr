import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import { getSelectedEdition } from 'Series/getSeriesMonitored';
import {
  useSeriesOption,
  useSeriesOverviewOptions,
  useSeriesPosterOptions,
} from 'Series/seriesOptionsStore';
import { getSeriesStatusGroup } from 'Series/SeriesStatus';
import { useSeriesIndex } from 'Series/useSeries';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './SeriesIndexFooter.module.css';

export default function SeriesIndexFooter() {
  const { data: series } = useSeriesIndex();
  const view = useSeriesOption('view');
  const sortKey = useSeriesOption('sortKey');
  const posterOptions = useSeriesPosterOptions();
  const overviewOptions = useSeriesOverviewOptions();
  const count = series.length;
  let volumes = 0;
  let chapters = 0;
  let magazines = 0;
  let workFiles = 0;
  let ended = 0;
  let continuing = 0;
  let hiatus = 0;
  let monitored = 0;
  let totalFileSize = 0;

  series.forEach((s) => {
    const {
      statistics = {
        volumeCount: 0,
        editionChapterCount: 0,
        fileCount: 0,
        sizeOnDisk: 0,
      },
    } = s;

    const {
      volumeCount = 0,
      editionChapterCount: chapterCount = 0,
      fileCount = 0,
      sizeOnDisk = 0,
    } = statistics;

    const edition = getSelectedEdition(s);

    volumes += volumeCount;

    if (edition?.kind === 'magazine') {
      magazines += chapterCount;
    } else {
      chapters += chapterCount;
    }

    workFiles += fileCount;

    const statusGroup = getSeriesStatusGroup(s.status);

    if (statusGroup === 'ended') {
      ended++;
    } else if (statusGroup === 'hiatus') {
      hiatus++;
    } else {
      continuing++;
    }

    if (edition?.monitored) {
      monitored++;
    }

    totalFileSize += sizeOnDisk;
  });

  const showHiddenEditions =
    view === 'table' ||
    (view === 'posters' && posterOptions.showMonitored) ||
    (view === 'overview' &&
      (overviewOptions.showMonitored || sortKey === 'monitored'));

  return (
    <div className={styles.footer}>
      <div>
        <div className={styles.legendItem}>
          <div className={styles.continuing} />
          <div>{translate('SeriesIndexFooterContinuing')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.ended} />
          <div>{translate('SeriesIndexFooterEnded')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.hiatus} />
          <div>{translate('SeriesIndexFooterHiatus')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingMonitored} />
          <div>{translate('SeriesIndexFooterMissingMonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingUnmonitored} />
          <div>{translate('SeriesIndexFooterMissingUnmonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.downloading} />
          <div>{translate('SeriesIndexFooterDownloading')}</div>
        </div>

        {showHiddenEditions ? (
          <div className={styles.legendItem}>
            <div className={styles.hiddenEditions}>
              <Icon name={icons.EDITIONS} size={12} />
            </div>
            <div>{translate('SeriesIndexFooterHiddenEditions')}</div>
          </div>
        ) : null}
      </div>

      <div className={styles.statistics}>
        <DescriptionList>
          <DescriptionListItem title={translate('Series')} data={count} />

          <DescriptionListItem title={translate('Ended')} data={ended} />

          <DescriptionListItem
            title={translate('Continuing')}
            data={continuing}
          />

          <DescriptionListItem title={translate('Hiatus')} data={hiatus} />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('Monitored')}
            data={monitored}
          />

          <DescriptionListItem
            title={translate('Unmonitored')}
            data={count - monitored}
          />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem title={translate('Volumes')} data={volumes} />

          <DescriptionListItem title={translate('Chapters')} data={chapters} />

          {magazines > 0 ? (
            <DescriptionListItem
              title={translate('Magazines')}
              data={magazines}
            />
          ) : null}

          <DescriptionListItem title={translate('Files')} data={workFiles} />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('TotalFileSize')}
            data={formatBytes(totalFileSize)}
          />
        </DescriptionList>
      </div>
    </div>
  );
}
