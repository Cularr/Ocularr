import translate from 'Utilities/String/translate';
import { DoughnutChartItem } from './Charts/DoughnutChart';
import { ChartColors } from './useChartColors';

interface WorkCounts {
  total: number;
  downloaded: number;
  missing: number;
  unreleased: number;
}

function getWorkItems(
  { total, downloaded, missing, unreleased }: WorkCounts,
  colors: ChartColors
): DoughnutChartItem[] {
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
