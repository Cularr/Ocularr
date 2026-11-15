import React, { useCallback, useMemo } from 'react';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import FilterMenu from 'Components/Menu/FilterMenu';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import { align, kinds } from 'Helpers/Props';
import formatBytes from 'Utilities/Number/formatBytes';
import roundNumber from 'Utilities/Number/roundNumber';
import translate from 'Utilities/String/translate';
import BarChart, { BarChartItem } from './Charts/BarChart';
import DoughnutChart, { DoughnutChartItem } from './Charts/DoughnutChart';
import getWorkItems from './getWorkItems';
import StatisticsFilterModal from './StatisticsFilterModal';
import {
  setStatisticsOption,
  useStatisticsOption,
} from './statisticsOptionsStore';
import StatisticsSummary, { SummaryItem } from './StatisticsSummary';
import useChartColors from './useChartColors';
import useStatistics, { FILTERS } from './useStatistics';
import styles from './Statistics.module.css';

function Statistics() {
  const selectedFilterKey = useStatisticsOption('selectedFilterKey');
  const customFilters = useCustomFiltersList('statistics');
  const colors = useChartColors();

  const { data, isLoading, error } = useStatistics();

  const handleFilterSelect = useCallback((key: string | number) => {
    setStatisticsOption('selectedFilterKey', key);
  }, []);

  const summaryItems = useMemo<SummaryItem[]>(() => {
    if (!data) {
      return [];
    }

    const totalCount =
      data.volumeTotalCount + data.chapterTotalCount + data.magazineTotalCount;
    const downloadedCount =
      data.volumeDownloadedCount +
      data.chapterDownloadedCount +
      data.magazineDownloadedCount;
    const downloadedPercent = totalCount
      ? roundNumber((downloadedCount / totalCount) * 100)
      : 0;

    const getCompletedPercent = (downloaded: number, missing: number) => {
      return downloaded + missing
        ? roundNumber((downloaded / (downloaded + missing)) * 100)
        : 0;
    };

    const averageSizePerVolume = data.volumesWithFilesCount
      ? data.volumeSizeOnDisk / data.volumesWithFilesCount
      : 0;
    const averageSizePerChapter = data.chaptersWithFilesCount
      ? data.chapterSizeOnDisk / data.chaptersWithFilesCount
      : 0;

    return [
      {
        label: translate('Series'),
        value: data.seriesCount.toLocaleString(),
        secondary: `${data.monitoredSeriesCount.toLocaleString()} ${translate(
          'Monitored'
        )} · ${data.completedSeriesCount.toLocaleString()} ${translate(
          'Completed'
        )}`,
      },
      {
        label: translate('Volumes'),
        value: data.volumeTotalCount.toLocaleString(),
        secondary: `${data.volumeMonitoredCount.toLocaleString()} ${translate(
          'Monitored'
        )}`,
      },
      {
        label: translate('Chapters'),
        value: data.chapterTotalCount.toLocaleString(),
        secondary: `${data.chapterMonitoredCount.toLocaleString()} ${translate(
          'Monitored'
        )}`,
      },
      ...(data.magazineTotalCount
        ? [
            {
              label: translate('Magazines'),
              value: data.magazineTotalCount.toLocaleString(),
              secondary: `${data.magazineMonitoredCount.toLocaleString()} ${translate(
                'Monitored'
              )}`,
            },
          ]
        : []),
      {
        label: translate('EpisodeFiles'),
        value: data.workFileCount.toLocaleString(),
        secondary: `${downloadedPercent}% ${translate('Downloaded')}`,
      },
      {
        label: translate('MissingVolumes'),
        value: data.volumeMissingCount.toLocaleString(),
        secondary: `${getCompletedPercent(
          data.volumeDownloadedCount,
          data.volumeMissingCount
        )}% ${translate('Completed')}`,
      },
      {
        label: translate('MissingChapters'),
        value: data.chapterMissingCount.toLocaleString(),
        secondary: `${getCompletedPercent(
          data.chapterDownloadedCount,
          data.chapterMissingCount
        )}% ${translate('Completed')}`,
      },
      ...(data.magazineTotalCount
        ? [
            {
              label: translate('MissingMagazines'),
              value: data.magazineMissingCount.toLocaleString(),
              secondary: `${getCompletedPercent(
                data.magazineDownloadedCount,
                data.magazineMissingCount
              )}% ${translate('Completed')}`,
            },
          ]
        : []),
      {
        label: translate('SizeOnDisk'),
        value: formatBytes(data.sizeOnDisk),
        secondary: `${formatBytes(averageSizePerVolume)} ${translate(
          'PerVolume'
        )} · ${formatBytes(averageSizePerChapter)} ${translate('PerChapter')}`,
      },
    ];
  }, [data]);

  const statusItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return [
      {
        label: translate('Ongoing'),
        value: data.ongoingSeriesCount,
        color: colors.successColor,
      },
      {
        label: translate('Completed'),
        value: data.completedPublicationSeriesCount,
        color: colors.bar,
      },
      {
        label: translate('Hiatus'),
        value: data.hiatusSeriesCount,
        color: colors.hiatusColor,
      },
      {
        label: translate('Cancelled'),
        value: data.cancelledSeriesCount,
        color: colors.palette[5],
      },
      {
        label: translate('Upcoming'),
        value: data.upcomingSeriesCount,
        color: colors.warningColor,
      },
      {
        label: translate('Deleted'),
        value: data.deletedSeriesCount,
        color: colors.dangerColor,
      },
      {
        label: translate('Unknown'),
        value: data.unknownStatusSeriesCount,
        color: colors.grayColor,
      },
    ].filter((item) => item.value > 0);
  }, [colors, data]);

  const typeItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return [
      {
        label: translate('Manga'),
        value: data.mangaSeriesCount,
        color: colors.bar,
      },
      {
        label: translate('Manhwa'),
        value: data.manhwaSeriesCount,
        color: colors.palette[1],
      },
      {
        label: translate('Manhua'),
        value: data.manhuaSeriesCount,
        color: colors.palette[2],
      },
      {
        label: translate('Comic'),
        value: data.comicSeriesCount,
        color: colors.palette[3],
      },
      {
        label: translate('Doujinshi'),
        value: data.doujinshiSeriesCount,
        color: colors.palette[4],
      },
      {
        label: translate('OneShot'),
        value: data.oneShotSeriesCount,
        color: colors.palette[5],
      },
      {
        label: translate('Magazine'),
        value: data.magazineSeriesCount,
        color: colors.palette[6],
      },
      {
        label: translate('Unknown'),
        value: data.unknownSeriesCount,
        color: colors.grayColor,
      },
    ].filter((item) => item.value > 0);
  }, [colors, data]);

  const volumeItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return getWorkItems(data, 'volume', colors);
  }, [colors, data]);

  const chapterItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return getWorkItems(data, 'chapter', colors);
  }, [colors, data]);

  const magazineItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return getWorkItems(data, 'magazine', colors);
  }, [colors, data]);

  const qualityProfileItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityProfileStatistics.map((profile) => {
      return {
        label: profile.name,
        value: profile.seriesCount,
        tooltipLines: [
          `${translate(
            'EpisodeFiles'
          )}: ${profile.workFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(profile.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const qualityItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityStatistics.map((quality) => {
      return {
        label: quality.quality.name,
        value: quality.workFileCount,
        tooltipLines: [
          `${translate('SizeOnDisk')}: ${formatBytes(quality.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const tagItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.tagStatistics.map((tag) => {
      return {
        label: tag.label,
        value: tag.seriesCount,
        tooltipLines: [
          `${translate('EpisodeFiles')}: ${tag.workFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(tag.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  return (
    <PageContent title={translate('Statistics')}>
      <PageToolbar>
        <PageToolbarSpacer />

        <ToolbarItem id="filter" pinned={true}>
          <FilterMenu
            alignMenu={align.RIGHT}
            selectedFilterKey={selectedFilterKey}
            filters={FILTERS}
            customFilters={customFilters}
            filterModalConnectorComponent={StatisticsFilterModal}
            onFilterSelect={handleFilterSelect}
          />
        </ToolbarItem>
      </PageToolbar>

      <PageContentBody>
        <PageHeading
          scope={translate('Media')}
          title={translate('Statistics')}
        />

        {isLoading ? <LoadingIndicator /> : null}

        {!isLoading && error ? (
          <Alert kind={kinds.DANGER}>{translate('StatisticsLoadError')}</Alert>
        ) : null}

        {!isLoading && !error && data ? (
          <div className={styles.chartsContainer}>
            <StatisticsSummary items={summaryItems} />

            <div className={styles.charts}>
              <DoughnutChart
                title={translate('SeriesByStatus')}
                items={statusItems}
              />

              <DoughnutChart
                title={translate('SeriesType')}
                items={typeItems}
              />
            </div>

            <div className={styles.charts}>
              <DoughnutChart title={translate('Volumes')} items={volumeItems} />

              <DoughnutChart
                title={translate('Chapters')}
                items={chapterItems}
              />

              {data.magazineTotalCount ? (
                <DoughnutChart
                  title={translate('Magazines')}
                  items={magazineItems}
                />
              ) : null}
            </div>

            <div className={styles.charts}>
              <BarChart
                title={translate('QualityProfiles')}
                items={qualityProfileItems}
              />

              <BarChart
                title={translate('EpisodeQualities')}
                items={qualityItems}
              />

              {tagItems.length ? (
                <BarChart title={translate('SeriesTags')} items={tagItems} />
              ) : null}
            </div>
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default Statistics;
