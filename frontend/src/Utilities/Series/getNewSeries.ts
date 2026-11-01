import Language from 'Language/Language';
import Series, { MonitorNewItems, Order, SeriesMonitor } from 'Series/Series';

interface NewSeriesPayload {
  rootFolderPath: string;
  language: Language;
  monitor: SeriesMonitor;
  monitorNewItems: MonitorNewItems;
  qualityProfileId: number;
  ordering: Order;
  volumeFolder: boolean;
  volumeType: string;
  tags: number[];
  searchForMissingChapters?: boolean;
  searchForCutoffUnmetChapters?: boolean;
}

function getNewSeries(series: Series, payload: NewSeriesPayload) {
  const {
    rootFolderPath,
    monitor,
    monitorNewItems,
    qualityProfileId,
    ordering,
    volumeType,
    language,
    volumeFolder,
    tags,
    searchForMissingChapters = false,
    searchForCutoffUnmetChapters = false,
  } = payload;

  const addOptions = {
    monitor,
    searchForMissingChapters,
    searchForCutoffUnmetChapters,
  };

  series.addOptions = addOptions;
  series.monitored = true;
  series.monitorNewItems = monitorNewItems;
  series.qualityProfileId = qualityProfileId;
  series.rootFolderPath = rootFolderPath;
  series.ordering = ordering;
  series.volumeType = volumeType;
  series.language = language;
  series.volumeFolder = volumeFolder;
  series.tags = tags;

  return series;
}

export default getNewSeries;
