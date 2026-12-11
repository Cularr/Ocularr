import formatBytes from 'Utilities/Number/formatBytes';
import formatPercent from 'Utilities/Number/formatPercent';
import translate from 'Utilities/String/translate';
import { getVisibleWorkKinds } from './getWorkItems';
import { SummaryItem } from './StatisticsSummary';
import { Statistics } from './useStatistics';

function getSummaryItems(data: Statistics): SummaryItem[] {
  const kinds = getVisibleWorkKinds(data);
  const totalCount = kinds.reduce(
    (acc, { kind }) => acc + data[`${kind}TotalCount`],
    0
  );
  const downloadedCount = kinds.reduce(
    (acc, { kind }) => acc + data[`${kind}DownloadedCount`],
    0
  );
  const downloadedPercent = formatPercent(downloadedCount, totalCount, 1);

  const averageSizePerVolume = data.volumesWithFilesCount
    ? data.volumeSizeOnDisk / data.volumesWithFilesCount
    : 0;
  const chaptersWithFilesCount =
    data.chaptersWithFilesCount + data.issuesWithFilesCount;
  const averageSizePerChapter = chaptersWithFilesCount
    ? (data.chapterSizeOnDisk + data.issueSizeOnDisk) / chaptersWithFilesCount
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
    ...kinds.map(({ kind, label }) => ({
      label: translate(label),
      value: data[`${kind}TotalCount`].toLocaleString(),
      secondary: `${data[`${kind}MonitoredCount`].toLocaleString()} ${translate(
        'Monitored'
      )}`,
    })),
    {
      label: translate('WorkFiles'),
      value: data.workFileCount.toLocaleString(),
      secondary: `${downloadedPercent} ${translate('Downloaded')}`,
    },
    ...kinds.flatMap(({ kind, missingLabel }) =>
      missingLabel
        ? [
            {
              label: translate(missingLabel),
              value: data[`${kind}MissingCount`].toLocaleString(),
              secondary: `${formatPercent(
                data[`${kind}DownloadedCount`],
                data[`${kind}DownloadedCount`] + data[`${kind}MissingCount`],
                1
              )} ${translate('Completed')}`,
            },
          ]
        : []
    ),
    {
      label: translate('SizeOnDisk'),
      value: formatBytes(data.sizeOnDisk),
      secondary: `${formatBytes(averageSizePerVolume)} ${translate(
        'PerVolume'
      )} · ${formatBytes(averageSizePerChapter)} ${translate('PerChapter')}`,
    },
  ];
}

export default getSummaryItems;
