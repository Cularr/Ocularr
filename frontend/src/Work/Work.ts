import ModelBase from 'App/ModelBase';
import Series from 'Series/Series';
import Guid from 'typings/Guid';

interface Work extends ModelBase {
  seriesId: number;
  foreignWorkId: Guid;
  workFileId: number;
  volumeNumber: number;
  chapterNumber: number;
  releaseDate: string;
  releaseDateUtc?: string;
  lastSearchTime?: string;
  runtime: number;
  absoluteChapterNumber?: number;
  sceneVolumeNumber?: number;
  sceneChapterNumber?: number;
  sceneAbsoluteChapterNumber?: number;
  overview: string;
  title: string;
  workFile?: object;
  hasFile: boolean;
  monitored: boolean;
  grabbed?: boolean;
  unverifiedSceneNumbering: boolean;
  series?: Series;
  lastChapterType?: string;
}

export default Work;
