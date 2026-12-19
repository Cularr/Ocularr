import Language from 'Language/Language';
import Series, { MonitorNewItems, SeriesMonitor } from 'Series/Series';

interface NewSeriesPayload {
  rootFolderPath: string;
  language: Language;
  monitor: SeriesMonitor;
  monitorNewItems: MonitorNewItems;
  qualityProfileId: number;
  editionProfileId: number;
  volumeFolder: boolean;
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
    editionProfileId,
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
  series.monitorNewItems = monitorNewItems;
  series.qualityProfileId = qualityProfileId;
  series.rootFolderPath = rootFolderPath;
  series.editionProfileId = editionProfileId;
  series.language = language;
  series.volumeFolder = volumeFolder;
  series.tags = tags;

  return series;
}

export default getNewSeries;
