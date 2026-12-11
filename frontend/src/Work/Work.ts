import ModelBase from 'App/ModelBase';
import Series, { Image } from 'Series/Series';
import { WorkFile } from 'WorkFile/WorkFile';

export type WorkKind =
  | 'unknown'
  | 'chapter'
  | 'volume'
  | 'magazine'
  | 'partialChapter';

export type WorkCountType = 'main' | 'extra';

export type WorkFileState = 'missing' | 'direct' | 'indirect' | 'partial';

export interface LinkedSeries {
  seriesId: number;
  title: string;
  titleSlug: string;
}

interface Work extends ModelBase {
  seriesId: number;
  kind: WorkKind;
  countType: WorkCountType;
  number?: number;
  numberLabel?: string;
  volumeNumber?: number;
  absoluteNumber?: number;
  inEdition: boolean;
  inMonitoredEdition: boolean;
  title?: string;
  releaseDate?: string;
  releaseDateUtc?: string;
  lastSearchTime?: string;
  pageCount?: number;
  isbn?: string;
  overview?: string;
  fileState: WorkFileState;
  hasFile: boolean;
  monitored: boolean;
  workFileIds: number[];
  workFiles?: WorkFile[];
  parentWorkIds: number[];
  linkedSeries: LinkedSeries[];
  endTime?: string;
  grabDate?: string;
  series?: Series;
  images?: Image[];
  isPartiallyImported: boolean;
  expectedChapterPartTotal?: number;
  importedChapterParts: number;
  grabbed?: boolean;
}

export default Work;
