import ModelBase from 'App/ModelBase';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import Quality from 'Quality/Quality';
import Guid from 'typings/Guid';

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
  | 'none';

export type SeriesStatus = 'continuing' | 'ended' | 'upcoming' | 'deleted';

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

export interface ExternalLink {
  name: string;
  url: string;
}

export interface VolumeType {
  name: string;
  type: string;
  volumeNumbers: number[];
  chapterCount: number;
}

export type MonitorNewItems = 'all' | 'none';

export type CoverType = 'poster' | 'banner' | 'fanart' | 'volume';

export interface Image {
  coverType: CoverType;
  url: string;
  remoteUrl: string;
}

export interface Statistics {
  volumeCount: number;
  chapterCount: number;
  workFileCount: number;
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
  monitored: boolean;
  volumeNumber: number;
  statistics: Statistics;
  title?: string;
}

export interface Ratings {
  votes: number;
  value: number;
}

export interface AlternateTitle {
  title: string;
  titleType: 'primary' | 'native' | 'romanized' | 'translation';
  language?: Language;
  comment?: string;
}

export interface SeriesAddOptions {
  monitor: SeriesMonitor;
  searchForMissingChapters: boolean;
  searchForCutoffUnmetChapters: boolean;
}

export interface Translation {
  language: Language;
  title: string;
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
  imdbId?: string;
  monitored: boolean;
  monitorNewItems: MonitorNewItems;
  publishers?: string[];
  originalPublisher?: string;
  englishPublisher?: string;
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
  ratings: Ratings;
  rootFolderPath: string;
  runtime: number;
  volumeFolder: boolean;
  volumes: Volume[];
  ordering: Order;
  sortTitle: string;
  statistics?: Statistics;
  status: SeriesStatus;
  tags: number[];
  title: string;
  originalTitle?: string;
  titleSlug: string;
  foreignSeriesId: Guid;
  tvMazeId: number;
  tvRageId: number;
  tmdbId: number;
  useSceneNumbering: boolean;
  volumeType: string;
  volumeTypes: VolumeType[];
  translations: Translation[];
  year: number;
  addOptions: SeriesAddOptions;
}

export default Series;
