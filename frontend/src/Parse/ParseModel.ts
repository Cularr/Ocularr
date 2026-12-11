import ModelBase from 'App/ModelBase';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Series from 'Series/Series';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import Work from 'Work/Work';

export interface SeriesTitleInfo {
  title: string;
  titleWithoutYear: string;
  year: number;
  allTitles: string[];
}

export interface ParsedWorkInfo {
  releaseTitle: string;
  seriesTitle: string;
  seriesTitleInfo: SeriesTitleInfo;
  quality: QualityModel;
  volumeNumbers: number[] | undefined;
  chapterNumbers: number[];
  absoluteChapterNumbers: number[];
  packChapterNumbers: number[];
  issueLabel?: string;
  languages: Language[];
  fullVolume: boolean;
  isPartialVolume: boolean;
  isMultiVolume: boolean;
  isVolumeExtra: boolean;
  special: boolean;
  releaseHash: string;
  volumePart: number;
  releaseGroup?: string;
  publisher?: string;
  isChapterPart: boolean;
  chapterPart?: number;
  chapterPartTotal?: number;
  collectedEdition: boolean;
  coloredEdition: boolean;
  translationType: 'unknown' | 'fan' | 'machine';
  upscaled: boolean;
  webtoon: boolean;
  coverToCover: boolean;
  isMiniSeries: boolean;
  releaseTokens: string;
  releaseDate?: string;
  isChronological: boolean;
  isAbsoluteNumbering: boolean;
  isPossibleSpecialChapter: boolean;
  isPossibleSceneVolumeSpecial: boolean;
}

export interface ParseModel extends ModelBase {
  title: string;
  parsedWorkInfo: ParsedWorkInfo;
  series?: Series;
  works: Work[];
  languages?: Language[];
  customFormats?: CustomFormat[];
  customFormatScore?: number;
}
