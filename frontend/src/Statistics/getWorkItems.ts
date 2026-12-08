import translate from 'Utilities/String/translate';
import { DoughnutChartItem } from './Charts/DoughnutChart';
import { ChartColors } from './useChartColors';
import { Statistics } from './useStatistics';

export type WorkKind = 'volume' | 'chapter' | 'issue' | 'magazine';

export interface WorkKindLabels {
  kind: WorkKind;
  label: string;
  missingLabel?: string;
}

const WORK_KINDS: WorkKindLabels[] = [
  { kind: 'volume', label: 'Volumes', missingLabel: 'MissingVolumes' },
  { kind: 'chapter', label: 'Chapters', missingLabel: 'MissingChapters' },
  { kind: 'issue', label: 'Issues', missingLabel: 'MissingIssues' },
  { kind: 'magazine', label: 'Magazines', missingLabel: 'MissingMagazines' },
];

export function getVisibleWorkKinds(data: Statistics): WorkKindLabels[] {
  return WORK_KINDS.filter(
    ({ kind }) => kind === 'volume' || data[`${kind}TotalCount`]
  );
}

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
