import { SeriesMonitor } from 'Series/Series';
import translate from 'Utilities/String/translate';

interface MonitorOption {
  key: SeriesMonitor;
  value: string;
}

const monitorOptions: MonitorOption[] = [
  {
    key: 'all',
    get value() {
      return translate('MonitorAllWorks');
    },
  },
  {
    key: 'future',
    get value() {
      return translate('MonitorFutureWorks');
    },
  },
  {
    key: 'missing',
    get value() {
      return translate('MonitorMissingWorks');
    },
  },
  {
    key: 'existing',
    get value() {
      return translate('MonitorExistingWorks');
    },
  },
  {
    key: 'recent',
    get value() {
      return translate('MonitorRecentWorks');
    },
  },
  {
    key: 'pilot',
    get value() {
      return translate('MonitorFirstChapter');
    },
  },
  {
    key: 'firstVolume',
    get value() {
      return translate('MonitorFirstVolume');
    },
  },
  {
    key: 'lastVolume',
    get value() {
      return translate('MonitorLastVolume');
    },
  },
  {
    key: 'monitorSpecials',
    get value() {
      return translate('MonitorExtras');
    },
  },
  {
    key: 'unmonitorSpecials',
    get value() {
      return translate('UnmonitorExtras');
    },
  },
  {
    key: 'none',
    get value() {
      return translate('MonitorNoWorks');
    },
  },
];

export default monitorOptions;
