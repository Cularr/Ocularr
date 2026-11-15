import translate from 'Utilities/String/translate';
import { DoughnutChartItem } from './Charts/DoughnutChart';
import { ChartColors } from './useChartColors';
import { Statistics } from './useStatistics';

type WorkKind = 'volume' | 'chapter' | 'magazine';

function getWorkItems(
  data: Statistics,
  kind: WorkKind,
  colors: ChartColors
): DoughnutChartItem[] {
  const total = data[`${kind}TotalCount`];
  const downloaded = data[`${kind}DownloadedCount`];
  const missing = data[`${kind}MissingCount`];
  const unreleased = data[`${kind}UnreleasedCount`];
  const otherCount = Math.max(0, total - downloaded - missing - unreleased);

  return [
    {
      label: translate('Downloaded'),
      value: downloaded,
      color: colors.successColor,
    },
    {
      label: translate('Missing'),
      value: missing,
      color: colors.dangerColor,
    },
    {
      label: translate('Unreleased'),
      value: unreleased,
      color: colors.palette[6],
    },
    {
      label: translate('Unmonitored'),
      value: otherCount,
      color: colors.grayColor,
    },
  ].filter((item) => item.value > 0);
}

export default getWorkItems;
