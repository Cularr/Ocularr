import ModelBase from 'App/ModelBase';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import Quality from 'Quality/Quality';
import Guid from 'typings/Guid';
import { WorkKind } from 'Work/Work';

export type Order = 'sequential' | 'chronological' | 'hierarchical';
export type SeriesMonitor =
  | 'all'
  | 'future'
  | 'missing'
  | 'existing'
  | 'recent'
  | 'pilot'
  | 'firstVolume'
  | 'lastVolume'
  | 'monitorSpecials'
  | 'unmonitorSpecials'
  | 'none'
  | 'unmonitorHiddenEditions';

export type SeriesStatus =
  | 'ongoing'
  | 'completed'
  | 'cancelled'
  | 'hiatus'
  | 'upcoming'
  | 'deleted'
  | 'unknown';

export type SeriesType =
  | 'unknown'
  | 'manga'
  | 'manhwa'
  | 'manhua'
  | 'comic'
  | 'doujinshi'
  | 'oneShot'
  | 'magazine'
  | 'novel';

export type CreatorRole =
  | 'story'
  | 'art'
  | 'storyAndArt'
  | 'translator'
  | 'editor'
  | 'lettering'
  | 'colorist'
  | 'coverArtist'
  | 'originalCreator'
  | 'assistant';

export interface Creator {
  name: string;
  roles: CreatorRole[];
}

export type PublisherType = 'original' | 'english' | 'other';

export interface SeriesPublisher {
  name: string;
  type: PublisherType;
}

export interface ExternalLink {
  name: string;
  url?: string;
  externalId?: string;
}

export type MonitorNewItems = 'all' | 'inEdition' | 'none';

export type CoverType = 'poster' | 'banner' | 'fanart' | 'volume';

export interface Image {
  coverType: CoverType;
  url: string;
  remoteUrl: string;
}

export interface Statistics {
  volumeCount: number;
  chapterCount: number;
  editionChapterCount: number;
  editionWorkFileCount: number;
  hiddenEditionsMonitored: number;
  workFileCount: number;
  fileCount: number;
  percentOfChapters: number;
  previousReleasing?: Date;
  releaseGroups: string[];
  releaseTypes: ReleaseType[];
  workFileQualities: Quality[];
  sizeOnDisk: number;
  totalChapterCount: number;
  monitoredChapterCount: number;
}

export interface Volume {
  workId: number;
  monitored: boolean;
  volumeNumber: number;
  numberLabel?: string;
  statistics: Statistics;
  title?: string;
}

export type CollectionMedium =
  | 'unknown'
  | 'paperback'
  | 'hardcover'
  | 'digital'
  | 'print';

export interface Collection {
  id: number;
  kind: WorkKind;
  language?: string;
  medium: CollectionMedium;
  editionName?: string;
  synthetic: boolean;
  monitored: boolean;
  workIds: number[];
}

export interface Ratings {
  votes: number;
  value: number;
}

export interface AlternateTitle {
  title: string;
  titleType:
    | 'primary'
    | 'native'
    | 'romanized'
    | 'translation'
    | 'alternative'
    | 'abbreviation';
  language?: Language;
  comment?: string;
}

export interface SeriesAddOptions {
  monitor: SeriesMonitor;
  searchForMissingChapters: boolean;
  searchForCutoffUnmetChapters: boolean;
  unsortedFiles?: string[];
}

export interface Translation {
  language: Language;
  title?: string;
  overview: string;
}

interface Series extends ModelBase {
  added: string;
  alternateTitles: AlternateTitle[];
  contentRating: string;
  cleanTitle: string;
  ended: boolean;
  firstReleased?: string;
  lastReleased?: string;
  genres: string[];
  images: Image[];
  monitorNewItems: MonitorNewItems;
  publishers?: SeriesPublisher[];
  chapterTerm?: string;
  creators?: Creator[];
  externalLinks?: ExternalLink[];
  seriesType: SeriesType;
  originalCountry: string;
  originalLanguage: Language;
  language: Language;
  overview: string;
  path: string;
  pendingPath?: string;
  previousReleasing?: string;
  nextReleasing?: string;
  qualityProfileId: number;
  editionProfileId: number;
  ratings: Ratings;
  rootFolderPath: string;
  volumeFolder: boolean;
  editionFolder: boolean;
  volumes: Volume[];
  collections: Collection[];
  selectedCollectionId?: number;
  ordering: Order;
  sortTitle: string;
  statistics?: Statistics;
  status: SeriesStatus;
  tags: number[];
  title: string;
  originalTitle?: string;
  titleSlug: string;
  foreignSeriesId: Guid;
  translations: Translation[];
  year: number;
  addOptions: SeriesAddOptions;
}

export default Series;
