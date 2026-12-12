import ModelBase from 'App/ModelBase';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Series from 'Series/Series';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import Rejection from 'typings/Rejection';
import { SeriesMatch } from 'Utilities/Series/formatSeriesMatch';
import Work from 'Work/Work';

export interface InteractiveImportCommandOptions {
  path: string;
  folderName: string;
  seriesId: number;
  workIds: number[];
  releaseGroup?: string;
  quality: QualityModel;
  languages: Language[];
  indexerFlags: number;
  releaseType: ReleaseType;
  downloadId?: string;
  workFileId?: number;
}

interface InteractiveImport extends ModelBase {
  path: string;
  relativePath: string;
  folderName: string;
  name: string;
  size: number;
  releaseGroup: string;
  quality: QualityModel;
  languages: Language[];
  series?: Series;
  volumeNumber?: number;
  editionId?: number;
  works: Work[];
  qualityWeight: number;
  customFormats: CustomFormat[];
  indexerFlags: number;
  releaseType: ReleaseType;
  rejections: Rejection[];
  workFileId?: number;
  isChapterPart: boolean;
  chapterPart?: number;
  chapterPartTotal?: number;
  downloadId?: string;
  seriesMatch?: SeriesMatch;
}

export default InteractiveImport;
